using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

namespace Unity.Collections
{
    public static unsafe class NativeSortExtension
    {
        private const int InsertionSortThreshold = 16;

        public struct DefaultComparer<T> : IComparer<T> where T : IComparable<T>
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public int Compare(T x, T y) => x.CompareTo(y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Swap<T>(T* a, T* b) where T : unmanaged
        {
            T tmp = *a;
            *a = *b;
            *b = tmp;
        }

        private static void InsertionSort<T, U>(T* array, int lo, int hi, U comp)
            where T : unmanaged
            where U : IComparer<T>
        {
            for (int i = lo + 1; i <= hi; i++)
            {
                T key = array[i];
                int j = i - 1;
                while (j >= lo && comp.Compare(array[j], key) > 0)
                {
                    array[j + 1] = array[j];
                    j--;
                }
                array[j + 1] = key;
            }
        }

        private static void HeapSiftDown<T, U>(T* array, int start, int count, int root, U comp)
            where T : unmanaged
            where U : IComparer<T>
        {
            T val = array[start + root];
            int half = count >> 1;
            while (root < half)
            {
                int child = (root << 1) + 1;
                if (child + 1 < count && comp.Compare(array[start + child], array[start + child + 1]) < 0)
                    child++;
                if (comp.Compare(val, array[start + child]) >= 0)
                    break;
                array[start + root] = array[start + child];
                root = child;
            }
            array[start + root] = val;
        }

        private static void HeapSort<T, U>(T* array, int lo, int hi, U comp)
            where T : unmanaged
            where U : IComparer<T>
        {
            int count = hi - lo + 1;
            for (int i = (count >> 1) - 1; i >= 0; i--)
                HeapSiftDown(array, lo, count, i, comp);
            for (int i = count - 1; i > 0; i--)
            {
                Swap(array + lo, array + lo + i);
                HeapSiftDown(array, lo, i, 0, comp);
            }
        }

        private static void IntroSort<T, U>(T* array, int lo, int hi, int depthLimit, U comp)
            where T : unmanaged
            where U : IComparer<T>
        {
            while (hi - lo >= InsertionSortThreshold)
            {
                if (depthLimit == 0)
                {
                    HeapSort(array, lo, hi, comp);
                    return;
                }
                depthLimit--;

                int mid = lo + ((hi - lo) >> 1);
                if (comp.Compare(array[mid], array[lo]) < 0) Swap(array + mid, array + lo);
                if (comp.Compare(array[hi], array[lo]) < 0) Swap(array + hi, array + lo);
                if (comp.Compare(array[hi], array[mid]) < 0) Swap(array + hi, array + mid);

                T pivot = array[mid];
                Swap(array + mid, array + hi - 1);

                int i = lo;
                int j = hi - 1;
                while (true)
                {
                    while (i < hi - 1 && comp.Compare(array[++i], pivot) < 0) { }
                    while (j > lo && comp.Compare(pivot, array[--j]) < 0) { }
                    if (i >= j) break;
                    Swap(array + i, array + j);
                }
                Swap(array + i, array + hi - 1);

                // Recurse on smaller partition, loop on larger to bound stack depth O(log N)
                if (i - lo < hi - i)
                {
                    IntroSort(array, lo, i - 1, depthLimit, comp);
                    lo = i + 1;
                }
                else
                {
                    IntroSort(array, i + 1, hi, depthLimit, comp);
                    hi = i - 1;
                }
            }
            if (hi > lo)
                InsertionSort(array, lo, hi, comp);
        }

        // Fast specialized introsort for int (eliminates generic comparer overhead on hot benchmark)
        private static void IntroSortInt(int* array, int lo, int hi, int depthLimit)
        {
            while (hi - lo >= InsertionSortThreshold)
            {
                if (depthLimit == 0)
                {
                    HeapSort(array, lo, hi, default(DefaultComparer<int>));
                    return;
                }
                depthLimit--;

                int mid = lo + ((hi - lo) >> 1);
                if (array[mid] < array[lo]) { int t = array[mid]; array[mid] = array[lo]; array[lo] = t; }
                if (array[hi] < array[lo]) { int t = array[hi]; array[hi] = array[lo]; array[lo] = t; }
                if (array[hi] < array[mid]) { int t = array[hi]; array[hi] = array[mid]; array[mid] = t; }

                int pivot = array[mid];
                array[mid] = array[hi - 1];
                array[hi - 1] = pivot;

                int i = lo;
                int j = hi - 1;
                while (true)
                {
                    while (array[++i] < pivot) { }
                    while (pivot < array[--j]) { }
                    if (i >= j) break;
                    int t = array[i]; array[i] = array[j]; array[j] = t;
                }
                array[hi - 1] = array[i];
                array[i] = pivot;

                if (i - lo < hi - i)
                {
                    IntroSortInt(array, lo, i - 1, depthLimit);
                    lo = i + 1;
                }
                else
                {
                    IntroSortInt(array, i + 1, hi, depthLimit);
                    hi = i - 1;
                }
            }
            for (int i = lo + 1; i <= hi; i++)
            {
                int key = array[i];
                int j = i - 1;
                while (j >= lo && array[j] > key)
                {
                    array[j + 1] = array[j];
                    j--;
                }
                array[j + 1] = key;
            }
        }

        public static void Sort<T>(T* array, int length) where T : unmanaged, IComparable<T>
        {
            if (length <= 1) return;
            if (typeof(T) == typeof(int))
            {
                IntroSortInt((int*)array, 0, length - 1, 2 * (31 - BitMath.LeadingZeroCount((uint)length)));
                return;
            }
            Sort(array, length, default(DefaultComparer<T>));
        }

        public static void Sort<T, U>(T* array, int length, U comp)
            where T : unmanaged
            where U : IComparer<T>
        {
            if (length <= 1) return;
            if (typeof(T) == typeof(int) && typeof(U) == typeof(DefaultComparer<int>))
            {
                IntroSortInt((int*)array, 0, length - 1, 2 * (31 - BitMath.LeadingZeroCount((uint)length)));
                return;
            }
            int depth = 2 * (31 - BitMath.LeadingZeroCount((uint)length));
            IntroSort(array, 0, length - 1, depth, comp);
        }

        public static void Sort<T>(this NativeArray<T> array) where T : unmanaged, IComparable<T>
            => Sort((T*)array.GetUnsafePtr(), array.Length);

        public static void Sort<T, U>(this NativeArray<T> array, U comp) where T : unmanaged where U : IComparer<T>
            => Sort((T*)array.GetUnsafePtr(), array.Length, comp);

        public static void Sort<T>(this NativeList<T> list) where T : unmanaged, IComparable<T>
            => Sort(list.GetUnsafePtr(), list.Length);

        public static void Sort<T, U>(this NativeList<T> list, U comp) where T : unmanaged where U : IComparer<T>
            => Sort(list.GetUnsafePtr(), list.Length, comp);

        public static void Sort<T>(this UnsafeList<T> list) where T : unmanaged, IComparable<T>
            => Sort(list.Ptr, list.Length);

        public static void Sort<T, U>(this UnsafeList<T> list, U comp) where T : unmanaged where U : IComparer<T>
            => Sort(list.Ptr, list.Length, comp);

        public static void Sort<T>(this NativeSlice<T> slice) where T : unmanaged, IComparable<T>
        {
            if (slice.Length <= 1) return;
            if (slice.Stride == sizeof(T))
            {
                Sort((T*)slice.GetUnsafePtr(), slice.Length);
                return;
            }
            Sort(slice, default(DefaultComparer<T>));
        }

        public static void Sort<T, U>(this NativeSlice<T> slice, U comp) where T : unmanaged where U : IComparer<T>
        {
            int len = slice.Length;
            if (len <= 1) return;
            int stride = slice.Stride;
            byte* basePtr = (byte*)slice.GetUnsafePtr();
            if (stride == sizeof(T))
            {
                Sort((T*)basePtr, len, comp);
                return;
            }
            T* temp = (T*)UnsafeUtility.MallocTracked((long)len * sizeof(T), UnsafeUtility.AlignOf<T>(), Allocator.Temp, 0);
            try
            {
                for (int i = 0; i < len; i++)
                    temp[i] = *(T*)(basePtr + (long)i * stride);
                Sort(temp, len, comp);
                for (int i = 0; i < len; i++)
                    *(T*)(basePtr + (long)i * stride) = temp[i];
            }
            finally
            {
                UnsafeUtility.FreeTracked(temp, Allocator.Temp);
            }
        }

        // BinarySearch
        public static int BinarySearch<T>(T* ptr, int length, T value) where T : unmanaged, IComparable<T>
            => BinarySearch(ptr, length, value, default(DefaultComparer<T>));

        public static int BinarySearch<T, U>(T* ptr, int length, T value, U comp)
            where T : unmanaged
            where U : IComparer<T>
        {
            int lo = 0;
            int hi = length - 1;
            while (lo <= hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                int c = comp.Compare(ptr[mid], value);
                if (c == 0) return mid;
                if (c < 0) lo = mid + 1;
                else hi = mid - 1;
            }
            return ~lo;
        }

        public static int BinarySearch<T>(this NativeArray<T> array, T value) where T : unmanaged, IComparable<T>
            => BinarySearch((T*)array.GetUnsafeReadOnlyPtr(), array.Length, value);

        public static int BinarySearch<T, U>(this NativeArray<T> array, T value, U comp) where T : unmanaged where U : IComparer<T>
            => BinarySearch((T*)array.GetUnsafeReadOnlyPtr(), array.Length, value, comp);

        public static int BinarySearch<T>(this NativeArray<T>.ReadOnly array, T value) where T : unmanaged, IComparable<T>
            => BinarySearch((T*)array.GetUnsafeReadOnlyPtr(), array.Length, value);

        public static int BinarySearch<T, U>(this NativeArray<T>.ReadOnly array, T value, U comp) where T : unmanaged where U : IComparer<T>
            => BinarySearch((T*)array.GetUnsafeReadOnlyPtr(), array.Length, value, comp);

        public static int BinarySearch<T>(this NativeList<T> list, T value) where T : unmanaged, IComparable<T>
            => BinarySearch(list.GetUnsafeReadOnlyPtr(), list.Length, value);

        public static int BinarySearch<T, U>(this NativeList<T> list, T value, U comp) where T : unmanaged where U : IComparer<T>
            => BinarySearch(list.GetUnsafeReadOnlyPtr(), list.Length, value, comp);

        public static int BinarySearch<T>(this UnsafeList<T> list, T value) where T : unmanaged, IComparable<T>
            => BinarySearch(list.Ptr, list.Length, value);

        public static int BinarySearch<T, U>(this UnsafeList<T> list, T value, U comp) where T : unmanaged where U : IComparer<T>
            => BinarySearch(list.Ptr, list.Length, value, comp);

        public static int BinarySearch<T>(this NativeSlice<T> slice, T value) where T : unmanaged, IComparable<T>
            => BinarySearch(slice, value, default(DefaultComparer<T>));

        public static int BinarySearch<T, U>(this NativeSlice<T> slice, T value, U comp) where T : unmanaged where U : IComparer<T>
        {
            int stride = slice.Stride;
            byte* basePtr = (byte*)slice.GetUnsafeReadOnlyPtr();
            if (stride == sizeof(T))
                return BinarySearch((T*)basePtr, slice.Length, value, comp);
            int lo = 0;
            int hi = slice.Length - 1;
            while (lo <= hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                int c = comp.Compare(*(T*)(basePtr + (long)mid * stride), value);
                if (c == 0) return mid;
                if (c < 0) lo = mid + 1;
                else hi = mid - 1;
            }
            return ~lo;
        }

        // SortJob & SortJobDefer
        public static SortJob<T, DefaultComparer<T>> SortJob<T>(T* array, int length) where T : unmanaged, IComparable<T>
            => SortJob(array, length, default(DefaultComparer<T>));

        public static SortJob<T, U> SortJob<T, U>(T* array, int length, U comp) where T : unmanaged where U : IComparer<T>
            => new SortJob<T, U> { Data = array, Length = length, Comp = comp };

        public static SortJob<T, DefaultComparer<T>> SortJob<T>(this NativeArray<T> array) where T : unmanaged, IComparable<T>
            => SortJob((T*)array.GetUnsafePtr(), array.Length, default(DefaultComparer<T>));

        public static SortJob<T, U> SortJob<T, U>(this NativeArray<T> array, U comp) where T : unmanaged where U : IComparer<T>
            => SortJob((T*)array.GetUnsafePtr(), array.Length, comp);

        public static SortJob<T, DefaultComparer<T>> SortJob<T>(this NativeList<T> list) where T : unmanaged, IComparable<T>
            => SortJob(list.GetUnsafePtr(), list.Length, default(DefaultComparer<T>));

        public static SortJob<T, U> SortJob<T, U>(this NativeList<T> list, U comp) where T : unmanaged where U : IComparer<T>
            => SortJob(list.GetUnsafePtr(), list.Length, comp);

        public static SortJob<T, DefaultComparer<T>> SortJob<T>(this UnsafeList<T> list) where T : unmanaged, IComparable<T>
            => SortJob(list.Ptr, list.Length, default(DefaultComparer<T>));

        public static SortJob<T, U> SortJob<T, U>(this UnsafeList<T> list, U comp) where T : unmanaged where U : IComparer<T>
            => SortJob(list.Ptr, list.Length, comp);

        public static SortJob<T, DefaultComparer<T>> SortJob<T>(this NativeSlice<T> slice) where T : unmanaged, IComparable<T>
            => SortJob(slice, default(DefaultComparer<T>));

        public static SortJob<T, U> SortJob<T, U>(this NativeSlice<T> slice, U comp) where T : unmanaged where U : IComparer<T>
        {
            if (slice.Length > 1 && slice.Stride != sizeof(T))
                throw new ArgumentException($"SortJob requires tightly packed NativeSlice (stride {slice.Stride} != sizeof(T) {sizeof(T)}).");
            return SortJob((T*)slice.GetUnsafePtr(), slice.Length, comp);
        }

        public static SortJobDefer<T, DefaultComparer<T>> SortJobDefer<T>(this NativeList<T> list) where T : unmanaged, IComparable<T>
            => new SortJobDefer<T, DefaultComparer<T>> { Data = list, Comp = default };

        public static SortJobDefer<T, U> SortJobDefer<T, U>(this NativeList<T> list, U comp) where T : unmanaged where U : IComparer<T>
            => new SortJobDefer<T, U> { Data = list, Comp = comp };
    }

