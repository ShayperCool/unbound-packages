using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.U2D.Animation
{
    internal static class NativeArrayHelpers
    {
        public static void ResizeIfNeeded<T>(ref NativeArray<T> nativeArray, int size, Allocator allocator = Allocator.Persistent) where T : struct
        {
            if (nativeArray.IsCreated && nativeArray.Length == size)
                return;
            if (nativeArray.IsCreated)
                nativeArray.Dispose();
            if (size > 0)
                nativeArray = new NativeArray<T>(size, allocator);
        }

        public static void DisposeIfCreated<T>(this NativeArray<T> nativeArray) where T : struct
        {
            if (nativeArray.IsCreated)
                nativeArray.Dispose();
        }
    }
}
