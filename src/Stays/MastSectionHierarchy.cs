// Resolves fitted mast sections to their physical bases through direct part requirements.
using System;
using System.Collections.Generic;
using System.Linq;

namespace MoreSailwindSails.Stays
{
    internal static class MastSectionHierarchy
    {
        internal static Dictionary<T, T> ResolveBases<T>(
            ICollection<T> fitted,
            Func<T, IEnumerable<T>> requirements
        )
            where T : class
        {
            var roots = new Dictionary<T, T>();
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
            return fitted.ToDictionary(section => section, section => Root(section) ?? section);
        }

        internal static void CollectSections<T>(Dictionary<T, T> bases, T mast, HashSet<T> sections)
        {
            if (!bases.TryGetValue(mast, out var root))
                return;
            foreach (var entry in bases)
                if (EqualityComparer<T>.Default.Equals(entry.Value, root))
                    sections.Add(entry.Key);
        }
    }
}
