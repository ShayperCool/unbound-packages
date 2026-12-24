using System;
using System.Collections.Generic;

namespace UnityEngine.Splines
{
    internal static class ArrayUtility
    {
        public static void RemoveAt<T>(ref T[] array, int index)
        {
            if (array == null || index < 0 || index >= array.Length)
                return;
            var next = new T[array.Length - 1];
            if (index > 0)
                Array.Copy(array, 0, next, 0, index);
            if (index < array.Length - 1)
                Array.Copy(array, index + 1, next, index, array.Length - index - 1);
            array = next;
        }

        public static void Add<T>(ref T[] array, T item)
        {
            if (array == null)
            {
                array = new[] { item };
                return;
            }
            var next = new T[array.Length + 1];
            Array.Copy(array, next, array.Length);
            next[array.Length] = item;
            array = next;
        }

        public static void Remove<T>(ref T[] array, T item)
        {
            if (array == null)
                return;
            int idx = Array.IndexOf(array, item);
            if (idx >= 0)
                RemoveAt(ref array, idx);
        }

        public static void SortedRemoveAt<T>(List<T> list, IList<int> sortedDescendingIndices)
        {
            for (int i = 0; i < sortedDescendingIndices.Count; i++)
            {
                int idx = sortedDescendingIndices[i];
                if (idx >= 0 && idx < list.Count)
                    list.RemoveAt(idx);
            }
        }
    }
}
