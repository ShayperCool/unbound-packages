#if VFX_HAS_TIMELINE
using System;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace UnityEngine.VFX
{
    [TrackColor(0.25f, 0.7f, 0.9f)]
    [TrackBindingType(typeof(VisualEffect))]
    [TrackClipType(typeof(VisualEffectControlClip))]
    internal class VisualEffectControlTrack : TrackAsset, ISerializationCallbackReceiver
    {
        public enum ReinitMode
        {
            None = 0,
            OnEnable = 1,
            OnDisable = 2,
            OnEnableOrDisable = 3
        }

        [SerializeField, HideInInspector]
        private int m_VFXVersion = 1;

        [SerializeField]
        public ReinitMode reinit = ReinitMode.OnEnableOrDisable;

        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            var playable = ScriptPlayable<VisualEffectControlTrackMixerBehaviour>.Create(graph, inputCount);
            playable.GetBehaviour().reinit = reinit;
            return playable;
        }

        public void OnBeforeSerialize()
        {
        }

        public void OnAfterDeserialize()
        {
        }
    }
}
#endif
