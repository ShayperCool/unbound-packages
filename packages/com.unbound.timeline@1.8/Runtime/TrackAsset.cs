// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Playables;
using UnityEngine.Serialization;

namespace UnityEngine.Timeline
{
    [Serializable]
    [IgnoreOnPlayableTrack]
    public abstract class TrackAsset : PlayableAsset, ISerializationCallbackReceiver, IPropertyPreview, ICurvesOwner
    {
        [SerializeField, HideInInspector]
        private int m_Version = 3;

        [SerializeField, HideInInspector, FormerlySerializedAs("m_animClip")]
        internal AnimationClip m_AnimClip;

        [SerializeField, HideInInspector]
        private bool m_Locked;

        [SerializeField, HideInInspector]
        private bool m_Muted;

        [SerializeField, HideInInspector]
        private string m_CustomPlayableFullTypename = string.Empty;

        [SerializeField, HideInInspector]
        private AnimationClip m_Curves;

        [SerializeField, HideInInspector]
        private PlayableAsset m_Parent;

        [SerializeField, HideInInspector]
        private List<ScriptableObject> m_Children = new List<ScriptableObject>();

        [SerializeField, HideInInspector]
        protected internal List<TimelineClip> m_Clips = new List<TimelineClip>();

        [SerializeField, HideInInspector]
        private MarkerList m_Markers = new MarkerList(0);

        [NonSerialized]
        private List<TrackAsset> m_ChildTrackCache;

        [NonSerialized]
        private TimelineAsset m_TimelineAssetCache;

        [NonSerialized]
        private bool m_CacheDirty = true;

        [NonSerialized]
        private bool m_ClipsDirty = true;

        public double start
        {
            get
            {
                ComputeTimeSpan(out double s, out _);
                return s;
            }
        }

        public double end
        {
            get
            {
                ComputeTimeSpan(out _, out double e);
                return e;
            }
        }

        public sealed override double duration
        {
            get
            {
                ComputeTimeSpan(out double s, out double e);
                return e > s ? e - s : 0.0;
            }
        }

        public bool muted
        {
            get => m_Muted;
            set => m_Muted = value;
        }

        public bool mutedInHierarchy
        {
            get
            {
                if (m_Muted)
                    return true;
                if (m_Parent is TrackAsset parentTrack)
                    return parentTrack.mutedInHierarchy;
                return false;
            }
        }

        public TimelineAsset timelineAsset
        {
            get
            {
                if (m_TimelineAssetCache != null)
                    return m_TimelineAssetCache;

                PlayableAsset current = m_Parent;
                int guard = 0;
                while (current != null && guard++ < 128)
                {
                    if (current is TimelineAsset ta)
                    {
                        m_TimelineAssetCache = ta;
                        return ta;
                    }
                    if (current is TrackAsset tr)
                        current = tr.m_Parent;
                    else
                        break;
                }
                return null;
            }
        }

        public PlayableAsset parent
        {
            get => m_Parent;
            internal set
            {
                m_Parent = value;
                InvalidateTimelineCache();
            }
        }

        public virtual bool isEmpty => !hasClips && !hasCurves && GetMarkerCount() == 0;

        public bool hasClips => m_Clips != null && m_Clips.Count > 0;

        public bool hasCurves => m_Curves != null && !m_Curves.empty;

        public bool isSubTrack => m_Parent is TrackAsset parentTrack && !(parentTrack is GroupTrack);

        public override IEnumerable<PlayableBinding> outputs
        {
            get
            {
                var bindingAttr = (TrackBindingTypeAttribute)Attribute.GetCustomAttribute(GetType(), typeof(TrackBindingTypeAttribute));
                Type bindingType = bindingAttr != null ? bindingAttr.type : null;
                yield return ScriptPlayableBinding.Create(name, this, bindingType);
            }
        }

        public AnimationClip curves => m_Curves;

        string ICurvesOwner.defaultCurvesName => "Track Parameters";
        Object ICurvesOwner.asset => this;
        Object ICurvesOwner.assetOwner => timelineAsset;
        TrackAsset ICurvesOwner.targetTrack => this;

        public bool locked
        {
            get => m_Locked;
            set => m_Locked = value;
        }

