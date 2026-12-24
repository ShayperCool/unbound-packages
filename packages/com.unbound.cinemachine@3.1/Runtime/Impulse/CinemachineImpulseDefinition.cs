using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [Serializable]
    public partial class CinemachineImpulseDefinition
    {
        [FormerlySerializedAs("m_ImpulseChannel")]
        public int ImpulseChannel = 1;

        [FormerlySerializedAs("m_ImpulseShape")]
        public ImpulseShapes ImpulseShape = ImpulseShapes.Bump;

        [FormerlySerializedAs("m_CustomImpulseShape")]
        public AnimationCurve CustomImpulseShape = new AnimationCurve();

        [FormerlySerializedAs("m_ImpulseDuration")]
        public float ImpulseDuration = 0.2f;

        [FormerlySerializedAs("m_ImpulseType")]
        public ImpulseTypes ImpulseType = ImpulseTypes.Uniform;

        [FormerlySerializedAs("m_DissipationRate")]
        public float DissipationRate = 0.25f;

        [FormerlySerializedAs("m_RawSignal")]
        public SignalSourceAsset RawSignal;

        [FormerlySerializedAs("m_AmplitudeGain")]
        public float AmplitudeGain = 1f;

        [FormerlySerializedAs("m_FrequencyGain")]
        public float FrequencyGain = 1f;

        [FormerlySerializedAs("m_RepeatMode")]
        public RepeatModes RepeatMode = RepeatModes.Stretch;

        [FormerlySerializedAs("m_Randomize")]
        public bool Randomize = true;

        [FormerlySerializedAs("m_TimeEnvelope")]
        public CinemachineImpulseManager.EnvelopeDefinition TimeEnvelope = CinemachineImpulseManager.EnvelopeDefinition.Default;

        [FormerlySerializedAs("m_ImpactRadius")]
        public float ImpactRadius = 100f;

        [FormerlySerializedAs("m_DirectionMode")]
        public CinemachineImpulseManager.ImpulseEvent.DirectionModes DirectionMode = CinemachineImpulseManager.ImpulseEvent.DirectionModes.Fixed;

        [FormerlySerializedAs("m_DissipationMode")]
        public CinemachineImpulseManager.ImpulseEvent.DissipationModes DissipationMode = CinemachineImpulseManager.ImpulseEvent.DissipationModes.ExponentialDecay;

        [FormerlySerializedAs("m_DissipationDistance")]
        public float DissipationDistance = 100f;

        [FormerlySerializedAs("m_PropagationSpeed")]
        public float PropagationSpeed = 343f;

        public enum ImpulseShapes
        {
            Custom = 0,
            Recoil = 1,
            Bump = 2,
            Explosion = 3,
            Rumble = 4,
        }

        public enum ImpulseTypes
        {
            Uniform = 0,
            Dissipating = 1,
            Propagating = 2,
            Legacy = 3,
        }

        public enum RepeatModes
        {
            Stretch = 0,
            Loop = 1,
        }

        private class ShapeSignalSource : ISignalSource6D
        {
            public ImpulseShapes Shape;
            public AnimationCurve CustomCurve;
            public float Duration;
            public Vector3 Velocity;
            public SignalSourceAsset RawSignal;
            public float AmplitudeGain;
            public float FrequencyGain;

            public float SignalDuration => Duration;

            public void GetSignal(float timeSinceSignalStart, out Vector3 pos, out Quaternion rot)
            {
                if (RawSignal != null)
                {
                    RawSignal.GetSignal(timeSinceSignalStart * FrequencyGain, out pos, out rot);
                    float scale = Velocity.magnitude * AmplitudeGain;
                    pos *= scale;
                    rot = Quaternion.SlerpUnclamped(Quaternion.identity, rot, scale);
                    return;
                }

                float d = Mathf.Max(0.0001f, Duration);
                float t = Mathf.Clamp01(timeSinceSignalStart / d);
                float amp;
                switch (Shape)
                {
                    case ImpulseShapes.Custom:
                        amp = (CustomCurve != null && CustomCurve.length > 0) ? CustomCurve.Evaluate(t) : Mathf.Sin(t * Mathf.PI);
                        break;
                    case ImpulseShapes.Recoil:
                        amp = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.5f);
                        break;
                    case ImpulseShapes.Bump:
                        amp = Mathf.Sin(t * Mathf.PI);
                        break;
                    case ImpulseShapes.Explosion:
                        amp = Mathf.Sin(t * Mathf.PI * 5f) * (1f - t);
                        break;
                    case ImpulseShapes.Rumble:
                        amp = Mathf.Sin(t * Mathf.PI * 10f) * Mathf.Sin(t * Mathf.PI);
                        break;
                    default:
                        amp = Mathf.Sin(t * Mathf.PI);
                        break;
                }
                pos = Velocity * amp;
                rot = Quaternion.identity;
            }
        }

        public CinemachineImpulseDefinition() { }

        public void OnValidate()
        {
            ImpulseDuration = Mathf.Max(0.0001f, ImpulseDuration);
            DissipationDistance = Mathf.Max(0f, DissipationDistance);
            ImpactRadius = Mathf.Max(0f, ImpactRadius);
            PropagationSpeed = Mathf.Max(0.01f, PropagationSpeed);
            TimeEnvelope.Validate();
        }

        public void CreateEvent(Vector3 position, Vector3 velocity)
        {
            CreateAndReturnEvent(position, velocity);
        }

        public CinemachineImpulseManager.ImpulseEvent CreateAndReturnEvent(Vector3 position, Vector3 velocity)
        {
            if (velocity.sqrMagnitude < 1e-8f)
                return null;

            var e = CinemachineImpulseManager.Instance.NewImpulseEvent();
            e.Position = position;
            e.Channel = ImpulseChannel;

            float dur = Mathf.Max(0.001f, ImpulseDuration);
            if (ImpulseType == ImpulseTypes.Legacy)
            {
                e.Envelope = TimeEnvelope;
                e.Radius = ImpactRadius;
                e.DissipationDistance = DissipationDistance;
                e.DissipationMode = DissipationMode;
                e.CustomDissipation = -1f;
                e.PropagationSpeed = PropagationSpeed;
                e.DirectionMode = DirectionMode;
            }
            else
            {
                e.Envelope = new CinemachineImpulseManager.EnvelopeDefinition
                {
                    AttackTime = 0f,
                    SustainTime = dur,
                    DecayTime = 0f,
                    ScaleWithImpact = false,
                    HoldForever = false,
                };
                e.Radius = 0f;
                e.DirectionMode = CinemachineImpulseManager.ImpulseEvent.DirectionModes.Fixed;
                e.CustomDissipation = ImpulseType == ImpulseTypes.Uniform ? -1f : DissipationRate;
                e.DissipationDistance = ImpulseType == ImpulseTypes.Uniform ? 0f : DissipationDistance;
                e.PropagationSpeed = ImpulseType == ImpulseTypes.Propagating ? PropagationSpeed : 0f;
            }

            e.SignalSource = new ShapeSignalSource
            {
                Shape = ImpulseShape,
                CustomCurve = CustomImpulseShape,
                Duration = ImpulseType == ImpulseTypes.Legacy ? Mathf.Max(0.001f, TimeEnvelope.Duration) : dur,
                Velocity = velocity,
                RawSignal = ImpulseType == ImpulseTypes.Legacy ? RawSignal : null,
                AmplitudeGain = AmplitudeGain,
                FrequencyGain = FrequencyGain,
            };

            CinemachineImpulseManager.Instance.AddImpulseEvent(e);
            return e;
        }
    }
}
