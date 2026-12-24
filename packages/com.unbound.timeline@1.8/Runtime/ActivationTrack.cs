// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    [Serializable]
    [ExcludeFromPreset]
    [TimelineHelpURL(typeof(ActivationTrack))]
    [TrackBindingType(typeof(GameObject))]
    [TrackClipType(typeof(ActivationPlayableAsset))]
    public class ActivationTrack : TrackAsset
    {
        public enum PostPlaybackState
        {
            Active = 0,
            Inactive = 1,
            Revert = 2,
            LeaveAsIs = 3
        }

        [SerializeField]
        private PostPlaybackState m_PostPlaybackState = PostPlaybackState.LeaveAsIs;

        private ActivationMixerPlayable m_ActivationMixer;

        public PostPlaybackState postPlaybackState
        {
            get => m_PostPlaybackState;
            set
            {
                m_PostPlaybackState = value;
                UpdateTrackMode();
            }
        }

        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            var mixer = ActivationMixerPlayable.Create(graph, inputCount);
            m_ActivationMixer = mixer.GetBehaviour();
            UpdateTrackMode();
            return mixer;
        }

        internal void UpdateTrackMode()
        {
            if (m_ActivationMixer != null)
                m_ActivationMixer.postPlaybackState = m_PostPlaybackState;
        }

        public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            if (director == null || driver == null)
                return;
            var binding = director.GetGenericBinding(this) as GameObject;
            if (binding != null)
                driver.AddFromName(binding, "m_IsActive");
        }

        protected override void OnCreateClip(TimelineClip clip)
        {
            if (clip != null)
                clip.displayName = "Active";
            base.OnCreateClip(clip);
        }
    }
}
