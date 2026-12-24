// Clean-room ArrayExtensions implementation for managed arrays, NativeArrays, and TransformAccessArrays.
using System;
using Unity.Collections;
using UnityEngine.Jobs;

namespace UnityEngine.Rendering
{
    public static partial class ArrayExtensions
    {
        public static void ResizeArray<T>(this ref NativeArray<T> array, int capacity) where T : struct
        {
            if (capacity < 0)
                capacity = 0;

            var newArray = new NativeArray<T>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            if (array.IsCreated)
            {
                int copyLen = Math.Min(array.Length, capacity);
                if (copyLen > 0)
                    NativeArray<T>.Copy(array, newArray, copyLen);
                array.Dispose();
            }
            array = newArray;
        }

        public static void ResizeArray(this ref TransformAccessArray array, int capacity)
        {
            if (capacity < 0)
                capacity = 0;

            var newArray = new TransformAccessArray(capacity);
            if (array.isCreated)
            {
                int copyLen = Math.Min(array.length, capacity);
                for (int i = 0; i < copyLen; i++)
                    newArray.Add(array[i]);
                array.Dispose();
            }
            array = newArray;
        }

        public static void ResizeArray<T>(ref T[] array, int capacity)
        {
            if (capacity < 0)
                capacity = 0;
            if (array == null)
                array = new T[capacity];
            else
                Array.Resize(ref array, capacity);
        }

        public static void FillArray<T>(this ref NativeArray<T> array, in T value, int startIndex = 0, int length = -1) where T : unmanaged
        {
            if (!array.IsCreated || array.Length == 0)
                return;
            int start = Math.Max(0, startIndex);
            int count = length < 0 ? array.Length - start : Math.Min(length, array.Length - start);
            for (int i = 0; i < count; i++)
                array[start + i] = value;
        }
    }
}
