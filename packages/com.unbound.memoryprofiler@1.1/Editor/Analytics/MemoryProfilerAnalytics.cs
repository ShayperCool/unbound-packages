// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;

namespace Unity.MemoryProfiler.Editor
{
    /// <summary>
    /// Structured Editor telemetry event payloads matching the serialization contract.
    /// Records events locally in bounded session buffers without external network transmission.
    /// </summary>
    internal static class MemoryProfilerAnalytics
    {
        const int k_MaxRecordedEvents = 256;

        internal static class CapturedSnapshotEvent
        {
            [Serializable]
            internal struct Payload
            {
                public string subtype;
                public float duration;
                public bool success;
            }
        }

        internal static class ImportSnapshotEvent
        {
            [Serializable]
            internal struct Payload
            {
                public string subtype;
                public float duration;
            }
        }

        [Serializable]
        internal struct InteractionViewEventPayload
        {
            public string subtype;
            public string viewname;
            public string filename;
        }

        internal static class LoadSnapshotEvent
        {
            [Serializable]
            internal struct Payload
            {
                public string subtype;
                public float duration;
                public bool success;
                public int shown;
                public int show;
                public string fileName;
            }
        }

        internal static class OpenViewEvent
        {
            [Serializable]
            internal struct Payload
            {
                public string subtype;
                public string viewname;
                public int shown;
                public float duration;
            }
        }

        static readonly List<CapturedSnapshotEvent.Payload> s_CaptureEvents = new List<CapturedSnapshotEvent.Payload>();
        static readonly List<ImportSnapshotEvent.Payload> s_ImportEvents = new List<ImportSnapshotEvent.Payload>();
        static readonly List<InteractionViewEventPayload> s_InteractionEvents = new List<InteractionViewEventPayload>();
        static readonly List<LoadSnapshotEvent.Payload> s_LoadEvents = new List<LoadSnapshotEvent.Payload>();
        static readonly List<OpenViewEvent.Payload> s_OpenViewEvents = new List<OpenViewEvent.Payload>();

        static void AppendBounded<T>(List<T> list, in T item)
        {
            if (list.Count >= k_MaxRecordedEvents)
                list.RemoveAt(0);
            list.Add(item);
        }

        public static void RecordCapture(string subtype, float durationSec, bool success)
        {
            AppendBounded(s_CaptureEvents, new CapturedSnapshotEvent.Payload
            {
                subtype = subtype ?? string.Empty,
                duration = durationSec,
                success = success
            });
        }

        public static void RecordImport(string subtype, float durationSec)
        {
            AppendBounded(s_ImportEvents, new ImportSnapshotEvent.Payload
            {
                subtype = subtype ?? string.Empty,
                duration = durationSec
            });
        }

        public static void RecordInteraction(string subtype, string viewName, string fileName)
        {
            AppendBounded(s_InteractionEvents, new InteractionViewEventPayload
            {
                subtype = subtype ?? string.Empty,
                viewname = viewName ?? string.Empty,
                filename = fileName ?? string.Empty
            });
        }

        public static void RecordLoad(string subtype, float durationSec, bool success, int shown, int show, string fileName)
        {
            AppendBounded(s_LoadEvents, new LoadSnapshotEvent.Payload
            {
                subtype = subtype ?? string.Empty,
                duration = durationSec,
                success = success,
                shown = shown,
                show = show,
                fileName = fileName ?? string.Empty
            });
        }

        public static void RecordOpenView(string subtype, string viewName, int shown, float durationSec)
        {
            AppendBounded(s_OpenViewEvents, new OpenViewEvent.Payload
            {
                subtype = subtype ?? string.Empty,
                viewname = viewName ?? string.Empty,
                shown = shown,
                duration = durationSec
            });
        }

        public static void ClearSessionEvents()
        {
            s_CaptureEvents.Clear();
            s_ImportEvents.Clear();
            s_InteractionEvents.Clear();
            s_LoadEvents.Clear();
            s_OpenViewEvents.Clear();
        }
    }
}
