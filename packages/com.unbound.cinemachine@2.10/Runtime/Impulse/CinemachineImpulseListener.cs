// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using UnityEngine;

namespace Cinemachine
{
    [SaveDuringPlay]
    [AddComponentMenu("")]
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [ExecuteAlways]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineImpulseListener.html")]
    public class CinemachineImpulseListener : CinemachineExtension
    {
        [Serializable]
        public struct ImpulseReaction
        {
            [Tooltip("Secondary shake that will be triggered by the primary impulse.")]
            [NoiseSettingsProperty]
            public NoiseSettings m_SecondaryNoise;

            [Tooltip("Gain to apply to the amplitudes defined in the signal source. 1 is normal. Setting this to 0 completely mutes the signal.")]
            public float m_AmplitudeGain;

            [Tooltip("Scale factor to apply to the time axis. 1 is normal. Larger magnitudes will make the signal progress more rapidly.")]
            public float m_FrequencyGain;

            [Tooltip("How long the secondary reaction lasts.")]
            public float m_Duration;

            private float m_CurrentAmount;
            private float m_CurrentTime;
            private float m_CurrentDamping;
            private bool m_Initialized;

            [SerializeField]
            [HideInInspector]
            private Vector3 m_NoiseOffsets;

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
                    m_CurrentTime = CinemachineCore.CurrentTime * m_FrequencyGain;
                    if (m_NoiseOffsets == Vector3.zero)
                        ReSeed();
                }

                pos = Vector3.zero;
                rot = Quaternion.identity;
                float sqrMag = impulsePos.sqrMagnitude;
                if (m_SecondaryNoise == null || (sqrMag < 0.001f && m_CurrentAmount < 0.0001f))
                    return false;

                if (TargetPositionCache.CacheMode == TargetPositionCache.Mode.Playback && TargetPositionCache.HasHurrentTimeWindow)
                    m_CurrentTime = TargetPositionCache.CurrentTime * m_FrequencyGain;
                else
                    m_CurrentTime += deltaTime * m_FrequencyGain;

                m_CurrentAmount = Mathf.Max(m_CurrentAmount, Mathf.Sqrt(sqrMag));
                m_CurrentDamping = Mathf.Max(m_CurrentDamping, Mathf.Max(1f, Mathf.Sqrt(m_CurrentAmount)) * m_Duration);

                float gain = m_CurrentAmount * m_AmplitudeGain;
                pos = NoiseSettings.GetCombinedFilterResults(m_SecondaryNoise.PositionNoise, m_CurrentTime, m_NoiseOffsets) * gain;
                rot = Quaternion.Euler(NoiseSettings.GetCombinedFilterResults(m_SecondaryNoise.OrientationNoise, m_CurrentTime, m_NoiseOffsets) * gain);

                m_CurrentAmount -= Utility.Damper.Damp(m_CurrentAmount, m_CurrentDamping, deltaTime);
                m_CurrentDamping -= Utility.Damper.Damp(m_CurrentDamping, m_CurrentDamping, deltaTime);
                return true;
            }
        }

        [Tooltip("When to apply the impulse reaction. Default is after the Noise stage. Modify this if necessary to influence the ordering of extension effects")]
        public CinemachineCore.Stage m_ApplyAfter = CinemachineCore.Stage.Noise;

        [Tooltip("Impulse events on channels not included in the mask will be ignored.")]
        [CinemachineImpulseChannelProperty]
        public int m_ChannelMask;

        [Tooltip("Gain to apply to the Impulse signal. 1 is normal strength. Setting this to 0 completely mutes the signal.")]
        public float m_Gain;

        [Tooltip("Enable this to perform distance calculation in 2D (ignore Z)")]
        public bool m_Use2DDistance;

        [Tooltip("Enable this to process all impulse signals in camera space")]
        public bool m_UseCameraSpace;

        [Tooltip("This controls the secondary reaction of the listener to the incoming impulse. The impulse might be for example a sharp shock, and the secondary reaction could be a vibration whose amplitude and duration is controlled by the size of the original impulse. This allows different listeners to respond in different ways to the same impulse signal.")]
        public ImpulseReaction m_ReactionSettings;

        public CinemachineImpulseListener()
        {
            m_ApplyAfter = CinemachineCore.Stage.Noise;
            m_ChannelMask = 1;
            m_Gain = 1f;
            m_Use2DDistance = false;
            m_UseCameraSpace = true;
            m_ReactionSettings = new ImpulseReaction
            {
                m_AmplitudeGain = 1f,
                m_FrequencyGain = 1f,
                m_Duration = 1f
            };
        }

        private void Reset()
        {
            m_ApplyAfter = CinemachineCore.Stage.Noise;
            m_ChannelMask = 1;
            m_Gain = 1f;
            m_Use2DDistance = false;
            m_UseCameraSpace = true;
            m_ReactionSettings = new ImpulseReaction
            {
                m_AmplitudeGain = 1f,
                m_FrequencyGain = 1f,
                m_Duration = 1f
            };
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage == m_ApplyAfter && deltaTime >= 0f)
            {
                bool haveImpulse = CinemachineImpulseManager.Instance.GetImpulseAt(
                    state.FinalPosition, m_Use2DDistance, m_ChannelMask,
                    out Vector3 impulsePos, out Quaternion impulseRot);
                bool haveReaction = m_ReactionSettings.GetReaction(
                    deltaTime, impulsePos, out Vector3 impulsePos2, out Quaternion impulseRot2);

                if (haveImpulse)
                {
                    impulseRot = Quaternion.SlerpUnclamped(Quaternion.identity, impulseRot, m_Gain);
                    impulsePos *= m_Gain;
                }
                if (haveReaction)
                {
                    impulsePos += impulsePos2;
                    impulseRot *= impulseRot2;
                }
                if (haveImpulse || haveReaction)
                {
                    if (m_UseCameraSpace)
                        impulsePos = state.RawOrientation * impulsePos;
                    state.PositionCorrection += impulsePos;
                    state.OrientationCorrection = state.OrientationCorrection * impulseRot;
                }
            }
        }
    }
}
