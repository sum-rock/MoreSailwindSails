// Keeps each registered prefab paired with its typed builder and baked asset factory.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Definitions
{
    internal sealed class SailFamily<T>
    {
        internal readonly Dictionary<string, Func<T>> Factories = new Dictionary<string, Func<T>>();
        internal readonly List<SailDefinition<T>> Cuts = new List<SailDefinition<T>>();
        private readonly Func<PrefabsDirectory, SailDefinition<T>, GameObject, GameObject> register;

        internal SailFamily(
            Func<PrefabsDirectory, SailDefinition<T>, GameObject, GameObject> register
        )
        {
            this.register = register;
        }

        internal void Register(PrefabsDirectory directory)
        {
            foreach (var cut in Cuts)
                cut.Prefab = register(directory, cut, cut.Prefab);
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
