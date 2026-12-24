// MIT License - Copyright (c) 2026 Unbound Contributors
using System.Collections.Generic;
using UnityEngine;

namespace Cinemachine
{
    internal class TargetPositionCache
    {
        public static bool UseCache;
        public const float CacheStepSize = 1f / 60f;

        public enum Mode
        {
            Disabled = 0,
            Record = 1,
            Playback = 2
        }

        private static Mode m_CacheMode = Mode.Disabled;
        public static Mode CacheMode
        {
            get => m_CacheMode;
            set
            {
                if (value == m_CacheMode)
                    return;
                m_CacheMode = value;
                switch (value)
                {
                    case Mode.Disabled:
                        ClearCache();
                        break;
                    case Mode.Record:
                        ClearCache();
                        break;
                    case Mode.Playback:
                        CreatePlaybackCurves();
                        break;
                }
            }
        }

        public static bool IsRecording => UseCache && m_CacheMode == Mode.Record;
        public static bool CurrentPlaybackTimeValid => UseCache && m_CacheMode == Mode.Playback && HasHurrentTimeWindow;
        public static bool IsEmpty => m_Cache == null || m_Cache.Count == 0;

        public struct TimeRange
        {
            public float Start;
            public float End;
            public bool IsEmpty => End < Start;
            public bool Contains(float time) => time >= Start && time <= End;
            public static TimeRange Empty => new TimeRange { Start = float.MaxValue, End = float.MinValue };
            public void Include(float time)
            {
                Start = Mathf.Min(Start, time);
                End = Mathf.Max(End, time);
            }
        }

        public static TimeRange CacheTimeRange => m_CacheTimeRange;
        public static bool HasHurrentTimeWindow => !m_CacheTimeRange.IsEmpty && m_CacheTimeRange.Contains(CurrentTime);
        public static float CurrentTime;
        public static int CurrentFrame;
        public static bool IsCameraCut;

        private struct Item
        {
            public Vector3 Pos;
            public Quaternion Rot;
            public static Item Lerp(Item a, Item b, float t)
            {
                return new Item
                {
                    Pos = Vector3.LerpUnclamped(a.Pos, b.Pos, t),
                    Rot = Quaternion.SlerpUnclamped(a.Rot, b.Rot, t)
                };
            }
            public static Item Empty => new Item { Pos = Vector3.zero, Rot = Quaternion.identity };
        }

        private class CacheEntry
        {
            public struct RecordingItem
            {
                public float Time;
                public bool IsCut;
                public Item Item;
            }

            public CacheCurve Curve;
            private readonly List<RecordingItem> RawItems = new List<RecordingItem>();

            public void AddRawItem(float time, bool isCut, Transform target)
            {
                float endTime = time - CacheStepSize;
                int maxItem = RawItems.Count - 1;
                int lastToKeep = maxItem;
                while (lastToKeep > 1 && RawItems[lastToKeep - 1].Time > endTime)
                    --lastToKeep;

                var entry = new RecordingItem
                {
                    Time = time,
                    IsCut = isCut,
                    Item = new Item { Pos = target.position, Rot = target.rotation }
                };
                if (lastToKeep < maxItem)
                    RawItems[lastToKeep] = entry;
                else
                    RawItems.Add(entry);
            }

            public void CreateCurves()
            {
                if (RawItems.Count == 0)
                    return;
                float start = RawItems[0].Time;
                float end = RawItems[RawItems.Count - 1].Time;
                Curve = new CacheCurve(start, end, CacheStepSize);
                for (int i = 0; i < RawItems.Count; ++i)
                    Curve.Add(RawItems[i].Item);
            }
        }

        private class CacheCurve
        {
            public float StartTime;
            public float StepSize;
            private readonly List<Item> m_Cache = new List<Item>();

            public int Count => m_Cache.Count;

            public CacheCurve(float startTime, float endTime, float stepSize)
            {
                StepSize = stepSize;
                StartTime = startTime;
                m_Cache.Capacity = Mathf.Max(1, Mathf.CeilToInt((endTime - startTime) / stepSize) + 1);
            }

            public void Add(Item item)
            {
                m_Cache.Add(item);
            }

            public Item Evaluate(float time)
            {
                int numItems = m_Cache.Count;
                if (numItems == 0)
                    return Item.Empty;
                float s = time - StartTime;
                int index = Mathf.Clamp(Mathf.FloorToInt(s / StepSize), 0, numItems - 1);
                float v = (s - index * StepSize) / StepSize;
                if (v < 0.0001f || index == numItems - 1)
                    return m_Cache[index];
                return Item.Lerp(m_Cache[index], m_Cache[index + 1], v);
            }
        }

        private static Dictionary<Transform, CacheEntry> m_Cache;
        private static TimeRange m_CacheTimeRange = TimeRange.Empty;

        public static void ClearCache()
        {
            m_Cache = IsRecording ? new Dictionary<Transform, CacheEntry>() : null;
            m_CacheTimeRange = TimeRange.Empty;
            CurrentTime = 0f;
            CurrentFrame = 0;
            IsCameraCut = false;
        }

        private static void CreatePlaybackCurves()
        {
            if (m_Cache == null)
                m_Cache = new Dictionary<Transform, CacheEntry>();
            foreach (var kv in m_Cache)
                kv.Value.CreateCurves();
        }

        public static Vector3 GetTargetPosition(Transform target)
        {
            if (!UseCache || CacheMode == Mode.Disabled)
                return target.position;
            if (CacheMode == Mode.Record && !m_CacheTimeRange.IsEmpty && CurrentTime < m_CacheTimeRange.End - 0.1f)
                ClearCache();
            if (CacheMode == Mode.Playback && !HasHurrentTimeWindow)
                return target.position;

            if (m_Cache == null)
                m_Cache = new Dictionary<Transform, CacheEntry>();
            if (!m_Cache.TryGetValue(target, out CacheEntry entry))
            {
                if (CacheMode != Mode.Record)
                    return target.position;
                entry = new CacheEntry();
                m_Cache.Add(target, entry);
            }
            if (CacheMode == Mode.Record)
            {
                entry.AddRawItem(CurrentTime, IsCameraCut, target);
                m_CacheTimeRange.Include(CurrentTime);
                return target.position;
            }
            if (entry.Curve == null)
                return target.position;
            return entry.Curve.Evaluate(CurrentTime).Pos;
        }

        public static Quaternion GetTargetRotation(Transform target)
        {
            if (!UseCache || CacheMode == Mode.Disabled)
                return target.rotation;
            if (CacheMode == Mode.Playback && !HasHurrentTimeWindow)
                return target.rotation;
            if (m_Cache == null || !m_Cache.TryGetValue(target, out CacheEntry entry) || entry.Curve == null)
                return target.rotation;
            if (CacheMode == Mode.Record)
                return target.rotation;
            return entry.Curve.Evaluate(CurrentTime).Rot;
        }
    }
}
