// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine.Audio;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    [Serializable]
    internal class AudioClipProperties : PlayableBehaviour
    {
        [Range(0f, 1f)]
        public float volume = 1f;
    }

    [Serializable]
    internal class AudioMixerProperties : PlayableBehaviour
    {
        [Range(0f, 1f)]
        public float volume = 1f;

        [Range(-1f, 1f)]
        public float stereoPan = 0f;

        [Range(0f, 1f)]
        public float spatialBlend = 0f;
    }

    [Serializable]
    [DisplayName("Audio Clip")]
    public class AudioPlayableAsset : PlayableAsset, ITimelineClipAsset
    {
        [SerializeField]
        private AudioClip m_Clip;

        [SerializeField]
        private bool m_Loop;

        [SerializeField, HideInInspector]
        private float m_bufferingTime = 0.1f;

        [SerializeField]
        private AudioClipProperties m_ClipProperties = new AudioClipProperties();

        internal float bufferingTime
        {
            get => m_bufferingTime;
            set => m_bufferingTime = value;
        }

        internal float clipVolume => m_ClipProperties != null ? m_ClipProperties.volume : 1f;

        public AudioClip clip
        {
            get => m_Clip;
            set => m_Clip = value;
        }

        public bool loop
        {
            get => m_Loop;
            set => m_Loop = value;
        }

        public override double duration
        {
            get
            {
                if (m_Clip == null)
                    return PlayableBinding.DefaultDuration;
                if (m_Clip.frequency > 0 && m_Clip.samples > 0)
                    return (double)m_Clip.samples / m_Clip.frequency;
                return m_Clip.length > 0f ? m_Clip.length : PlayableBinding.DefaultDuration;
            }
        }

        public override IEnumerable<PlayableBinding> outputs
        {
            get { yield return AudioPlayableBinding.Create(name, this); }
        }

        public ClipCaps clipCaps
        {
            get
            {
                ClipCaps caps = ClipCaps.ClipIn | ClipCaps.SpeedMultiplier | ClipCaps.Blending;
                if (m_Loop)
                    caps |= ClipCaps.Looping;
                return caps;
            }
        }

        public override Playable CreatePlayable(PlayableGraph graph, GameObject go)
        {
            if (m_Clip == null)
                return Playable.Null;

            var playable = AudioClipPlayable.Create(graph, m_Clip, m_Loop);
            if (m_Loop)
                playable.SetDuration(double.MaxValue);
            if (m_ClipProperties != null)
                playable.SetVolume(Mathf.Clamp01(m_ClipProperties.volume));
            return playable;
        }
    }
}
