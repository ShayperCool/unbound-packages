using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [ExecuteAlways]
    public partial class CinemachineImpulseListener : CinemachineExtension
    {
        [FormerlySerializedAs("m_ApplyAfter")]
        public CinemachineCore.Stage ApplyAfter = CinemachineCore.Stage.Aim;

        [FormerlySerializedAs("m_ChannelMask")]
        public int ChannelMask = 1;

        [FormerlySerializedAs("m_Gain")]
        public float Gain = 1f;

        [FormerlySerializedAs("m_Use2DDistance")]
        public bool Use2DDistance = false;

        [FormerlySerializedAs("m_UseCameraSpace")]
        public bool UseCameraSpace = true;

        public SignalCombinationModes SignalCombinationMode = SignalCombinationModes.Additive;

        [FormerlySerializedAs("m_ReactionSettings")]
        public ImpulseReaction ReactionSettings = new ImpulseReaction
        {
            AmplitudeGain = 1f,
            FrequencyGain = 1f,
            Duration = 1f,
        };

        public enum SignalCombinationModes
        {
            Additive = 0,
            UseLargest = 1,
        }

        [Serializable]
        public partial struct ImpulseReaction
        {
            public NoiseSettings m_SecondaryNoise;

            [FormerlySerializedAs("m_AmplitudeGain")]
            public float AmplitudeGain;

            [FormerlySerializedAs("m_FrequencyGain")]
            public float FrequencyGain;

            [FormerlySerializedAs("m_Duration")]
            public float Duration;

            [SerializeField]
            [HideInInspector]
            private Vector3 m_NoiseOffsets;

            private float m_CurrentAmount;
            private float m_CurrentTime;
            private float m_CurrentDamping;
            private bool m_Initialized;

            public void ReSeed()
            {
                m_NoiseOffsets = new Vector3(
                    UnityEngine.Random.Range(-1000f, 1000f),
                    UnityEngine.Random.Range(-1000f, 1000f),
                    UnityEngine.Random.Range(-1000f, 1000f));
            }

            public bool GetReaction(float deltaTime, Vector3 impulsePos, out Vector3 pos, out Quaternion rot)
            {
                if (!m_Initialized)
                {
                    m_Initialized = true;
                    m_CurrentAmount = 0f;
                    m_CurrentDamping = 0f;
                    m_CurrentTime = 0f;
                }

                pos = Vector3.zero;
                rot = Quaternion.identity;
                float sqrMag = impulsePos.sqrMagnitude;
                if (m_SecondaryNoise == null || (sqrMag < 0.001f && m_CurrentAmount < 0.0001f))
                    return false;

                if (sqrMag > m_CurrentAmount * m_CurrentAmount)
                {
                    m_CurrentAmount = Mathf.Sqrt(sqrMag);
                    m_CurrentDamping = Mathf.Max(0.01f, Duration);
                }

                if (deltaTime >= 0f)
                {
                    m_CurrentTime += deltaTime * FrequencyGain;
                    m_CurrentAmount -= Damper.Damp(m_CurrentAmount, m_CurrentDamping, deltaTime);
                }

                if (m_CurrentAmount < 0.0001f)
                    return false;

                float gain = m_CurrentAmount * AmplitudeGain;
                pos = NoiseSettings.GetCombinedFilterResults(m_SecondaryNoise.PositionNoise, m_CurrentTime, m_NoiseOffsets) * gain;
                Vector3 euler = NoiseSettings.GetCombinedFilterResults(m_SecondaryNoise.OrientationNoise, m_CurrentTime, m_NoiseOffsets) * gain;
                rot = Quaternion.Euler(euler);
                return true;
            }
        }

        public CinemachineImpulseListener() { }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != ApplyAfter)
                return;

            Vector3 pos = state.GetFinalPosition();
            Vector3 impulsePos;
            Quaternion impulseRot;
            bool haveImpulse = SignalCombinationMode == SignalCombinationModes.UseLargest
                ? CinemachineImpulseManager.Instance.GetStrongestImpulseAt(pos, Use2DDistance, ChannelMask, out impulsePos, out impulseRot)
                : CinemachineImpulseManager.Instance.GetImpulseAt(pos, Use2DDistance, ChannelMask, out impulsePos, out impulseRot);

            bool haveReaction = ReactionSettings.GetReaction(deltaTime, impulsePos, out Vector3 reactionPos, out Quaternion reactionRot);

            if (haveImpulse)
            {
                impulseRot = Quaternion.SlerpUnclamped(Quaternion.identity, impulseRot, Gain);
                impulsePos *= Gain;
            }
            if (haveReaction)
            {
                impulsePos += reactionPos;
                impulseRot *= reactionRot;
            }

            if (haveImpulse || haveReaction)
            {
                if (UseCameraSpace)
                    impulsePos = state.RawOrientation * impulsePos;
                state.PositionCorrection += impulsePos;
                state.OrientationCorrection = state.OrientationCorrection * impulseRot;
            }
        }
    }
}
