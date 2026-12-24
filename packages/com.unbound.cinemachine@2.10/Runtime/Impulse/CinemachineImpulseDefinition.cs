// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using UnityEngine;

namespace Cinemachine
{
    [Serializable]
    [DocumentationSorting(DocumentationSortingAttribute.Level.API)]
    public class CinemachineImpulseDefinition
    {
        public enum ImpulseShapes
        {
            Custom = 0,
            Recoil = 1,
            Bump = 2,
            Explosion = 3,
            Rumble = 4
        }

        public enum ImpulseTypes
        {
            Uniform = 0,
            Dissipating = 1,
            Propagating = 2,
            Legacy = 3
        }

        public enum RepeatMode
        {
            Stretch = 0,
            Loop = 1
        }

        [CinemachineImpulseChannelProperty]
        [Tooltip("Impulse events generated here will appear on the channels included in the mask.")]
        public int m_ImpulseChannel = 1;

        [Tooltip("Shape of the impact signal")]
        public ImpulseShapes m_ImpulseShape = ImpulseShapes.Bump;

        [Tooltip("Defines the custom shape of the impact signal that will be generated.")]
        public AnimationCurve m_CustomImpulseShape = new AnimationCurve();

        [Tooltip("The time during which the impact signal will occur. The signal shape will be stretched to fill that time.")]
        public float m_ImpulseDuration = 0.2f;

        [Tooltip("How the impulse travels through space and time.")]
        public ImpulseTypes m_ImpulseType = ImpulseTypes.Uniform;

        [Tooltip("This defines how the widely signal will spread within the effect radius before dissipating with distance from the impact point")]
        [Range(0f, 1f)]
        public float m_DissipationRate = 0.25f;

        [Header("Signal Shape")]
        [Tooltip("Legacy mode only: Defines the signal that will be generated.")]
        [CinemachineEmbeddedAssetProperty(true)]
        public SignalSourceAsset m_RawSignal;

        [Tooltip("Legacy mode only: Gain to apply to the amplitudes defined in the signal source. 1 is normal. Setting this to 0 completely mutes the signal.")]
        public float m_AmplitudeGain = 1f;

        [Tooltip("Legacy mode only: Scale factor to apply to the time axis. 1 is normal. Larger magnitudes will make the signal progress more rapidly.")]
        public float m_FrequencyGain = 1f;

        [Tooltip("Legacy mode only: How to fit the signal into the envelope time")]
        public RepeatMode m_RepeatMode = RepeatMode.Stretch;

        [Tooltip("Legacy mode only: Randomize the signal start time")]
        public bool m_Randomize = true;

        [Tooltip("Legacy mode only: This defines the time-envelope of the signal. The raw signal will be time-scaled to fit in the envelope.")]
        [CinemachineImpulseEnvelopeProperty]
        public CinemachineImpulseManager.EnvelopeDefinition m_TimeEnvelope = CinemachineImpulseManager.EnvelopeDefinition.Default();

        [Header("Spatial Range")]
        [Tooltip("Legacy mode only: The signal will have full amplitude in this radius surrounding the impact point. Beyond that it will dissipate with distance.")]
        public float m_ImpactRadius = 100f;

        [Tooltip("Legacy mode only: How the signal direction behaves as the listener moves away from the origin.")]
        public CinemachineImpulseManager.ImpulseEvent.DirectionMode m_DirectionMode = CinemachineImpulseManager.ImpulseEvent.DirectionMode.Fixed;

        [Tooltip("Legacy mode only: This defines how the signal will dissipate with distance beyond the impact radius.")]
        public CinemachineImpulseManager.ImpulseEvent.DissipationMode m_DissipationMode = CinemachineImpulseManager.ImpulseEvent.DissipationMode.ExponentialDecay;

        [Tooltip("The signal will have no effect outside this radius surrounding the impact point.")]
        public float m_DissipationDistance = 100f;

        [Tooltip("The speed (m/s) at which the impulse propagates through space. High speeds allow listeners to react instantaneously, while slower speeds allow listeners in the scene to react as if to a wave spreading from the source.")]
        public float m_PropagationSpeed = 343f;