        public bool lockedInHierarchy
        {
            get
            {
                if (m_Locked)
                    return true;
                if (m_Parent is TrackAsset parentTrack)
                    return parentTrack.lockedInHierarchy;
                return false;
            }
        }

        public bool supportsNotifications => !(this is GroupTrack);

        public IEnumerable<TimelineClip> GetClips()
        {
            EnsureLists();
            return m_Clips;
        }

        public IEnumerable<TrackAsset> GetChildTracks()
        {
            EnsureChildTrackCache();
            return m_ChildTrackCache;
        }

        internal List<TimelineClip> GetClipsListInternal()
        {
            EnsureLists();
            return m_Clips;
        }

        internal List<TrackAsset> GetChildTracksListInternal()
        {
            EnsureChildTrackCache();
            return m_ChildTrackCache;
        }

        internal List<ScriptableObject> RawChildren => m_Children ?? (m_Children = new List<ScriptableObject>());

        internal void AddChildInternal(TrackAsset child)
        {
            EnsureLists();
            if (child == null)
                return;
            if (!m_Children.Contains(child))
                m_Children.Add(child);
            child.parent = this;
            InvalidateChildCache();
        }

        internal bool RemoveChildInternal(TrackAsset child)
        {
            EnsureLists();
            if (child == null)
                return false;
            bool removed = m_Children.Remove(child);
            if (removed)
                InvalidateChildCache();
            return removed;
        }

        internal void AddClipInternal(TimelineClip clip)
        {
            EnsureLists();
            if (clip != null && !m_Clips.Contains(clip))
            {
                m_Clips.Add(clip);
                m_ClipsDirty = true;
            }
        }

        internal bool RemoveClipInternal(TimelineClip clip)
        {
            EnsureLists();
            if (clip == null)
                return false;
            bool removed = m_Clips.Remove(clip);
            if (removed)
                m_ClipsDirty = true;
            return removed;
        }

        internal void OnClipModified()
        {
            m_ClipsDirty = true;
        }

        internal void InvalidateChildCache()
        {
            m_CacheDirty = true;
            m_ChildTrackCache = null;
        }

        internal void InvalidateTimelineCache()
        {
            m_TimelineAssetCache = null;
            if (m_Children != null)
            {
                for (int i = 0; i < m_Children.Count; i++)
                {
                    if (m_Children[i] is TrackAsset child)
                        child.InvalidateTimelineCache();
                }
            }
        }

        public TimelineClip CreateDefaultClip()
        {
            object[] attrs = GetType().GetCustomAttributes(typeof(TrackClipTypeAttribute), true);
            Type chosen = null;
            for (int i = 0; i < attrs.Length; i++)
            {
                var attr = (TrackClipTypeAttribute)attrs[i];
                if (attr.inspectedType != null &&
                    !attr.inspectedType.IsAbstract &&
                    typeof(ScriptableObject).IsAssignableFrom(attr.inspectedType) &&
                    typeof(IPlayableAsset).IsAssignableFrom(attr.inspectedType))
                {
                    if (attr.allowAutoCreate)
                    {
                        chosen = attr.inspectedType;
                        break;
                    }
                    if (chosen == null)
                        chosen = attr.inspectedType;
                }
            }

            if (chosen == null)
                throw new InvalidOperationException($"Cannot create a default clip for track type {GetType().Name}.");

            return CreateClipOfTypeInternal(chosen);
        }

        public TimelineClip CreateClip<T>() where T : ScriptableObject, IPlayableAsset
        {
            return CreateClipOfTypeInternal(typeof(T));
        }

        internal TimelineClip CreateClipOfTypeInternal(Type assetType)
        {
            if (assetType == null)
                throw new ArgumentNullException(nameof(assetType));
            if (!typeof(ScriptableObject).IsAssignableFrom(assetType) || !typeof(IPlayableAsset).IsAssignableFrom(assetType))
                throw new InvalidOperationException($"Type {assetType.Name} must be a ScriptableObject implementing IPlayableAsset.");
            if (!CanAcceptClipType(assetType))
                throw new InvalidOperationException($"Track type '{GetType().Name}' does not support clips of type '{assetType.Name}'.");

            EnsureLists();
            var playableObj = ScriptableObject.CreateInstance(assetType);
            playableObj.name = assetType.Name;
            var clip = CreateClipFromAsset(playableObj);
            return clip;
        }

