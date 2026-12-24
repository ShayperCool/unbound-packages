// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
#if MEMORY_PROFILER_API_PUBLIC || UNITY_2022_2_OR_NEWER
using Unity.Profiling.Memory;
using CoreMemoryProfiler = Unity.Profiling.Memory.MemoryProfiler;
#else
using UnityEngine.Profiling.Memory.Experimental;
using CoreMemoryProfiler = UnityEngine.Profiling.Memory.Experimental.MemoryProfiler;
#endif

namespace Unity.MemoryProfiler
{
    /// <summary>
    /// Base class for injecting custom metadata into captured memory snapshots.
    /// Constructing a derived instance suppresses the built-in default metadata collector
    /// until all active custom collectors have been disposed.
    /// </summary>
    public abstract class MetadataCollect : IDisposable
    {
        bool m_Disposed;
        readonly bool m_IsDefaultCollector;
#if MEMORY_PROFILER_API_PUBLIC || UNITY_2022_2_OR_NEWER
        Action<MemorySnapshotMetadata> m_Callback;
#else
        Action<MetaData> m_Callback;
#endif

        protected MetadataCollect()
        {
            m_IsDefaultCollector = MetadataInjector.ConsumeDefaultCollectorCreationFlag();
            m_Callback = CollectMetadata;

            if (m_IsDefaultCollector)
            {
                SubscribeCallback(m_Callback);
            }
            else
            {
                MetadataInjector.OnCustomCollectorCreated();
                SubscribeCallback(m_Callback);
            }
        }

#if MEMORY_PROFILER_API_PUBLIC || UNITY_2022_2_OR_NEWER
        public abstract void CollectMetadata(MemorySnapshotMetadata data);

        static void SubscribeCallback(Action<MemorySnapshotMetadata> cb) => CoreMemoryProfiler.CreatingMetadata += cb;
        static void UnsubscribeCallback(Action<MemorySnapshotMetadata> cb) => CoreMemoryProfiler.CreatingMetadata -= cb;
#else
        public abstract void CollectMetadata(MetaData data);

        static void SubscribeCallback(Action<MetaData> cb) => CoreMemoryProfiler.createMetaData += cb;
        static void UnsubscribeCallback(Action<MetaData> cb) => CoreMemoryProfiler.createMetaData -= cb;
#endif

        public void Dispose()
        {
            if (m_Disposed)
                return;

            m_Disposed = true;
            var cb = m_Callback;
            m_Callback = null;
            if (cb != null)
                UnsubscribeCallback(cb);

            if (!m_IsDefaultCollector)
                MetadataInjector.OnCustomCollectorDisposed();
        }

        internal void SetDefaultSubscription(bool subscribe)
        {
            if (m_Disposed || m_Callback == null)
                return;

            if (subscribe)
                SubscribeCallback(m_Callback);
            else
                UnsubscribeCallback(m_Callback);
        }
    }
}
