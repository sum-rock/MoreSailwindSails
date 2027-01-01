// Keeps each registered prefab paired with its typed builder and binary reader.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MoreSailwindSails.Sails.Utils.Resources;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Definitions
{
    internal sealed class SailFamily<T>
    {
        internal readonly FamilyDefinition Definition;
        internal readonly List<SailDefinition<T>> Cuts = new List<SailDefinition<T>>();

        private readonly SailResources.Builder<T> register;

        internal SailFamily(SailResources.Builder<T> register, string family = null)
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

        internal void Register(PrefabsDirectory directory) =>
            SailResources.Register(
                directory: directory,
                cuts: Cuts,
                struck: Definition?.StruckResource,
                build: register
            );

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
