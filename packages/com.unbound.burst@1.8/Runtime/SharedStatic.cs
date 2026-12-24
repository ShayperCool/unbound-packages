// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;
using Unity.Burst.LowLevel;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace Unity.Burst
{
    public readonly unsafe struct SharedStatic<T> where T : struct
    {
        private readonly void* _buffer;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private SharedStatic(void* buffer)
        {
            _buffer = buffer;
        }

        public ref T Data
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => ref UnsafeUtility.AsRef<T>(_buffer);
        }

        public void* UnsafeDataPointer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _buffer;
        }

        public static SharedStatic<T> GetOrCreate<TContext>(uint alignment = 0U)
        {
            return GetOrCreateUnsafe(alignment, BurstRuntime.GetHashCode64<TContext>(), 0L);
        }

        public static SharedStatic<T> GetOrCreate<TContext, TSubContext>(uint alignment = 0U)
        {
            return GetOrCreateUnsafe(alignment, BurstRuntime.GetHashCode64<TContext>(), BurstRuntime.GetHashCode64<TSubContext>());
        }

        public static SharedStatic<T> GetOrCreate(Type contextType, uint alignment = 0U)
        {
            return GetOrCreateUnsafe(alignment, BurstRuntime.GetHashCode64(contextType), 0L);
        }

        public static SharedStatic<T> GetOrCreate(Type contextType, Type subContextType, uint alignment = 0U)
        {
            return GetOrCreateUnsafe(alignment, BurstRuntime.GetHashCode64(contextType), BurstRuntime.GetHashCode64(subContextType));
        }

        public static SharedStatic<T> GetOrCreatePartiallyUnsafeWithHashCode<TSubContext>(uint alignment, long hashCode)
        {
            return GetOrCreateUnsafe(alignment, hashCode, BurstRuntime.GetHashCode64<TSubContext>());
        }

        public static SharedStatic<T> GetOrCreatePartiallyUnsafeWithSubHashCode<TContext>(uint alignment, long subHashCode)
        {
            return GetOrCreateUnsafe(alignment, BurstRuntime.GetHashCode64<TContext>(), subHashCode);
        }

        public static SharedStatic<T> GetOrCreateUnsafe(uint alignment, long hashCode, long subHashCode)
        {
            uint sizeOf = (uint)UnsafeUtility.SizeOf<T>();
            if (sizeOf == 0U)
            {
                throw new ArgumentException("SharedStatic<T> element size must be greater than zero.");
            }

            uint effectiveAlignment = alignment == 0U ? 4U : alignment;
            var key = new Hash128(unchecked((ulong)hashCode), unchecked((ulong)subHashCode));
            void* buffer = BurstCompilerService.GetOrCreateSharedMemory(ref key, sizeOf, effectiveAlignment);
            if (buffer == null)
            {
                throw new InvalidOperationException(
                    $"SharedStatic<{typeof(T).FullName}> could not be created for key (0x{hashCode:X16}, 0x{subHashCode:X16}) with size {sizeOf}: an incompatible size was already registered for this key.");
            }

            return new SharedStatic<T>(buffer);
        }
    }
}
