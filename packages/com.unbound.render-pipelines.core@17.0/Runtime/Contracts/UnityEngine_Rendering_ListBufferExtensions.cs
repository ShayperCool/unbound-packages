// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public static partial class ListBufferExtensions
    {
        private static unsafe int Partition<T>(T* data, int left, int right) where T : unmanaged, global::System.IComparable<T>
        {
            T pivot = data[left + ((right - left) >> 1)];
            int i = left - 1;
            int j = right + 1;
            while (true)
            {
                do { i++; } while (data[i].CompareTo(pivot) < 0);
                do { j--; } while (data[j].CompareTo(pivot) > 0);
                if (i >= j) return j;
                T tmp = data[i];
                data[i] = data[j];
                data[j] = tmp;
            }
        }

        private static unsafe void QuickSortRange<T>(T* data, int left, int right) where T : unmanaged, global::System.IComparable<T>
        {
            if (left >= right) return;
            int p = Partition(data, left, right);
            QuickSortRange(data, left, p);
            QuickSortRange(data, p + 1, right);
        }

        public static unsafe void QuickSort<T>(this global::UnityEngine.Rendering.ListBuffer<T> self) where T : unmanaged, global::System.IComparable<T>
        {
            if (self.BufferPtr == null || self.Count <= 1) return;
            QuickSortRange(self.BufferPtr, 0, self.Count - 1);
        }
    }
}
