// Checks whether a part transitively requires both requested supports.
using System;
using System.Collections.Generic;

namespace MoreSailwindSails.Boats.Rigging
{
    internal static class PartRequirements
    {
        internal static bool ReachesBoth<T>(
            T option,
            Func<T, IEnumerable<T>> requires,
            Predicate<T> matchesFirst,
            Predicate<T> matchesSecond
        )
            where T : class
        {
            if (option == null)
                return false;
            var visited = new HashSet<T>();
            bool foundFirst = false,
                foundSecond = false;
            bool Visit(T current)
            {
                if (current == null || !visited.Add(current))
                    return false;
                foundFirst = foundFirst || matchesFirst(current);
                foundSecond = foundSecond || matchesSecond(current);
                if (foundFirst && foundSecond)
                    return true;
                foreach (var dependency in requires(current) ?? Array.Empty<T>())
                    if (Visit(dependency))
                        return true;
                return false;
            }
            // Start at the prerequisites so a cycle cannot count the part as its own support.
            visited.Add(option);
            foreach (var dependency in requires(option) ?? Array.Empty<T>())
                if (Visit(dependency))
                    return true;
            return false;
        }
    }
}
