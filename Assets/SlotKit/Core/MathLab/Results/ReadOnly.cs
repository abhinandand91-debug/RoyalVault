using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SlotMathLab
{
    // Read-only copies for every list a model or result exposes, so a caller cannot cast one back to a list and change it
    internal static class ReadOnly
    {
        public static IReadOnlyList<T> Copy<T>(IEnumerable<T> items)
        {
            if (items == null)
            {
                return new ReadOnlyCollection<T>(new T[0]);
            }

            return new ReadOnlyCollection<T>(new List<T>(items));
        }
    }
}