        internal TimelineClip CreateClipFromAsset(Object playableAssetObj)
        {
            EnsureLists();
            var clip = new TimelineClip(this);
            clip.asset = playableAssetObj;
            clip.displayName = playableAssetObj != null ? playableAssetObj.name : "Clip";

            double assetDur = TimelineClip.kDefaultClipDurationInSeconds;
            if (playableAssetObj is IPlayableAsset pa)
            {
                double d = pa.duration;
                if (!double.IsNaN(d) && !double.IsInfinity(d) && d > 0.0 && d < TimelineClip.kMaxTimeValue)
                    assetDur = d;
            }
            clip.duration = assetDur;

            m_Clips.Add(clip);
            m_ClipsDirty = true;
            OnCreateClip(clip);
            return clip;
        }

        public bool DeleteClip(TimelineClip clip)
        {
            if (clip == null)
                return false;
            EnsureLists();
            if (!m_Clips.Remove(clip))
                return false;
            clip.SetParentTrackDirect(null);
            m_ClipsDirty = true;
            return true;
        }

        public IMarker CreateMarker(Type type, double time)
        {
            if (type == null)
                throw new ArgumentNullException(nameof(type));
            if (!typeof(ScriptableObject).IsAssignableFrom(type) || !typeof(IMarker).IsAssignableFrom(type))
                throw new InvalidOperationException($"Type {type.Name} must be a ScriptableObject implementing IMarker.");

            EnsureLists();
            var obj = ScriptableObject.CreateInstance(type);
            var marker = (IMarker)obj;
            marker.time = Math.Max(0.0, time);
            marker.Initialize(this);
            m_Markers.Add(obj);
            return marker;
        }

        public T CreateMarker<T>(double time) where T : ScriptableObject, IMarker
        {
            return (T)CreateMarker(typeof(T), time);
        }

        public bool DeleteMarker(IMarker marker)
        {
            if (!(marker is ScriptableObject so))
                throw new InvalidOperationException("Supplied type must be a ScriptableObject");
            EnsureLists();
            return m_Markers.Remove(so);
        }

        public IEnumerable<IMarker> GetMarkers()
        {
            EnsureLists();
            return m_Markers.GetMarkers();
        }

        public int GetMarkerCount()
        {
            EnsureLists();
            return m_Markers.Count;
        }

        public IMarker GetMarker(int idx)
        {
            EnsureLists();
            return m_Markers[idx];
        }

        internal MarkerList GetMarkerListInternal()
        {
            EnsureLists();
            return m_Markers;
        }

        public virtual Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            return Playable.Create(graph, inputCount);
        }

        public sealed override Playable CreatePlayable(PlayableGraph graph, GameObject go)
        {
            EnsureLists();
            int count = m_Clips.Count;
            var mixer = CreateTrackMixer(graph, go, count);
            for (int i = 0; i < count; i++)
            {
                var clip = m_Clips[i];
                if (clip == null)
                    continue;
                var p = CreatePlayable(graph, go, clip);
                if (p.IsValid())
                    graph.Connect(p, 0, mixer, i);
            }
            return mixer;
        }

        protected virtual Playable CreatePlayable(PlayableGraph graph, GameObject gameObject, TimelineClip clip)
        {
            if (clip != null && clip.asset is IPlayableAsset playableAsset)
            {
                var p = playableAsset.CreatePlayable(graph, gameObject);
                if (p.IsValid())
                    return p;
            }
            return Playable.Create(graph);
        }

        internal Playable CreateClipPlayableInternal(PlayableGraph graph, GameObject gameObject, TimelineClip clip)
        {
            return CreatePlayable(graph, gameObject, clip);
        }

        public virtual bool CanCreateTrackMixer() => true;

        public void CreateCurves(string curvesClipName)
        {
            if (m_Curves != null)
                return;
            m_Curves = new AnimationClip
            {
                name = string.IsNullOrEmpty(curvesClipName) ? "Track Parameters" : curvesClipName
            };
        }

