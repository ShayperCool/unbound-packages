using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

namespace Unity.Collections
{
    [NativeContainer]
    public unsafe struct NativeReference<T> : INativeDisposable, IEquatable<NativeReference<T>> where T : unmanaged
    {
        [NativeDisableUnsafePtrRestriction]
        internal void* m_Data;
        internal AllocatorManager.AllocatorHandle m_AllocatorLabel;

#if ENABLE_UNITY_COLLECTIONS_CHECKS
        internal AtomicSafetyHandle m_Safety;
#endif

        public NativeReference(AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options = NativeArrayOptions.ClearMemory)
        {
            m_AllocatorLabel = allocator;
            m_Data = AllocatorManager.Allocate<T>(allocator, 1);
            if (options == NativeArrayOptions.ClearMemory)
                UnsafeUtility.MemClear(m_Data, sizeof(T));
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = allocator.ToAllocator == Allocator.Temp
                ? AtomicSafetyHandle.GetTempMemoryHandle()
                : AtomicSafetyHandle.Create();
#endif
        }

        public NativeReference(T value, AllocatorManager.AllocatorHandle allocator)
            : this(allocator, NativeArrayOptions.UninitializedMemory)
        {
            *(T*)m_Data = value;
        }

        public bool IsCreated => m_Data != null;

        public T Value
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                CheckRead();
                return *(T*)m_Data;
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                CheckWrite();
                *(T*)m_Data = value;
            }
        }

        public void CopyFrom(NativeReference<T> reference) => Copy(this, reference);

        public void CopyTo(NativeReference<T> reference) => Copy(reference, this);

        public static void Copy(NativeReference<T> dst, NativeReference<T> src)
        {
            src.CheckRead();
            dst.CheckWrite();
            UnsafeUtility.MemCpy(dst.m_Data, src.m_Data, sizeof(T));
        }

        public ReadOnly AsReadOnly()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ReadOnly(m_Data, m_Safety);
#else
            return new ReadOnly(m_Data);
#endif
        }

        public static implicit operator ReadOnly(NativeReference<T> nativeReference) => nativeReference.AsReadOnly();

        public bool Equals(NativeReference<T> other) => Value.Equals(other.Value);
        public override bool Equals(object obj) => obj is NativeReference<T> other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();

        public static bool operator ==(NativeReference<T> left, NativeReference<T> right) => left.Equals(right);
        public static bool operator !=(NativeReference<T> left, NativeReference<T> right) => !left.Equals(right);

        public void Dispose()
        {
            if (m_Data == null) return;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckDeallocateAndThrow(m_Safety);
                AtomicSafetyHandle.Release(m_Safety);
            }
            m_Safety = default;
#endif
            AllocatorManager.Free(m_AllocatorLabel, (T*)m_Data, 1);
            m_Data = null;
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (m_Data == null) return inputDeps;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            var safety = m_Safety;
            m_Safety = default;
            var handle = new UnsafeDisposeJob { Ptr = m_Data, Allocator = m_AllocatorLabel, Safety = safety }.Schedule(inputDeps);
#else
            var handle = new UnsafeDisposeJob { Ptr = m_Data, Allocator = m_AllocatorLabel }.Schedule(inputDeps);
#endif
            m_Data = null;
            return handle;
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CheckRead()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CheckWrite()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public readonly struct ReadOnly
        {
            [NativeDisableUnsafePtrRestriction]
            private readonly void* m_Data;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            private readonly AtomicSafetyHandle m_Safety;
            internal ReadOnly(void* data, AtomicSafetyHandle safety) { m_Data = data; m_Safety = safety; }
#else
            internal ReadOnly(void* data) { m_Data = data; }
#endif
            public T Value
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get
                {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                    AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
                    return *(T*)m_Data;
                }
            }
        }
    }
}

namespace Unity.Collections.LowLevel.Unsafe
{
    public static unsafe class NativeReferenceUnsafeUtility
    {
        public static T* GetUnsafePtr<T>(this NativeReference<T> reference) where T : unmanaged
        {
            reference.CheckWrite();
            return (T*)reference.m_Data;
        }

        public static T* GetUnsafeReadOnlyPtr<T>(this NativeReference<T> reference) where T : unmanaged
        {
            reference.CheckRead();
            return (T*)reference.m_Data;
        }

        public static T* GetUnsafePtrWithoutChecks<T>(this NativeReference<T> reference) where T : unmanaged
            => (T*)reference.m_Data;
    }
}
