// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public static partial class DynamicArrayExtensions
    {
        private static int Partition<T>(global::System.Span<T> data, int left, int right) where T : global::System.IComparable<T>
        {
            T pivot = data[left + ((right - left) >> 1)];
            int i = left - 1;
            int j = right + 1;
            while (true)
            {
                do { i++; } while (data[i].CompareTo(pivot) < 0);
                do { j--; } while (data[j].CompareTo(pivot) > 0);
                if (i >= j) return j;
                (data[i], data[j]) = (data[j], data[i]);
            }
        }

        private static void QuickSortRange<T>(global::System.Span<T> data, int left, int right) where T : global::System.IComparable<T>
        {
            if (left >= right) return;
            int p = Partition(data, left, right);
            QuickSortRange(data, left, p);
            QuickSortRange(data, p + 1, right);
        }

        private static int Partition<T>(global::System.Span<T> data, int left, int right, global::UnityEngine.Rendering.DynamicArray<T>.SortComparer comparer) where T : new()
        {
            T pivot = data[left + ((right - left) >> 1)];
            int i = left - 1;
            int j = right + 1;
            while (true)
            {
                do { i++; } while (comparer(data[i], pivot) < 0);
                do { j--; } while (comparer(data[j], pivot) > 0);
                if (i >= j) return j;
                (data[i], data[j]) = (data[j], data[i]);
            }
        }

        private static void QuickSortRange<T>(global::System.Span<T> data, int left, int right, global::UnityEngine.Rendering.DynamicArray<T>.SortComparer comparer) where T : new()
        {
            if (left >= right) return;
            int p = Partition(data, left, right, comparer);
            QuickSortRange(data, left, p, comparer);
            QuickSortRange(data, p + 1, right, comparer);
        }

        public static void QuickSort<T>(this global::UnityEngine.Rendering.DynamicArray<T> array) where T : global::System.IComparable<T>, new()
        {
            if (array == null || array.size <= 1) return;
            QuickSortRange((global::System.Span<T>)array, 0, array.size - 1);
            array.BumpVersion();
        }

        public static void QuickSort<T>(this global::UnityEngine.Rendering.DynamicArray<T> array, global::UnityEngine.Rendering.DynamicArray<T>.SortComparer comparer) where T : new()
        {
            if (array == null || comparer == null || array.size <= 1) return;
            QuickSortRange((global::System.Span<T>)array, 0, array.size - 1, comparer);
            array.BumpVersion();
        }
    }
}
