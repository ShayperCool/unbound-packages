// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Audio;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    [Serializable]
    [ExcludeFromPreset]
    [TimelineHelpURL(typeof(AudioTrack))]
    [TrackBindingType(typeof(AudioSource))]
    [TrackClipType(typeof(AudioPlayableAsset), false)]
    public class AudioTrack : TrackAsset
    {
        [SerializeField]
        private AudioMixerProperties m_TrackProperties = new AudioMixerProperties();

        public override IEnumerable<PlayableBinding> outputs
        {
            get { yield return AudioPlayableBinding.Create(name, this); }
        }

        public TimelineClip CreateClip(AudioClip clip)
        {
            if (clip == null)
                return null;

            var asset = ScriptableObject.CreateInstance<AudioPlayableAsset>();
            asset.clip = clip;
            asset.name = clip.name;

            var tlClip = CreateClipFromAsset(asset);
            tlClip.displayName = string.IsNullOrEmpty(clip.name) ? "AudioClip" : clip.name;
            double d = asset.duration;
            if (d > 0.0)
                tlClip.duration = d;
            return tlClip;
        }

        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            return AudioMixerPlayable.Create(graph, inputCount);
        }

        protected override Playable CreatePlayable(PlayableGraph graph, GameObject gameObject, TimelineClip clip)
        {
            if (clip != null && clip.asset is AudioPlayableAsset audioAsset)
            {
                var p = audioAsset.CreatePlayable(graph, gameObject);
                if (p.IsValid() && p.IsPlayableOfType<AudioClipPlayable>())
                {
                    var acp = (AudioClipPlayable)p;
                    if (m_TrackProperties == null)
                        m_TrackProperties = new AudioMixerProperties();
                    float vol = Mathf.Clamp01(m_TrackProperties.volume * audioAsset.clipVolume);
                    acp.SetVolume(vol);
                    acp.SetStereoPan(Mathf.Clamp(m_TrackProperties.stereoPan, -1f, 1f));
                    acp.SetSpatialBlend(Mathf.Clamp01(m_TrackProperties.spatialBlend));
                }
                return p;
            }
            return base.CreatePlayable(graph, gameObject, clip);
        }
    }
}
