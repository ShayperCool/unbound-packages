using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.U2D.Animation
{
    internal unsafe struct NativeCustomSlice<T> where T : struct
    {
        [NativeDisableUnsafePtrRestriction]
        public IntPtr data;
        public int length;
        public int stride;

        public NativeCustomSlice(NativeSlice<T> nativeSlice)
        {
            data = new IntPtr(NativeSliceUnsafeUtility.GetUnsafeReadOnlyPtr(nativeSlice));
            length = nativeSlice.Length;
            stride = nativeSlice.Stride;
        }

        public T this[int index] => UnsafeUtility.ReadArrayElementWithStride<T>(data.ToPointer(), index, stride);

        public static NativeCustomSlice<T> Default()
        {
            return new NativeCustomSlice<T>
            {
                data = IntPtr.Zero,
                length = 0,
                stride = 0
            };
        }
    }
}
