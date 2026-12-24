#if CINEMACHINE_TIMELINE
using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Unity.Cinemachine
{
    [Serializable]
    [TrackColor(0.53f, 0.0f, 0.08f)]
    [TrackClipType(typeof(CinemachineShot))]
    [TrackBindingType(typeof(CinemachineBrain))]
    public partial class CinemachineTrack : TrackAsset, ISerializationCallbackReceiver
    {
        public int TrackPriority = 0;

        public CinemachineTrack() { }

        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            var mixer = ScriptPlayable<CinemachineMixerBehaviour>.Create(graph, inputCount);
            mixer.GetBehaviour().TrackPriority = TrackPriority;
            return mixer;
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize() { }
        void ISerializationCallbackReceiver.OnAfterDeserialize() { }
    }

    internal sealed class CinemachineMixerBehaviour : PlayableBehaviour
    {
        public int TrackPriority;
        private CinemachineBrain m_Brain;
        private int m_OverrideId = -1;

        public override void OnPlayableDestroy(Playable playable)
        {
            if (m_Brain != null && m_OverrideId >= 0)
            {
                m_Brain.ReleaseCameraOverride(m_OverrideId);
                m_OverrideId = -1;
            }
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            var brain = playerData as CinemachineBrain;
            if (m_Brain != null && m_Brain != brain && m_OverrideId >= 0)
            {
                m_Brain.ReleaseCameraOverride(m_OverrideId);
                m_OverrideId = -1;
            }
            m_Brain = brain;
            if (m_Brain == null)
                return;

            int inputCount = playable.GetInputCount();
            ICinemachineCamera camA = null;
            ICinemachineCamera camB = null;
            float weightA = 0f;
            float weightB = 0f;

            for (int i = 0; i < inputCount; i++)
            {
                float w = playable.GetInputWeight(i);
                if (w <= 0.0001f)
                    continue;
                var input = (ScriptPlayable<CinemachineShotPlayable>)playable.GetInput(i);
                var vcam = input.GetBehaviour().VirtualCamera;
                if (vcam == null)
                    continue;
                if (camB == null)
                {
                    camB = vcam;
                    weightB = w;
                }
                else
                {
                    camA = camB;
                    weightA = weightB;
                    camB = vcam;
                    weightB = w;
                }
            }

            if (camA == null && camB == null)
            {
                if (m_OverrideId >= 0)
                {
                    m_Brain.ReleaseCameraOverride(m_OverrideId);
                    m_OverrideId = -1;
                }
                return;
            }

            float total = weightA + weightB;
            float blendWeight = (camA != null && total > 0.0001f) ? (weightB / total) : 1f;
            m_OverrideId = m_Brain.SetCameraOverride(m_OverrideId, TrackPriority, camA, camB, blendWeight, info.deltaTime);
        }
    }

    internal sealed class CinemachineShotPlayable : PlayableBehaviour
    {
        public CinemachineVirtualCameraBase VirtualCamera;
    }
}
#endif