        private static AnimationCurve[] sStandardShapes;

        private static void CreateStandardShapes()
        {
            int max = (int)ImpulseShapes.Rumble + 1;
            sStandardShapes = new AnimationCurve[max];

            sStandardShapes[(int)ImpulseShapes.Recoil] = new AnimationCurve(
                new Keyframe(0f, 1f, -3.2f, -3.2f),
                new Keyframe(1f, 0f, 0f, 0f));

            sStandardShapes[(int)ImpulseShapes.Bump] = new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 4.4f),
                new Keyframe(0.2f, 1f, 0f, 0f),
                new Keyframe(1f, 0f, -0.8f, 0f));

            sStandardShapes[(int)ImpulseShapes.Explosion] = new AnimationCurve(
                new Keyframe(0f, 1f, 0f, 0f),
                new Keyframe(0.08f, -0.8f, 0f, 0f),
                new Keyframe(0.18f, 0.7f, 0f, 0f),
                new Keyframe(0.32f, -0.45f, 0f, 0f),
                new Keyframe(0.5f, 0.25f, 0f, 0f),
                new Keyframe(0.75f, -0.1f, 0f, 0f),
                new Keyframe(1f, 0f, 0f, 0f));

            sStandardShapes[(int)ImpulseShapes.Rumble] = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.1f, 0.6f),
                new Keyframe(0.2f, -0.7f),
                new Keyframe(0.3f, 0.9f),
                new Keyframe(0.45f, -0.85f),
                new Keyframe(0.6f, 0.65f),
                new Keyframe(0.75f, -0.4f),
                new Keyframe(0.9f, 0.2f),
                new Keyframe(1f, 0f));
        }

        internal static AnimationCurve GetStandardCurve(ImpulseShapes shape)
        {
            if (sStandardShapes == null)
                CreateStandardShapes();
            return sStandardShapes[(int)shape];
        }

        internal AnimationCurve ImpulseCurve
        {
            get
            {
                if (m_ImpulseShape == ImpulseShapes.Custom)
                {
                    if (m_CustomImpulseShape == null)
                        m_CustomImpulseShape = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
                    return m_CustomImpulseShape;
                }
                return GetStandardCurve(m_ImpulseShape);
            }
        }

        public void OnValidate()
        {
            RuntimeUtility.NormalizeCurve(m_CustomImpulseShape, true, false);
            m_ImpulseDuration = Mathf.Max(0.0001f, m_ImpulseDuration);
            m_DissipationDistance = Mathf.Max(0.0001f, m_DissipationDistance);
            m_DissipationRate = Mathf.Clamp01(m_DissipationRate);
            m_PropagationSpeed = Mathf.Max(1f, m_PropagationSpeed);
            m_ImpactRadius = Mathf.Max(0f, m_ImpactRadius);
            m_TimeEnvelope.Validate();
        }

        public void CreateEvent(Vector3 position, Vector3 velocity)
        {
            CreateAndReturnEvent(position, velocity);
        }

        public CinemachineImpulseManager.ImpulseEvent CreateAndReturnEvent(Vector3 position, Vector3 velocity)
        {
            if (m_ImpulseType == ImpulseTypes.Legacy)
                return LegacyCreateAndReturnEvent(position, velocity);

            if ((m_ImpulseShape == ImpulseShapes.Custom && m_CustomImpulseShape == null)
                || Mathf.Abs(m_DissipationDistance) < 0.0001f
                || Mathf.Abs(m_ImpulseDuration) < 0.0001f)
            {
                return null;
            }

            var e = CinemachineImpulseManager.Instance.NewImpulseEvent();
            e.m_Envelope = new CinemachineImpulseManager.EnvelopeDefinition
            {
                m_SustainTime = m_ImpulseDuration
            };
            e.m_SignalSource = new SignalSource(this, velocity);
            e.m_Position = position;
            e.m_Radius = m_ImpulseType == ImpulseTypes.Uniform ? 9999999f : 0f;
            e.m_Channel = m_ImpulseChannel;
            e.m_DirectionMode = CinemachineImpulseManager.ImpulseEvent.DirectionMode.Fixed;
            e.m_DissipationDistance = m_ImpulseType == ImpulseTypes.Uniform ? 0f : m_DissipationDistance;
            e.m_PropagationSpeed = m_ImpulseType == ImpulseTypes.Propagating ? m_PropagationSpeed : 9999999f;
            e.m_CustomDissipation = m_DissipationRate;

            CinemachineImpulseManager.Instance.AddImpulseEvent(e);
            return e;
        }

        private CinemachineImpulseManager.ImpulseEvent LegacyCreateAndReturnEvent(Vector3 position, Vector3 velocity)
        {
            if (m_RawSignal == null || Mathf.Abs(m_TimeEnvelope.Duration) < 0.0001f)
                return null;

            var e = CinemachineImpulseManager.Instance.NewImpulseEvent();
            e.m_Envelope = m_TimeEnvelope;
            if (m_TimeEnvelope.m_ScaleWithImpact)
                e.m_Envelope.m_DecayTime *= Mathf.Sqrt(velocity.magnitude);

            e.m_SignalSource = new LegacySignalSource(this, velocity);
            e.m_Position = position;
            e.m_Radius = m_ImpactRadius;
            e.m_Channel = m_ImpulseChannel;
            e.m_DirectionMode = m_DirectionMode;
            e.m_DissipationMode = m_DissipationMode;
            e.m_DissipationDistance = m_DissipationDistance;
            e.m_PropagationSpeed = m_PropagationSpeed;
            e.m_CustomDissipation = -1f;

            CinemachineImpulseManager.Instance.AddImpulseEvent(e);
            return e;
        }

        private class SignalSource : ISignalSource6D
        {
            private readonly CinemachineImpulseDefinition m_Def;
            private readonly Vector3 m_Velocity;

            public SignalSource(CinemachineImpulseDefinition def, Vector3 velocity)
            {
                m_Def = def;
                m_Velocity = velocity;
            }

            public float SignalDuration => m_Def.m_ImpulseDuration;

            public void GetSignal(float timeSinceSignalStart, out Vector3 pos, out Quaternion rot)
            {
                pos = m_Velocity * m_Def.ImpulseCurve.Evaluate(timeSinceSignalStart / Mathf.Max(0.0001f, SignalDuration));
                rot = Quaternion.identity;
            }
        }

        private class LegacySignalSource : ISignalSource6D
        {
            private readonly CinemachineImpulseDefinition m_Def;
            private readonly Vector3 m_Velocity;
            private readonly float m_StartTimeOffset;

            public LegacySignalSource(CinemachineImpulseDefinition def, Vector3 velocity)
            {
                m_Def = def;
                m_Velocity = velocity;
                if (m_Def.m_Randomize && m_Def.m_RawSignal.SignalDuration <= 0f)
                    m_StartTimeOffset = UnityEngine.Random.Range(-1000f, 1000f);
            }

            public float SignalDuration => m_Def.m_RawSignal.SignalDuration;

            public void GetSignal(float timeSinceSignalStart, out Vector3 pos, out Quaternion rot)
            {
                float time = m_StartTimeOffset + timeSinceSignalStart * m_Def.m_FrequencyGain;
                float signalDuration = SignalDuration;
                if (signalDuration > 0f)
                {
                    if (m_Def.m_RepeatMode == RepeatMode.Loop)
                        time %= signalDuration;
                    else if (m_Def.m_TimeEnvelope.Duration > 0.0001f)
                        time *= signalDuration / m_Def.m_TimeEnvelope.Duration;
                }

                m_Def.m_RawSignal.GetSignal(time, out pos, out rot);
                float gain = m_Velocity.magnitude;
                Vector3 dir = m_Velocity.normalized;
                gain *= m_Def.m_AmplitudeGain;
                pos *= gain;
                pos = Quaternion.FromToRotation(Vector3.down, dir) * pos;
                rot = Quaternion.SlerpUnclamped(Quaternion.identity, rot, gain);
            }
        }
    }
}
