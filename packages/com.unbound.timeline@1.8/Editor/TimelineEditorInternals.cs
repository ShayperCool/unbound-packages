// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEditor.ProjectWindowCallback;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.Timeline;

namespace UnityEngine.Timeline
{
    [UnityEditor.CustomEditor(typeof(AudioPlayableAsset))]
    internal class AudioPlayableAssetInspector : UnityEditor.Editor
    {
    }

    [UnityEditor.CustomEditor(typeof(AudioTrack))]
    internal class AudioTrackInspector : UnityEditor.Editor
    {
    }
}

namespace UnityEditor.Timeline
{
    [CustomEditor(typeof(ActivationPlayableAsset))]
    internal class ActivationPlayableAssetInspector : Editor { }

    [CustomEditor(typeof(ActivationTrack))]
    internal class ActivationTrackInspector : TrackAssetInspector { }

    [CustomEditor(typeof(AnimationPlayableAsset))]
    internal class AnimationPlayableAssetInspector : Editor { }

    [CustomEditor(typeof(AnimationTrack))]
    internal class AnimationTrackInspector : TrackAssetInspector { }

    internal class BasicAssetInspector : Editor { }

    [CustomEditor(typeof(EditorClip))]
    internal class ClipInspector : Editor { }

    [CustomEditor(typeof(ControlPlayableAsset))]
    internal class ControlPlayableInspector : Editor { }

    [CustomEditor(typeof(DirectorNamedColor))]
    internal class DirectorNamedColorInspector : Editor { }

    [CustomEditor(typeof(GroupTrack))]
    internal class GroupTrackInspector : TrackAssetInspector { }

    [CustomEditor(typeof(Marker), true)]
    internal class MarkerInspector : Editor { }

    [CustomEditor(typeof(TimelineAsset))]
    internal class TimelineAssetInspector : Editor { }

    [CustomEditor(typeof(TrackAsset), true)]
    internal class TrackAssetInspector : Editor { }

    internal class EditorClip : ScriptableObject
    {
        [SerializeField]
        private TimelineClip m_Clip;

        public TimelineClip clip
        {
            get => m_Clip;
            set => m_Clip = value;
        }
    }

    [Serializable]
    internal struct PlayRange
    {
        public double start;
        public double end;

        public PlayRange(double a, double b)
        {
            start = a;
            end = b;
        }
    }

    internal class PostNameEditAction : EndNameEditAction
    {
        public override void Action(int instanceId, string pathName, string resourceFile) { }
    }

    internal static class SampleDependencyImporter
    {
        [Serializable]
        internal class SampleConfiguration
        {
            [Serializable]
            internal class SampleEntry
            {
                public string Path;
                public string[] AssetDependencies;
                public string[] PackageDependencies;
            }

            public string[] SharedAssetDependencies;
            public string[] SharedPackageDependencies;
            public SampleEntry[] SampleEntries;
        }
    }

    [Serializable]
    internal class SequenceHierarchy
    {
        [SerializeField]
        private SequencePath m_SerializedPath = new SequencePath();
    }

    [Serializable]
    internal class SequencePath
    {
        [SerializeField]
        private ObjectId m_SelectionRoot;

        [SerializeField]
        private List<SequencePathSubElement> m_SubElements = new List<SequencePathSubElement>();
    }

    [Serializable]
    internal class SequencePathSubElement
    {
        public ObjectId trackInstanceID;
        public int trackHash;
        public int clipIndex;
        public int clipHash;
        public int subDirectorIndex;
    }

    [Serializable]
    internal class TrackViewModelData : ISerializationCallbackReceiver
    {
        public bool collapsed;
        public bool showMarkers = true;
        public bool showInlineCurves;
        public float inlineAnimationCurveHeight = 100f;
        public int lastInlineCurveDataID = -1;
        public Rect inlineCurvesShownAreaInsideMargins;
        public int trackHeightExtension;

        [SerializeField]
        private List<int> m_MarkerTimeStampsKeys = new List<int>();

        [SerializeField]
        private List<long> m_MarkerTimeStampsValues = new List<long>();

        [NonSerialized]
        public object inlineCurvesState;

        [NonSerialized]
        public Dictionary<int, long> markerTimeStamps = new Dictionary<int, long>();

        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize()
        {
            if (markerTimeStamps == null)
                markerTimeStamps = new Dictionary<int, long>();
        }
    }

    [Serializable]
    internal class TimelineAssetViewModel : ScriptableObject, ISerializationCallbackReceiver
    {
        public Vector2 timeAreaShownRange = new Vector2(-0.5f, 10f);
        public float trackScale = 1f;
        public bool playRangeEnabled;
        public double windowTime;
        public float verticalScroll;
        public float sequencerHeaderWidth = 315f;

        [SerializeField]
        private PlayRange m_TimeAreaPlayRange;

        [SerializeField]
        private List<TrackAsset> m_Keys = new List<TrackAsset>();

        [SerializeField]
        private List<TrackViewModelData> m_Vals = new List<TrackViewModelData>();

        [SerializeField]
        private int m_Version;

        [SerializeField, FormerlySerializedAs("timeAreaPlayRange")]
        private Vector2 deprecated_timeAreaPlayRange;

        [NonSerialized]
        public Dictionary<TrackAsset, TrackViewModelData> tracksViewModelData = new Dictionary<TrackAsset, TrackViewModelData>();

        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize()
        {
            if (tracksViewModelData == null)
                tracksViewModelData = new Dictionary<TrackAsset, TrackViewModelData>();
        }
    }

    internal static class TimelineWindowAnalytics
    {
        [Serializable]
        internal class track_asset_stats
        {
            public string track_type;
            public int clip_count;
            public int marker_count;
        }

        [Serializable]
        internal class timeline_asset_stats
        {
            public string asset_guid;
            public double duration;
            public double frame_rate;
            public List<track_asset_stats> track_stats = new List<track_asset_stats>();
            public double mix_samples_count;
            public double ripple_samples_count;
            public double replace_samples_count;
            public string display_format;
        }
    }

    [Serializable]
    internal class TimelineWindowTimeControl : ScriptableObject
    {
        [Serializable]
        internal struct ClipData
        {
            public double start;
            public double duration;
            public TrackAsset track;
        }

        [SerializeField]
        private ClipData m_ClipData;

        [SerializeField]
        private TimelineClip m_Clip;
    }

    namespace Analytics
    {
        [Serializable]
        internal struct TrackInfo
        {
            public string name;
            public double percent;
        }

        [Serializable]
        internal class TimelineEventInfo
        {
            public int num_timelines;
            public int min_duration;
            public int max_duration;
            public int min_num_tracks;
            public int max_num_tracks;
            public double recorded_percent;
            public List<TrackInfo> track_info = new List<TrackInfo>();
            public string most_popular_user_track;
        }
    }

    namespace Signals
    {
        [CustomEditor(typeof(SignalAsset))]
        internal class SignalAssetInspector : Editor
        {
            internal class DoCreateSignalAsset : EndNameEditAction
            {
                public override void Action(int instanceId, string pathName, string resourceFile) { }
            }
        }

        [CustomEditor(typeof(SignalEmitter))]
        internal class SignalEmitterInspector : MarkerInspector { }

        [CustomEditor(typeof(SignalReceiver))]
        internal class SignalReceiverInspector : Editor { }

        internal class SignalReceiverItem
        {
            internal class UnityEventCloner : ScriptableObject
            {
                [SerializeField]
                public UnityEvent evt = new UnityEvent();
            }
        }
    }
}
