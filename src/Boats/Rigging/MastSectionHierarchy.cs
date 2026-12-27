// Resolves fitted mast sections to their physical bases through direct part requirements.
using System;
using System.Collections.Generic;

namespace MoreSailwindSails.Boats.Rigging
{
    internal sealed class MastSectionHierarchy<T>
        where T : class
    {
        private readonly Dictionary<T, T> roots = new Dictionary<T, T>();

        internal MastSectionHierarchy(ICollection<T> fitted, Func<T, IEnumerable<T>> requirements)
        {
            T Root(T section)
            {
                if (roots.TryGetValue(section, out var root))
                    return root;
                // A revisit before completion identifies a cycle. Its dependents also lack a base.
                roots.Add(section, null);
                T parent = null;
                foreach (var candidate in requirements(section))
                {
                    if (candidate == null || !fitted.Contains(candidate))
                        continue;
                    if (parent != null && !Equals(parent, candidate))
                        return null;
                    parent = candidate;
                }
                root = parent == null ? section : Root(parent);
                roots[section] = root;
                return root;
            }
            foreach (var section in fitted)
                Root(section);
        }

        // An ambiguous or cyclic chain stays isolated for fitting. Neither classification
        // claims a physical role for it. Only fitted, upright sections enter this map.
        internal T BaseOf(T section) =>
            section != null && roots.TryGetValue(section, out var root) ? root ?? section : null;

        internal bool IsBaseMast(T section) =>
            section != null && roots.TryGetValue(section, out var root) && Equals(root, section);

        internal bool IsTopmast(T section) =>
            section != null
            && roots.TryGetValue(section, out var root)
            && root != null
            && !Equals(root, section);

        internal bool AreConnected(T first, T second)
        {
            var root = BaseOf(section: first);
            return root != null && Equals(root, BaseOf(section: second));
        }

        internal IEnumerable<T> ConnectedSections(T section)
        {
            var root = BaseOf(section: section);
            if (root == null)
                yield break;
            foreach (var entry in roots)
                if (Equals(entry.Value ?? entry.Key, root))
                    yield return entry.Key;
        }
    }
}
