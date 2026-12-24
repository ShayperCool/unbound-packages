// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;

namespace UnityEngine.Timeline
{
    public abstract class Marker : ScriptableObject, IMarker
    {
        [SerializeField]
        private double m_Time;

        public TrackAsset parent { get; private set; }

        public double time
        {
            get => m_Time;
            set => m_Time = Math.Max(0.0, double.IsNaN(value) ? 0.0 : value);
        }

        void IMarker.Initialize(TrackAsset parentTrack)
        {
            if (parent == null)
            {
                parent = parentTrack;
                OnInitialize(parentTrack);
            }
            else
            {
                parent = parentTrack;
            }
        }

        public virtual void OnInitialize(TrackAsset aPent)
        {
        }
    }

    [Serializable]
    internal struct MarkerList : ISerializationCallbackReceiver
    {
        [SerializeField]
        private List<ScriptableObject> m_Objects;

        [NonSerialized]
        private List<IMarker> m_Cache;

        [NonSerialized]
        private bool m_CacheDirty;

        public MarkerList(int capacity)
        {
            m_Objects = new List<ScriptableObject>(capacity);
            m_Cache = new List<IMarker>(capacity);
            m_CacheDirty = false;
        }

        internal bool IsNullInternal => m_Objects == null;

        public int Count
        {
            get
            {
                BuildCache();
                return m_Cache.Count;
            }
        }

        public IMarker this[int idx]
        {
            get
            {
                BuildCache();
                return m_Cache[idx];
            }
        }

        public void Add(ScriptableObject item)
        {
            if (item == null)
                return;
            if (m_Objects == null)
                m_Objects = new List<ScriptableObject>();
            m_Objects.Add(item);
            m_CacheDirty = true;
        }

        public bool Remove(ScriptableObject item)
        {
            if (item == null || m_Objects == null)
                return false;
            bool removed = m_Objects.Remove(item);
            if (removed)
                m_CacheDirty = true;
            return removed;
        }

        public IEnumerable<IMarker> GetMarkers()
        {
            BuildCache();
            return m_Cache;
        }

        public void Clear()
        {
            if (m_Objects != null)
                m_Objects.Clear();
            if (m_Cache != null)
                m_Cache.Clear();
            m_CacheDirty = false;
        }

        private void BuildCache()
        {
            if (m_Objects == null)
                m_Objects = new List<ScriptableObject>();
            if (m_Cache == null)
            {
                m_Cache = new List<IMarker>(m_Objects.Count);
                m_CacheDirty = true;
            }
            if (!m_CacheDirty)
                return;

            m_Cache.Clear();
            for (int i = 0; i < m_Objects.Count; i++)
            {
                if (m_Objects[i] is IMarker marker && m_Objects[i] != null)
                    m_Cache.Add(marker);
            }
            m_CacheDirty = false;
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            m_CacheDirty = true;
        }
    }
}
