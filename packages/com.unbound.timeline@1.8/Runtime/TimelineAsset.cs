// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    [Serializable]
    [ExcludeFromPreset]
    [TimelineHelpURL(typeof(TimelineAsset))]
    public class TimelineAsset : PlayableAsset, ISerializationCallbackReceiver, ITimelineClipAsset, IPropertyPreview
    {
        public enum DurationMode
        {
            BasedOnClips = 0,
            FixedLength = 1
        }

        [Obsolete("MediaType has been deprecated. It is no longer required, and will be removed in a future release.", false)]
        public enum MediaType
        {
            Animation = 0,
            Audio = 1,
            Texture = 2,
            Video = 2,
            Script = 3,
            Hybrid = 4,
            Group = 5
        }

        [Serializable]
        public class EditorSettings
        {
            internal const double kMinFrameRate = 1e-6;
            internal const double kMaxFrameRate = 1000.0;
            internal const double kDefaultFrameRate = 60.0;

            [SerializeField]
            private double m_Framerate = kDefaultFrameRate;

            [SerializeField]
            private bool m_ScenePreview = true;

            [Obsolete("EditorSettings.fps has been deprecated. Use editorSettings.frameRate instead.", false)]
            public float fps
            {
                get => (float)m_Framerate;
                set => frameRate = value;
            }

            public double frameRate
            {
                get => m_Framerate > 0.0 ? m_Framerate : kDefaultFrameRate;
                set
                {
                    if (double.IsNaN(value) || value < kMinFrameRate)
                        m_Framerate = kMinFrameRate;
                    else if (value > kMaxFrameRate)
                        m_Framerate = kMaxFrameRate;
                    else
                        m_Framerate = value;
                }
            }

            public bool scenePreview
            {
                get => m_ScenePreview;
                set => m_ScenePreview = value;
            }

            public void SetStandardFrameRate(StandardFrameRates enumValue)
            {
                switch (enumValue)
                {
                    case StandardFrameRates.Fps24:
                        m_Framerate = 24.0;
                        break;
                    case StandardFrameRates.Fps23_97:
                        m_Framerate = 24000.0 / 1001.0;
                        break;
                    case StandardFrameRates.Fps25:
                        m_Framerate = 25.0;
                        break;
                    case StandardFrameRates.Fps30:
                        m_Framerate = 30.0;
                        break;
                    case StandardFrameRates.Fps29_97:
                        m_Framerate = 30000.0 / 1001.0;
                        break;
                    case StandardFrameRates.Fps50:
                        m_Framerate = 50.0;
                        break;
                    case StandardFrameRates.Fps60:
                        m_Framerate = 60.0;
                        break;
                    case StandardFrameRates.Fps59_94:
                        m_Framerate = 60000.0 / 1001.0;
                        break;
                    default:
                        throw new ArgumentException($"Invalid standard frame rate: {enumValue}", nameof(enumValue));
                }
            }
        }

        [SerializeField, HideInInspector]
        private int m_Version;

        [SerializeField, HideInInspector]
        private List<ScriptableObject> m_Tracks = new List<ScriptableObject>();

        [SerializeField, HideInInspector]
        private double m_FixedDuration;

        [SerializeField, HideInInspector]
        private EditorSettings m_EditorSettings = new EditorSettings();

        [SerializeField]
        private DurationMode m_DurationMode = DurationMode.BasedOnClips;

        [SerializeField, HideInInspector]
        private MarkerTrack m_MarkerTrack;

        [NonSerialized]
        private List<TrackAsset> m_CacheRootTracks;

        [NonSerialized]
        private List<TrackAsset> m_CacheOutputTracks;

        [NonSerialized]
        private bool m_CachesDirty = true;

        public EditorSettings editorSettings
        {
            get
            {
                if (m_EditorSettings == null)
                    m_EditorSettings = new EditorSettings();
                return m_EditorSettings;
            }
        }

        public override double duration
        {
            get
            {
                if (m_DurationMode == DurationMode.FixedLength)
                    return fixedDuration;
                return CalculateDurationBasedOnClips();
            }
        }

        public double fixedDuration
        {
            get => m_FixedDuration < 0.0 ? 0.0 : m_FixedDuration;
            set
            {
                if (double.IsNaN(value) || value < 0.0)
                    m_FixedDuration = 0.0;
                else
                    m_FixedDuration = value;
            }
        }

        public DurationMode durationMode
        {
            get => m_DurationMode;
            set => m_DurationMode = value;
        }

        public override IEnumerable<PlayableBinding> outputs
        {
            get
            {
                var outTracks = GetOutputTracksListInternal();
                for (int i = 0; i < outTracks.Count; i++)
                {
                    var tr = outTracks[i];
                    if (tr == null || tr.mutedInHierarchy)
                        continue;
                    foreach (var binding in tr.outputs)
                        yield return binding;
                }
                if (m_MarkerTrack != null && !m_MarkerTrack.mutedInHierarchy)
                {
                    foreach (var binding in m_MarkerTrack.outputs)
                        yield return binding;
                }
            }
        }

        public ClipCaps clipCaps
        {
            get
            {
                ClipCaps caps = ClipCaps.All;
                var outTracks = GetOutputTracksListInternal();
                for (int i = 0; i < outTracks.Count; i++)
                {
                    var tr = outTracks[i];
                    if (tr == null || tr.mutedInHierarchy)
                        continue;
                    var clips = tr.GetClipsListInternal();
                    for (int j = 0; j < clips.Count; j++)
                    {
                        var c = clips[j];
                        if (c != null)
                            caps &= c.clipCaps;
                    }
                }
                return caps;
            }
        }

        public int outputTrackCount => GetOutputTracksListInternal().Count;

        public int rootTrackCount => GetRootTracksListInternal().Count;

        public MarkerTrack markerTrack => m_MarkerTrack;

        public TrackAsset GetRootTrack(int index)
        {
            var roots = GetRootTracksListInternal();
            return roots[index];
        }

        public IEnumerable<TrackAsset> GetRootTracks()
        {
            return GetRootTracksListInternal();
        }

        public TrackAsset GetOutputTrack(int index)
        {
            var outputsList = GetOutputTracksListInternal();
            return outputsList[index];
        }

        public IEnumerable<TrackAsset> GetOutputTracks()
        {
            return GetOutputTracksListInternal();
        }

        public override Playable CreatePlayable(PlayableGraph graph, GameObject go)
        {
            var activeTracks = new List<TrackAsset>();
            var outTracks = GetOutputTracksListInternal();
            for (int i = 0; i < outTracks.Count; i++)
            {
                var tr = outTracks[i];
                if (tr != null && !tr.mutedInHierarchy)
                    activeTracks.Add(tr);
            }
            if (m_MarkerTrack != null && !m_MarkerTrack.mutedInHierarchy)
                activeTracks.Add(m_MarkerTrack);

            return TimelinePlayable.Create(graph, activeTracks, go, false, true);
        }

        public TrackAsset CreateTrack(Type type, TrackAsset parent, string name)
        {
            if (type == null)
                throw new ArgumentNullException(nameof(type));
            if (!typeof(TrackAsset).IsAssignableFrom(type) || type.IsAbstract)
                throw new InvalidOperationException($"Type '{type.FullName}' is not a concrete TrackAsset subclass.");
            if (parent != null && parent.timelineAsset != this)
                throw new InvalidOperationException("Parent track does not belong to this TimelineAsset.");

            EnsureFields();
            var track = (TrackAsset)ScriptableObject.CreateInstance(type);
            track.name = string.IsNullOrEmpty(name) ? type.Name : name;

            if (parent != null)
            {
                parent.AddChildInternal(track);
            }
            else
            {
                m_Tracks.Add(track);
                track.parent = this;
            }

            InvalidateCaches();
            return track;
        }

        public T CreateTrack<T>(TrackAsset parent, string trackName) where T : TrackAsset, new()
        {
            return (T)CreateTrack(typeof(T), parent, trackName);
        }

        public T CreateTrack<T>(string trackName) where T : TrackAsset, new()
        {
            return (T)CreateTrack(typeof(T), null, trackName);
        }

        public T CreateTrack<T>() where T : TrackAsset, new()
        {
            return (T)CreateTrack(typeof(T), null, null);
        }

        public bool DeleteClip(TimelineClip clip)
        {
            if (clip == null)
                return false;
            var track = clip.GetParentTrack();
            if (track == null || track.timelineAsset != this)
                return false;
            return track.DeleteClip(clip);
        }

        public bool DeleteTrack(TrackAsset track)
        {
            if (track == null)
                return false;
            if (track.timelineAsset != this)
                return false;

            EnsureFields();
            bool removed = false;
            if (track == m_MarkerTrack)
            {
                m_MarkerTrack = null;
                removed = true;
            }
            else if (track.parent is TrackAsset parentTrack)
            {
                removed = parentTrack.RemoveChildInternal(track);
            }
            else
            {
                removed = m_Tracks.Remove(track);
            }

            if (removed)
            {
                var children = new List<TrackAsset>(track.GetChildTracksListInternal());
                for (int i = 0; i < children.Count; i++)
                    DeleteTrack(children[i]);

                track.parent = null;
                InvalidateCaches();
            }

            return removed;
        }

        public void CreateMarkerTrack()
        {
            if (m_MarkerTrack != null)
                return;
            m_MarkerTrack = ScriptableObject.CreateInstance<MarkerTrack>();
            m_MarkerTrack.name = "Markers";
            m_MarkerTrack.parent = this;
            InvalidateCaches();
        }

        public void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            if (director == null || driver == null)
                return;
            var outTracks = GetOutputTracksListInternal();
            for (int i = 0; i < outTracks.Count; i++)
            {
                var tr = outTracks[i];
                if (tr != null && !tr.mutedInHierarchy)
                    tr.GatherProperties(director, driver);
            }
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            m_Version = 0;
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            EnsureFields();
            InvalidateCaches();
        }

        internal void AddRootTrackInternal(TrackAsset track)
        {
            EnsureFields();
            if (track == null)
                return;
            if (!m_Tracks.Contains(track))
                m_Tracks.Add(track);
            track.parent = this;
            InvalidateCaches();
        }

        internal bool RemoveRootTrackInternal(TrackAsset track)
        {
            EnsureFields();
            if (track == null)
                return false;
            bool removed = m_Tracks.Remove(track);
            if (removed)
                InvalidateCaches();
            return removed;
        }

        internal void InvalidateCaches()
        {
            m_CachesDirty = true;
            m_CacheRootTracks = null;
            m_CacheOutputTracks = null;
        }

        private void EnsureFields()
        {
            if (m_Tracks == null)
                m_Tracks = new List<ScriptableObject>();
            if (m_EditorSettings == null)
                m_EditorSettings = new EditorSettings();
        }

        private List<TrackAsset> GetRootTracksListInternal()
        {
            RebuildCachesIfNeeded();
            return m_CacheRootTracks;
        }

        private List<TrackAsset> GetOutputTracksListInternal()
        {
            RebuildCachesIfNeeded();
            return m_CacheOutputTracks;
        }

        private void RebuildCachesIfNeeded()
        {
            EnsureFields();
            if (!m_CachesDirty && m_CacheRootTracks != null && m_CacheOutputTracks != null)
                return;

            m_CacheRootTracks = new List<TrackAsset>(m_Tracks.Count + (m_MarkerTrack != null ? 1 : 0));
            m_CacheOutputTracks = new List<TrackAsset>(m_Tracks.Count);

            if (m_MarkerTrack != null)
            {
                if (m_MarkerTrack.parent != this)
                    m_MarkerTrack.parent = this;
                m_CacheRootTracks.Add(m_MarkerTrack);
            }

            for (int i = 0; i < m_Tracks.Count; i++)
            {
                if (m_Tracks[i] is TrackAsset tr && tr != null)
                {
                    if (tr.parent != this)
                        tr.parent = this;
                    m_CacheRootTracks.Add(tr);
                    CollectOutputTracksRecursive(tr, m_CacheOutputTracks);
                }
            }

            m_CachesDirty = false;
        }

        private static void CollectOutputTracksRecursive(TrackAsset track, List<TrackAsset> outputTracks)
        {
            if (track == null)
                return;

            if (track is GroupTrack)
            {
                var children = track.GetChildTracksListInternal();
                for (int i = 0; i < children.Count; i++)
                    CollectOutputTracksRecursive(children[i], outputTracks);
            }
            else
            {
                outputTracks.Add(track);
            }
        }

        private double CalculateDurationBasedOnClips()
        {
            double maxEnd = 0.0;
            var outTracks = GetOutputTracksListInternal();
            for (int i = 0; i < outTracks.Count; i++)
            {
                var tr = outTracks[i];
                if (tr == null || tr.mutedInHierarchy)
                    continue;

                double trEnd = tr.end;
                if (trEnd > maxEnd)
                    maxEnd = trEnd;

                // Include non-muted sub-tracks (e.g., AnimationTrack override layers)
                var children = tr.GetChildTracksListInternal();
                for (int c = 0; c < children.Count; c++)
                {
                    var sub = children[c];
                    if (sub != null && !sub.mutedInHierarchy)
                    {
                        double subEnd = sub.end;
                        if (subEnd > maxEnd)
                            maxEnd = subEnd;
                    }
                }
            }

            if (m_MarkerTrack != null && !m_MarkerTrack.mutedInHierarchy)
            {
                double mEnd = m_MarkerTrack.end;
                if (mEnd > maxEnd)
                    maxEnd = mEnd;
            }

            return maxEnd;
        }
    }
}