        public virtual void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            if (driver == null || director == null)
                return;
            EnsureLists();
            for (int i = 0; i < m_Clips.Count; i++)
            {
                var clip = m_Clips[i];
                if (clip != null && clip.asset is IPropertyPreview preview)
                    preview.GatherProperties(director, driver);
            }
        }

        protected virtual void OnCreateClip(TimelineClip clip)
        {
        }

        protected virtual void OnBeforeTrackSerialize()
        {
        }

        protected virtual void OnAfterTrackDeserialize()
        {
        }

        protected internal virtual int CalculateItemsHash()
        {
            EnsureLists();
            int hash = m_Clips.Count;
            for (int i = 0; i < m_Clips.Count; i++)
            {
                var c = m_Clips[i];
                if (c != null)
                    hash = HashCode.Combine(hash, c.start, c.duration, c.timeScale);
            }
            hash = HashCode.Combine(hash, GetAnimationClipHash(m_Curves), m_Markers.Count);
            return hash;
        }

        protected static int GetAnimationClipHash(AnimationClip clip)
        {
            if (clip == null)
                return 0;
            return HashCode.Combine(clip.GetInstanceID(), clip.length, clip.frameRate);
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            m_Version = 3;
            OnBeforeTrackSerialize();
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            EnsureLists();
            InvalidateChildCache();
            InvalidateTimelineCache();
            for (int i = 0; i < m_Clips.Count; i++)
            {
                if (m_Clips[i] != null)
                    m_Clips[i].SetParentTrackDirect(this);
            }
            int mc = m_Markers.Count;
            for (int i = 0; i < mc; i++)
            {
                var m = m_Markers[i];
                if (m != null)
                    m.Initialize(this);
            }
            m_ClipsDirty = true;
            OnAfterTrackDeserialize();
        }

        internal bool CanAcceptClipType(Type clipAssetType)
        {
            if (clipAssetType == null)
                return false;
            if (this is GroupTrack)
                return false;
            if (this is PlayableTrack)
            {
                return typeof(IPlayableAsset).IsAssignableFrom(clipAssetType) &&
                       Attribute.GetCustomAttribute(clipAssetType, typeof(IgnoreOnPlayableTrackAttribute)) == null;
            }
            object[] attrs = GetType().GetCustomAttributes(typeof(TrackClipTypeAttribute), true);
            for (int i = 0; i < attrs.Length; i++)
            {
                var attr = (TrackClipTypeAttribute)attrs[i];
                if (attr.inspectedType != null && attr.inspectedType.IsAssignableFrom(clipAssetType))
                    return true;
            }
            return false;
        }

        internal virtual void ComputeTimeSpan(out double minStart, out double maxEnd)
        {
            EnsureLists();
            bool hasAny = false;
            minStart = double.MaxValue;
            maxEnd = 0.0;

            for (int i = 0; i < m_Clips.Count; i++)
            {
                var c = m_Clips[i];
                if (c == null) continue;
                if (c.start < minStart) minStart = c.start;
                if (c.end > maxEnd) maxEnd = c.end;
                hasAny = true;
            }

            if (m_Markers.Count > 0)
            {
                for (int i = 0; i < m_Markers.Count; i++)
                {
                    var m = m_Markers[i];
                    if (m == null) continue;
                    if (m.time < minStart) minStart = m.time;
                    if (m.time > maxEnd) maxEnd = m.time;
                    hasAny = true;
                }
            }

            if (!hasAny)
            {
                minStart = 0.0;
                maxEnd = 0.0;
            }
        }

        internal void EnsureLists()
        {
            if (m_Children == null)
                m_Children = new List<ScriptableObject>();
            if (m_Clips == null)
                m_Clips = new List<TimelineClip>();
            if (m_Markers.IsNullInternal)
                m_Markers = new MarkerList(0);
        }

        private void EnsureChildTrackCache()
        {
            EnsureLists();
            if (!m_CacheDirty && m_ChildTrackCache != null)
                return;

            m_ChildTrackCache = new List<TrackAsset>(m_Children.Count);
            for (int i = 0; i < m_Children.Count; i++)
            {
                if (m_Children[i] is TrackAsset tr && tr != null)
                {
                    if (tr.m_Parent != this)
                        tr.m_Parent = this;
                    m_ChildTrackCache.Add(tr);
                }
            }
            m_CacheDirty = false;
        }
    }
}
