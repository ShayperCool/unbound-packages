// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public static partial class CoreUnsafeUtils
    {
        public partial interface IKeyGetter<TValue, TKey>
        {
            TKey Get(ref TValue v);
        }

        public static unsafe void CombineHashes(int count, Hash128* hashes, Hash128* outHash)
        {
            if (outHash == null) return;
            Hash128 combined = default;
            if (hashes != null && count > 0)
            {
                for (int i = 0; i < count; i++)
                    HashUtilities.AppendHash(ref hashes[i], ref combined);
            }
            *outHash = combined;
        }

        public static unsafe void CombineHashes<TValue, TGetter>(int count, void* hashes, Hash128* outHash)
            where TValue : struct
            where TGetter : struct, IKeyGetter<TValue, Hash128>
        {
            if (outHash == null) return;
            Hash128 combined = default;
            if (hashes != null && count > 0)
            {
                TGetter getter = default;
                for (int i = 0; i < count; i++)
                {
                    TValue v = UnsafeUtility.ReadArrayElement<TValue>(hashes, i);
                    Hash128 h = getter.Get(ref v);
                    HashUtilities.AppendHash(ref h, ref combined);
                }
            }
            *outHash = combined;
        }

        public static unsafe int CompareHashes(int oldHashCount, Hash128* oldHashes, int newHashCount, Hash128* newHashes, int* addIndices, int* removeIndices, out int addCount, out int remCount)
        {
            addCount = 0;
            remCount = 0;
            int i = 0, j = 0;
            while (i < oldHashCount && j < newHashCount)
            {
                int cmp = oldHashes[i].CompareTo(newHashes[j]);
                if (cmp == 0)
                {
                    i++;
                    j++;
                }
                else if (cmp < 0)
                {
                    if (removeIndices != null) removeIndices[remCount] = i;
                    remCount++;
                    i++;
                }
                else
                {
                    if (addIndices != null) addIndices[addCount] = j;
                    addCount++;
                    j++;
                }
            }
            while (i < oldHashCount)
            {
                if (removeIndices != null) removeIndices[remCount] = i;
                remCount++;
                i++;
            }
            while (j < newHashCount)
            {
                if (addIndices != null) addIndices[addCount] = j;
                addCount++;
                j++;
            }
            return addCount + remCount;
        }

        public static unsafe int CompareHashes<TOldValue, TOldGetter, TNewValue, TNewGetter>(
            int oldHashCount, void* oldHashes, int newHashCount, void* newHashes,
            int* addIndices, int* removeIndices, out int addCount, out int remCount)
            where TOldValue : struct
            where TOldGetter : struct, IKeyGetter<TOldValue, Hash128>
            where TNewValue : struct
            where TNewGetter : struct, IKeyGetter<TNewValue, Hash128>
        {
            addCount = 0;
            remCount = 0;
            TOldGetter oldGetter = default;
            TNewGetter newGetter = default;
            int i = 0, j = 0;
            while (i < oldHashCount && j < newHashCount)
            {
                TOldValue ov = UnsafeUtility.ReadArrayElement<TOldValue>(oldHashes, i);
                TNewValue nv = UnsafeUtility.ReadArrayElement<TNewValue>(newHashes, j);
                int cmp = oldGetter.Get(ref ov).CompareTo(newGetter.Get(ref nv));
                if (cmp == 0)
                {
                    i++;
                    j++;
                }
                else if (cmp < 0)
                {
                    if (removeIndices != null) removeIndices[remCount] = i;
                    remCount++;
                    i++;
                }
                else
                {
                    if (addIndices != null) addIndices[addCount] = j;
                    addCount++;
                    j++;
                }
            }
            while (i < oldHashCount)
            {
                if (removeIndices != null) removeIndices[remCount] = i;
                remCount++;
                i++;
            }
            while (j < newHashCount)
            {
                if (addIndices != null) addIndices[addCount] = j;
                addCount++;
                j++;
            }
            return addCount + remCount;
        }

        public static unsafe void CopyTo<T>(this List<T> list, void* dest, int count) where T : struct
        {
            if (list == null || dest == null || count <= 0) return;
            int n = Math.Min(count, list.Count);
            for (int i = 0; i < n; i++)
                UnsafeUtility.WriteArrayElement(dest, i, list[i]);
        }

        public static unsafe void CopyTo<T>(this T[] list, void* dest, int count) where T : struct
        {
            if (list == null || dest == null || count <= 0) return;
            int n = Math.Min(count, list.Length);
            for (int i = 0; i < n; i++)
                UnsafeUtility.WriteArrayElement(dest, i, list[i]);
        }

        public static bool HaveDuplicates(int[] arr)
        {
            if (arr == null || arr.Length < 2) return false;
            var copy = new int[arr.Length];
            Array.Copy(arr, copy, arr.Length);
            Array.Sort(copy);
            for (int i = 1; i < copy.Length; i++)
            {
                if (copy[i] == copy[i - 1])
                    return true;
            }
            return false;
        }

        public static unsafe int IndexOf<T>(void* data, int count, T v) where T : struct, IEquatable<T>
        {
            if (data == null || count <= 0) return -1;
            for (int i = 0; i < count; i++)
            {
                if (UnsafeUtility.ReadArrayElement<T>(data, i).Equals(v))
                    return i;
            }
            return -1;
        }

        public static void InsertionSort(uint[] arr, int sortSize)
        {
            if (arr == null || sortSize <= 1) return;
            int n = Math.Min(sortSize, arr.Length);
            for (int i = 1; i < n; i++)
            {
                uint key = arr[i];
                int j = i - 1;
                while (j >= 0 && arr[j] > key)
                {
                    arr[j + 1] = arr[j];
                    j--;
                }
                arr[j + 1] = key;
            }
        }

        public static void InsertionSort(NativeArray<uint> arr, int sortSize)
        {
            if (!arr.IsCreated || sortSize <= 1) return;
            int n = Math.Min(sortSize, arr.Length);
            for (int i = 1; i < n; i++)
            {
                uint key = arr[i];
                int j = i - 1;
                while (j >= 0 && arr[j] > key)
                {
                    arr[j + 1] = arr[j];
                    j--;
                }
                arr[j + 1] = key;
            }
        }

        public static void MergeSort(uint[] arr, int sortSize, ref uint[] supportArray)
        {
            if (arr == null || sortSize <= 1) return;
            int n = Math.Min(sortSize, arr.Length);
            if (supportArray == null || supportArray.Length < n)
                supportArray = new uint[n];
            for (int width = 1; width < n; width <<= 1)
            {
                for (int left = 0; left < n; left += width << 1)
                {
                    int mid = Math.Min(left + width, n);
                    int right = Math.Min(left + (width << 1), n);
                    int i = left, j = mid, k = left;
                    while (i < mid && j < right)
                        supportArray[k++] = arr[i] <= arr[j] ? arr[i++] : arr[j++];
                    while (i < mid) supportArray[k++] = arr[i++];
                    while (j < right) supportArray[k++] = arr[j++];
                    Array.Copy(supportArray, left, arr, left, right - left);
                }
            }
        }

        public static void MergeSort(NativeArray<uint> arr, int sortSize, ref NativeArray<uint> supportArray)
        {
            if (!arr.IsCreated || sortSize <= 1) return;
            int n = Math.Min(sortSize, arr.Length);
            if (!supportArray.IsCreated || supportArray.Length < n)
            {
                if (supportArray.IsCreated) supportArray.Dispose();
                supportArray = new NativeArray<uint>(n, Allocator.Temp);
            }
            for (int width = 1; width < n; width <<= 1)
            {
                for (int left = 0; left < n; left += width << 1)
                {
                    int mid = Math.Min(left + width, n);
                    int right = Math.Min(left + (width << 1), n);
                    int i = left, j = mid, k = left;
                    while (i < mid && j < right)
                        supportArray[k++] = arr[i] <= arr[j] ? arr[i++] : arr[j++];
                    while (i < mid) supportArray[k++] = arr[i++];
                    while (j < right) supportArray[k++] = arr[j++];
                    for (int m = left; m < right; m++)
                        arr[m] = supportArray[m];
                }
            }
        }

        public static void QuickSort(uint[] arr, int left, int right)
        {
            if (arr == null || left >= right) return;
            int i = left, j = right;
            uint pivot = arr[left + ((right - left) >> 1)];
            while (i <= j)
            {
                while (arr[i] < pivot) i++;
                while (arr[j] > pivot) j--;
                if (i <= j)
                {
                    uint tmp = arr[i]; arr[i] = arr[j]; arr[j] = tmp;
                    i++; j--;
                }
            }
            if (left < j) QuickSort(arr, left, j);
            if (i < right) QuickSort(arr, i, right);
        }

        public static void QuickSort(ulong[] arr, int left, int right)
        {
            if (arr == null || left >= right) return;
            int i = left, j = right;
            ulong pivot = arr[left + ((right - left) >> 1)];
            while (i <= j)
            {
                while (arr[i] < pivot) i++;
                while (arr[j] > pivot) j--;
                if (i <= j)
                {
                    ulong tmp = arr[i]; arr[i] = arr[j]; arr[j] = tmp;
                    i++; j--;
                }
            }
            if (left < j) QuickSort(arr, left, j);
            if (i < right) QuickSort(arr, i, right);
        }

        private struct IdentityGetter<T> : IKeyGetter<T, T> where T : struct
        {
            public T Get(ref T v) => v;
        }

        public static unsafe void QuickSort<T>(int count, void* data) where T : struct, IComparable<T>
        {
            if (data == null || count <= 1) return;
            QuickSort<T, T, IdentityGetter<T>>(data, 0, count - 1);
        }

        public static unsafe void QuickSort<TValue, TKey, TGetter>(int count, void* data)
            where TValue : struct
            where TKey : struct, IComparable<TKey>
            where TGetter : struct, IKeyGetter<TValue, TKey>
        {
            if (data == null || count <= 1) return;
            QuickSort<TValue, TKey, TGetter>(data, 0, count - 1);
        }

        public static unsafe void QuickSort<TValue, TKey, TGetter>(void* data, int left, int right)
            where TValue : struct
            where TKey : struct, IComparable<TKey>
            where TGetter : struct, IKeyGetter<TValue, TKey>
        {
            if (data == null || left >= right) return;
            TGetter getter = default;
            int i = left, j = right;
            TValue pivotVal = UnsafeUtility.ReadArrayElement<TValue>(data, left + ((right - left) >> 1));
            TKey pivot = getter.Get(ref pivotVal);
            while (i <= j)
            {
                while (true)
                {
                    TValue vi = UnsafeUtility.ReadArrayElement<TValue>(data, i);
                    if (getter.Get(ref vi).CompareTo(pivot) < 0) i++;
                    else break;
                }
                while (true)
                {
                    TValue vj = UnsafeUtility.ReadArrayElement<TValue>(data, j);
                    if (getter.Get(ref vj).CompareTo(pivot) > 0) j--;
                    else break;
                }
                if (i <= j)
                {
                    TValue tmp = UnsafeUtility.ReadArrayElement<TValue>(data, i);
                    UnsafeUtility.WriteArrayElement(data, i, UnsafeUtility.ReadArrayElement<TValue>(data, j));
                    UnsafeUtility.WriteArrayElement(data, j, tmp);
                    i++;
                    j--;
                }
            }
            if (left < j) QuickSort<TValue, TKey, TGetter>(data, left, j);
            if (i < right) QuickSort<TValue, TKey, TGetter>(data, i, right);
        }

        public static void RadixSort(uint[] arr, int sortSize, ref uint[] supportArray, int radixBits = 8)
        {
            if (arr == null || sortSize <= 1) return;
            int n = Math.Min(sortSize, arr.Length);
            if (radixBits <= 0 || radixBits > 16) radixBits = 8;
            if (supportArray == null || supportArray.Length < n)
                supportArray = new uint[n];
            int bucketCount = 1 << radixBits;
            uint mask = (uint)(bucketCount - 1);
            int[] counts = new int[bucketCount];
            uint[] src = arr;
            uint[] dst = supportArray;
            for (int shift = 0; shift < 32; shift += radixBits)
            {
                Array.Clear(counts, 0, bucketCount);
                for (int i = 0; i < n; i++)
                    counts[(src[i] >> shift) & mask]++;
                int sum = 0;
                for (int b = 0; b < bucketCount; b++)
                {
                    int c = counts[b];
                    counts[b] = sum;
                    sum += c;
                }
                for (int i = 0; i < n; i++)
                {
                    uint val = src[i];
                    uint bucket = (val >> shift) & mask;
                    dst[counts[bucket]++] = val;
                }
                var tmp = src; src = dst; dst = tmp;
            }
            if (!ReferenceEquals(src, arr))
                Array.Copy(src, arr, n);
        }

        public static void RadixSort(NativeArray<uint> array, int sortSize, ref NativeArray<uint> supportArray, int radixBits = 8)
        {
            if (!array.IsCreated || sortSize <= 1) return;
            int n = Math.Min(sortSize, array.Length);
            if (radixBits <= 0 || radixBits > 16) radixBits = 8;
            if (!supportArray.IsCreated || supportArray.Length < n)
            {
                if (supportArray.IsCreated) supportArray.Dispose();
                supportArray = new NativeArray<uint>(n, Allocator.Temp);
            }
            int bucketCount = 1 << radixBits;
            uint mask = (uint)(bucketCount - 1);
            int[] counts = new int[bucketCount];
            bool swapped = false;
            for (int shift = 0; shift < 32; shift += radixBits)
            {
                var src = swapped ? supportArray : array;
                var dst = swapped ? array : supportArray;
                Array.Clear(counts, 0, bucketCount);
                for (int i = 0; i < n; i++)
                    counts[(src[i] >> shift) & mask]++;
                int sum = 0;
                for (int b = 0; b < bucketCount; b++)
                {
                    int c = counts[b];
                    counts[b] = sum;
                    sum += c;
                }
                for (int i = 0; i < n; i++)
                {
                    uint val = src[i];
                    uint bucket = (val >> shift) & mask;
                    dst[counts[bucket]++] = val;
                }
                swapped = !swapped;
            }
            if (swapped)
            {
                for (int i = 0; i < n; i++)
                    array[i] = supportArray[i];
            }
        }

        public unsafe partial struct FixedBufferStringQueue
        {
            private byte* m_ReadCursor;
            private byte* m_WriteCursor;
            private readonly byte* m_BufferEnd;
            private readonly byte* m_BufferStart;
            private readonly int m_BufferLength;

            public int Count { get; private set; }

            public FixedBufferStringQueue(byte* ptr, int length)
            {
                m_BufferStart = ptr;
                m_BufferLength = length;
                m_BufferEnd = ptr + length;
                m_ReadCursor = ptr;
                m_WriteCursor = ptr;
                Count = 0;
                Clear();
            }

            public bool TryPush(string v)
            {
                if (v == null || m_BufferStart == null) return false;
                int size = v.Length * sizeof(char) + sizeof(int);
                if (m_WriteCursor + size >= m_BufferEnd) return false;
                *(int*)m_WriteCursor = v.Length;
                m_WriteCursor += sizeof(int);
                char* dst = (char*)m_WriteCursor;
                for (int i = 0; i < v.Length; i++)
                    dst[i] = v[i];
                m_WriteCursor += v.Length * sizeof(char);
                Count++;
                return true;
            }

            public bool TryPop(out string v)
            {
                if (Count <= 0 || m_ReadCursor >= m_WriteCursor)
                {
                    v = null;
                    return false;
                }
                int len = *(int*)m_ReadCursor;
                m_ReadCursor += sizeof(int);
                v = new string((char*)m_ReadCursor, 0, len);
                m_ReadCursor += len * sizeof(char);
                Count--;
                return true;
            }

            public void Clear()
            {
                m_WriteCursor = m_BufferStart;
                m_ReadCursor = m_BufferStart;
                Count = 0;
            }
        }
    }
}