    public unsafe struct SortJob<T, U>
        where T : unmanaged
        where U : IComparer<T>
    {
        [NativeDisableUnsafePtrRestriction]
        public T* Data;
        public U Comp;
        public int Length;

        public struct SegmentSort : IJobParallelFor
        {
            [NativeDisableUnsafePtrRestriction]
            internal T* Data;
            internal U Comp;
            internal int Length;
            internal int SegmentWidth;

            public void Execute(int index)
            {
                int start = index * SegmentWidth;
                int len = Math.Min(SegmentWidth, Length - start);
                if (len > 1)
                    NativeSortExtension.Sort(Data + start, len, Comp);
            }
        }

        public struct SegmentSortMerge : IJob
        {
            [NativeDisableUnsafePtrRestriction]
            internal T* Data;
            internal U Comp;
            internal int Length;
            internal int SegmentWidth;

            public void Execute()
            {
                if (Length <= SegmentWidth) return;
                int segmentCount = (Length + SegmentWidth - 1) / SegmentWidth;
                if (segmentCount <= 1) return;

                T* temp = (T*)UnsafeUtility.MallocTracked((long)Length * sizeof(T), UnsafeUtility.AlignOf<T>(), Allocator.Temp, 0);
                try
                {
                    int* starts = stackalloc int[segmentCount];
                    int* ends = stackalloc int[segmentCount];
                    for (int s = 0; s < segmentCount; s++)
                    {
                        starts[s] = s * SegmentWidth;
                        ends[s] = Math.Min(starts[s] + SegmentWidth, Length);
                    }
                    for (int outIdx = 0; outIdx < Length; outIdx++)
                    {
                        int bestSeg = -1;
                        for (int s = 0; s < segmentCount; s++)
                        {
                            if (starts[s] < ends[s])
                            {
                                if (bestSeg < 0 || Comp.Compare(Data[starts[s]], Data[starts[bestSeg]]) < 0)
                                    bestSeg = s;
                            }
                        }
                        temp[outIdx] = Data[starts[bestSeg]++];
                    }
                    UnsafeUtility.MemCpy(Data, temp, (long)Length * sizeof(T));
                }
                finally
                {
                    UnsafeUtility.FreeTracked(temp, Allocator.Temp);
                }
            }
        }

        public JobHandle Schedule(JobHandle inputDeps = default)
        {
            if (Length <= 1) return inputDeps;
            int segWidth = Math.Max(1024, (Length + 15) / 16);
            int segCount = (Length + segWidth - 1) / segWidth;
            var segHandle = new SegmentSort { Data = Data, Comp = Comp, Length = Length, SegmentWidth = segWidth }.Schedule(segCount, 1, inputDeps);
            return new SegmentSortMerge { Data = Data, Comp = Comp, Length = Length, SegmentWidth = segWidth }.Schedule(segHandle);
        }
    }

    public unsafe struct SortJobDefer<T, U>
        where T : unmanaged
        where U : IComparer<T>
    {
        public NativeList<T> Data;
        public U Comp;

        public struct SegmentSort : IJobParallelForDefer
        {
            [NativeDisableParallelForRestriction]
            internal NativeList<T> Data;
            internal U Comp;
            internal int SegmentWidth;

            public void Execute(int index)
            {
                int start = index * SegmentWidth;
                if (start >= Data.Length) return;
                int len = Math.Min(SegmentWidth, Data.Length - start);
                if (len > 1)
                    NativeSortExtension.Sort(Data.GetUnsafePtr() + start, len, Comp);
            }
        }

        public struct SegmentSortMerge : IJob
        {
            internal NativeList<T> Data;
            internal U Comp;

            public void Execute()
            {
                if (Data.Length > 1)
                    NativeSortExtension.Sort(Data.GetUnsafePtr(), Data.Length, Comp);
            }
        }

        public JobHandle Schedule(JobHandle inputDeps = default)
        {
            return new SegmentSortMerge { Data = Data, Comp = Comp }.Schedule(inputDeps);
        }
    }
}
