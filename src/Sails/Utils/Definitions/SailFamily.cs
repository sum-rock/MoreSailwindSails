// Keeps each registered prefab paired with its typed builder and binary reader.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Definitions
{
    internal sealed class SailFamily<T>
    {
        internal readonly FamilyDefinition Definition;
        internal readonly List<SailDefinition<T>> Cuts = new List<SailDefinition<T>>();
        internal delegate GameObject Builder(
            PrefabsDirectory directory,
            SailDefinition<T> definition,
            GameObject existing,
            SailMeshes.Registration meshes
        );

        private readonly Builder register;

        internal SailFamily(Builder register, string family = null)
        {
            this.register = register;
            // Only families with a shared struck assembly have a family definition.
            if (family == null)
                return;
            try
            {
                Definition = FamilyDefinition.Load(family: family);
            }
            catch (InvalidDataException error)
            {
                Plugin.Log.LogError(error.Message);
            }
        }

        internal void Add(SailRecord record, Func<BakedMeshResource, T> factory) =>
            Cuts.Add(new SailDefinition<T>(record: record, factory: factory));

        internal T Runtime(int prefabIndex) =>
            Cuts.Single(cut => cut.PrefabIndex == prefabIndex).Runtime;

        internal void Register(PrefabsDirectory directory)
        {
            var materials = new HashSet<SailMeshPart>();
            try
            {
                foreach (var cut in Cuts)
                {
                    using (var meshes = SailMeshes.Begin(directory: directory))
                    {
                        var previous = cut.Prefab;
                        var prefab = register(directory, cut, previous, meshes);
                        cut.Prefab = prefab;
                        if (!prefab)
                        {
                            cut.Runtime = default;
                            continue;
                        }
                        if (prefab == previous)
                            continue;
                        if (cut.Runtime is ISailBake bake)
                            bake.Finish();
                        meshes.Commit(
                            materials: materials,
                            release: () =>
                            {
                                if (ReferenceEquals(cut.Prefab, prefab))
                                {
                                    cut.Runtime = default;
                                    cut.Prefab = null;
                                }
                            }
                        );
                    }
                }
            }
            finally
            {
                foreach (var part in materials)
                    part.ReleaseMaterials();
                // Another directory must be able to rebuild the same shared parts.
                foreach (var cut in Cuts)
                    cut.Resource.ClearShared();
                Definition?.StruckResource.ClearShared();
            }
        }

        internal void AddToShipyard(Shipyard shipyard)
        {
            if (!shipyard || shipyard.sailPrefabs == null)
                return;
            foreach (var cut in Cuts)
            {
                var prefab = cut.Prefab;
                if (!prefab || shipyard.sailPrefabs.Contains(value: prefab))
                    continue;
                int index = shipyard.sailPrefabs.Length;
                Array.Resize(array: ref shipyard.sailPrefabs, newSize: index + 1);
                shipyard.sailPrefabs[index] = prefab;
                Plugin.Log.LogInfo(
                    $"Added {prefab.name} to {shipyard.name} at inventory slot {index}."
                );
            }
        }
    }
}
