// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEditor.ProjectWindowCallback;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace UnityEditor.Timeline
{
    internal static class EditMode
    {
        internal enum EditType
        {
            None = 0,
            Mix = 1,
            Ripple = 2,
            Replace = 3
        }
    }

    internal enum TimeReferenceMode
    {
        Local = 0,
        Global = 1
    }

    internal class TimelineWindow : TimelineEditorWindow
    {
        [Serializable]
        internal class TimelineWindowPreferences
        {
            public EditMode.EditType editType = EditMode.EditType.Mix;
            public TimeReferenceMode timeReferenceMode = TimeReferenceMode.Local;
        }

        internal class DoCreateTimeline : EndNameEditAction
        {
            public override void Action(int instanceId, string pathName, string resourceFile)
            {
            }
        }

        [SerializeField]
        private TimelineWindowPreferences m_Preferences = new TimelineWindowPreferences();

        [SerializeField]
        private SequenceHierarchy m_SequenceHierarchy = new SequenceHierarchy();

        [SerializeField]
        private SequencePath m_SequencePath = new SequencePath();

        [NonSerialized]
        private bool m_Locked;

        [NonSerialized]
        private TimelineAsset m_InspectedAsset;

        [NonSerialized]
        private PlayableDirector m_InspectedDirector;

        [NonSerialized]
        private TimelineNavigator m_Navigator;

        [NonSerialized]
        private TimelinePlaybackControls m_PlaybackControls;

        internal static TimelineWindow instance { get; private set; }

        internal TimelineAsset inspectedAssetInternal => m_InspectedAsset;
        internal PlayableDirector inspectedDirectorInternal => m_InspectedDirector;
        internal TimelineAsset masterAssetInternal => m_InspectedAsset;
        internal PlayableDirector masterDirectorInternal => m_InspectedDirector;

        public override bool locked
        {
            get => m_Locked;
            set => m_Locked = value;
        }

        public override TimelineNavigator navigator => m_Navigator ?? (m_Navigator = new TimelineNavigator(this));

        public override TimelinePlaybackControls playbackControls => m_PlaybackControls ?? (m_PlaybackControls = new TimelinePlaybackControls(this));

        private void OnEnable()
        {
            instance = this;
        }

        private void OnDisable()
        {
            if (instance == this)
                instance = null;
        }

        public override void SetTimeline(TimelineAsset sequence)
        {
            m_InspectedAsset = sequence;
            m_InspectedDirector = null;
        }

        public override void SetTimeline(PlayableDirector director)
        {
            m_InspectedDirector = director;
            m_InspectedAsset = director != null ? director.playableAsset as TimelineAsset : null;
        }

        public override void ClearTimeline()
        {
            m_InspectedAsset = null;
            m_InspectedDirector = null;
            m_Navigator?.ClearInternal();
        }
    }
}
