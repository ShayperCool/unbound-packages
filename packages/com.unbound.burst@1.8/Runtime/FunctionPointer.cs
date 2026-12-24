// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Unity.Burst
{
    public interface IFunctionPointer
    {
        [Obsolete("This method will be removed in a future version of Burst")]
        IFunctionPointer FromIntPtr(IntPtr ptr);
    }

    public readonly struct FunctionPointer<T> : IFunctionPointer
    {
        private readonly IntPtr _ptr;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public FunctionPointer(IntPtr ptr)
        {
            _ptr = ptr;
        }

        public IntPtr Value
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _ptr;
        }

        public bool IsCreated
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _ptr != IntPtr.Zero;
        }

        public T Invoke
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if (BurstCompiler.TryGetRegisteredDelegate(_ptr, out Delegate cached) && cached is T typed)
                {
                    return typed;
                }
                return (T)(object)Marshal.GetDelegateForFunctionPointer(_ptr, typeof(T));
            }
        }

        IFunctionPointer IFunctionPointer.FromIntPtr(IntPtr ptr)
        {
            return new FunctionPointer<T>(ptr);
        }
    }
}
