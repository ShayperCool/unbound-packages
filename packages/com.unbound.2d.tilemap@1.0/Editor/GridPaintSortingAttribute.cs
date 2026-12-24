#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class GridPaintSortingAttribute : Attribute
    {
        public GridPaintSortingAttribute()
        {
        }
    }

    internal static class GridPaintSortingComparers
    {
        [GridPaintSorting]
        public static IComparer<GameObject> Alphabetical()
        {
            return Comparer<GameObject>.Create((a, b) =>
            {
                string na = a != null ? a.name : string.Empty;
                string nb = b != null ? b.name : string.Empty;
                return string.Compare(na, nb, StringComparison.OrdinalIgnoreCase);
            });
        }

        [GridPaintSorting]
        public static IComparer<GameObject> ReverseAlphabetical()
        {
            return Comparer<GameObject>.Create((a, b) =>
            {
                string na = a != null ? a.name : string.Empty;
                string nb = b != null ? b.name : string.Empty;
                return string.Compare(nb, na, StringComparison.OrdinalIgnoreCase);
            });
        }
    }
}
#endif
