using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Collections
{
    public static unsafe class HashSetExtensions
    {
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList128Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList32Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList4096Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList512Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList64Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeArray<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList128Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList32Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList4096Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList512Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList64Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeArray<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList128Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList32Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList4096Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList512Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList64Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeArray<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList128Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList32Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList4096Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList512Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList64Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeArray<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList128Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList32Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList4096Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList512Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.FixedList64Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeArray<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.NativeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList128Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList32Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList4096Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList512Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.FixedList64Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeArray<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.NativeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
    }
}

namespace Unity.Collections.LowLevel.Unsafe
{
    public static unsafe class HashSetExtensions
    {
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList128Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList32Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList4096Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList512Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList64Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeArray<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList128Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList32Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList4096Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList512Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList64Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeArray<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void ExceptWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Data) { container.Clear(); return; }
            foreach (var item in other) container.Remove(item);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList128Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList32Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList4096Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList512Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList64Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeArray<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList128Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList32Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList4096Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList512Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList64Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeArray<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void IntersectWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Data) return;
            using var keep = new Unity.Collections.NativeList<T>(Unity.Collections.Allocator.Temp);
            foreach (var item in other) if (container.Contains(item)) keep.Add(in item);
            container.Clear();
            for (int i = 0; i < keep.Length; i++) container.Add(keep[i]);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList128Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList32Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList4096Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList512Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.FixedList64Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeArray<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> container, Unity.Collections.NativeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList128Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList32Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList4096Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList512Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.FixedList64Bytes<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeArray<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Data.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> container, Unity.Collections.NativeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data != null && container.m_Data.m_Data == other.m_Inner.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeList<T> other) where T : unmanaged, System.IEquatable<T>
        {
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T> other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Data.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
        public static void UnionWith<T>(this ref Unity.Collections.NativeParallelHashSet<T> container, Unity.Collections.LowLevel.Unsafe.UnsafeParallelHashSet<T>.ReadOnly other) where T : unmanaged, System.IEquatable<T>
        {
            if (container.m_Data.m_Data.m_Data != null && container.m_Data.m_Data.m_Data == other.m_Inner.m_Data) return;
            foreach (var item in other) container.Add(item);
        }
    }
}
