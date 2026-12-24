// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Globalization;
using System.Text;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
#if MEMORY_PROFILER_API_PUBLIC || UNITY_2022_2_OR_NEWER
using Unity.Profiling.Memory;
#else
using UnityEngine.Profiling.Memory.Experimental;
#endif

namespace Unity.MemoryProfiler
{
    internal static class MetadataInjector
    {
        static DefaultMetadataCollector s_DefaultCollector;
        static bool s_DefaultSubscribed;
        static int s_ActiveCustomCollectorCount;

        [ThreadStatic]
        static bool s_CreatingDefaultCollector;

        internal static bool ConsumeDefaultCollectorCreationFlag()
        {
            if (!s_CreatingDefaultCollector)
                return false;
            s_CreatingDefaultCollector = false;
            return true;
        }

        internal static void OnCustomCollectorCreated()
        {
            s_ActiveCustomCollectorCount++;
            if (s_DefaultSubscribed && s_DefaultCollector != null)
            {
                s_DefaultCollector.SetDefaultSubscription(false);
                s_DefaultSubscribed = false;
            }
        }

        internal static void OnCustomCollectorDisposed()
        {
            if (s_ActiveCustomCollectorCount > 0)
                s_ActiveCustomCollectorCount--;

            if (s_ActiveCustomCollectorCount == 0 && !s_DefaultSubscribed && s_DefaultCollector != null)
            {
                s_DefaultCollector.SetDefaultSubscription(true);
                s_DefaultSubscribed = true;
            }
        }

#if !MEMPROFILER_DISABLE_METADATA_INJECTOR
#if UNITY_EDITOR
        [InitializeOnLoadMethod]
        static void InitializeEditor()
        {
            InstallDefaultCollector();
        }
#else
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        static void InitializeRuntime()
        {
            InstallDefaultCollector();
        }
#endif
#endif

        internal static void InstallDefaultCollector()
        {
            if (s_DefaultCollector != null)
            {
                if (s_DefaultSubscribed)
                {
                    s_DefaultCollector.SetDefaultSubscription(false);
                    s_DefaultSubscribed = false;
                }
                s_DefaultCollector.Dispose();
                s_DefaultCollector = null;
            }

            s_CreatingDefaultCollector = true;
            try
            {
                s_DefaultCollector = new DefaultMetadataCollector();
                if (s_ActiveCustomCollectorCount == 0)
                {
                    s_DefaultSubscribed = true;
                }
                else
                {
                    s_DefaultCollector.SetDefaultSubscription(false);
                    s_DefaultSubscribed = false;
                }
            }
            finally
            {
                s_CreatingDefaultCollector = false;
            }
        }

        static void AppendDuration(StringBuilder sb, double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0.0)
                seconds = 0.0;

            var ts = TimeSpan.FromSeconds(seconds);
            int totalHours = (int)ts.TotalHours;
            if (totalHours < 10) sb.Append('0');
            sb.Append(totalHours).Append(':');
            if (ts.Minutes < 10) sb.Append('0');
            sb.Append(ts.Minutes).Append(':');
            if (ts.Seconds < 10) sb.Append('0');
            sb.Append(ts.Seconds).Append('.');
            int ms = ts.Milliseconds;
            if (ms < 100) sb.Append('0');
            if (ms < 10) sb.Append('0');
            sb.Append(ms);
        }

        sealed class DefaultMetadataCollector : MetadataCollect
        {
            readonly StringBuilder m_Builder = new StringBuilder(256);

#if MEMORY_PROFILER_API_PUBLIC || UNITY_2022_2_OR_NEWER
            public override void CollectMetadata(MemorySnapshotMetadata data)
            {
                if (data == null)
                    return;

                m_Builder.Clear();
                if (!string.IsNullOrEmpty(data.Description))
                    m_Builder.Append(data.Description);

                m_Builder.Append("Project name: ").Append(Application.productName).Append('\n');
                m_Builder.Append("This Memory Snapshot capture started at ")
                    .Append(DateTime.UtcNow.ToString(CultureInfo.InvariantCulture))
                    .Append(" (UTC)\n");
                m_Builder.Append("Time.frameCount: ").Append(Time.frameCount).Append('\n');
                m_Builder.Append("Time.realtimeSinceStartup: ");
                AppendDuration(m_Builder, Time.realtimeSinceStartup);
                m_Builder.Append('\n');
#if UNITY_EDITOR
                m_Builder.Append("EditorApplication.timeSinceStartup: ");
                AppendDuration(m_Builder, EditorApplication.timeSinceStartup);
                m_Builder.Append('\n');
#endif
                data.Description = m_Builder.ToString();
            }
#else
            public override void CollectMetadata(MetaData data)
            {
                if (data == null)
                    return;

                data.content = "Project name: " + Application.productName;
                data.platform = string.Empty;
            }
#endif
        }
    }
}
