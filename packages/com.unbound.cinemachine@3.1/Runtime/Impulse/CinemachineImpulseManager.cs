using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    public partial class CinemachineImpulseManager
    {
        private static CinemachineImpulseManager s_Instance;
        private readonly List<ImpulseEvent> m_ActiveEvents = new List<ImpulseEvent>(16);
        private readonly List<ImpulseEvent> m_ExpiredEvents = new List<ImpulseEvent>(16);

        public bool IgnoreTimeScale = false;

        private CinemachineImpulseManager() { }

        public static CinemachineImpulseManager Instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = new CinemachineImpulseManager();
                return s_Instance;
            }
        }

        public float CurrentTime
        {
            get
            {
                if (CinemachineCore.CurrentTimeOverride >= 0f)
                    return CinemachineCore.CurrentTimeOverride;
                return IgnoreTimeScale ? Time.unscaledTime : Time.time;
            }
        }

        [Serializable]
        public partial struct EnvelopeDefinition
        {
            [FormerlySerializedAs("m_AttackShape")]
            public AnimationCurve AttackShape;
            [FormerlySerializedAs("m_DecayShape")]
            public AnimationCurve DecayShape;
            [FormerlySerializedAs("m_AttackTime")]
            public float AttackTime;
            [FormerlySerializedAs("m_SustainTime")]
            public float SustainTime;
            [FormerlySerializedAs("m_DecayTime")]
            public float DecayTime;
            [FormerlySerializedAs("m_ScaleWithImpact")]
            public bool ScaleWithImpact;
            [FormerlySerializedAs("m_HoldForever")]
            public bool HoldForever;

            public static EnvelopeDefinition Default => new EnvelopeDefinition
            {
                AttackTime = 0f,
                SustainTime = 0.2f,
                DecayTime = 0.7f,
                ScaleWithImpact = true,
                HoldForever = false,
            };

            public float Duration => HoldForever ? -1f : (Mathf.Max(0f, AttackTime) + Mathf.Max(0f, SustainTime) + Mathf.Max(0f, DecayTime));

            public float GetValueAt(float offset)
            {
                if (offset < 0f)
                    return 0f;
                float attack = Mathf.Max(0f, AttackTime);
                if (offset < attack && attack > 0.0001f)
                {
                    float t = offset / attack;
                    return (AttackShape != null && AttackShape.length > 0) ? AttackShape.Evaluate(t) : t;
                }
                offset -= attack;
                if (HoldForever || offset < SustainTime)
                    return 1f;
                offset -= Mathf.Max(0f, SustainTime);
                float decay = Mathf.Max(0f, DecayTime);
                if (offset < decay && decay > 0.0001f)
                {
                    float t = offset / decay;
                    return (DecayShape != null && DecayShape.length > 0) ? DecayShape.Evaluate(t) : (1f - t);
                }
                return 0f;
            }

            public void ChangeStopTime(float offset, bool forceNoDecay)
            {
                if (offset < 0f) offset = 0f;
                if (offset < AttackTime) AttackTime = 0f;
                SustainTime = Mathf.Max(0f, offset - AttackTime);
                if (forceNoDecay) DecayTime = 0f;
                HoldForever = false;
            }

            public void Clear()
            {
                AttackShape = null;
                DecayShape = null;
                AttackTime = 0f;
                SustainTime = 0f;
                DecayTime = 0f;
                ScaleWithImpact = false;
                HoldForever = false;
            }

            public void Validate()
            {
                AttackTime = Mathf.Max(0f, AttackTime);
                SustainTime = Mathf.Max(0f, SustainTime);
                DecayTime = Mathf.Max(0f, DecayTime);
            }
        }

        public partial class ImpulseEvent
        {
            public float StartTime;
            public EnvelopeDefinition Envelope;
            public ISignalSource6D SignalSource;
            public Vector3 Position;
            public float Radius;
            public DirectionModes DirectionMode;
            public int Channel;
            public DissipationModes DissipationMode;
            public float DissipationDistance;
            public float CustomDissipation;
            public float PropagationSpeed;

            public enum DirectionModes
            {
                Fixed = 0,
                RotateTowardSource = 1,
            }

            public enum DissipationModes
            {
                LinearDecay = 0,
                SoftDecay = 1,
                ExponentialDecay = 2,
            }

            internal ImpulseEvent() { }

            public bool Expired
            {
                get
                {
                    float d = Envelope.Duration;
                    float maxDist = Radius + DissipationDistance;
                    float travelTime = (PropagationSpeed > 0.0001f && maxDist > 0f) ? maxDist / PropagationSpeed : 0f;
                    return d >= 0f && (StartTime + d + travelTime <= Instance.CurrentTime);
                }
            }

            public void Cancel(float time, bool forceNoDecay)
            {
                Envelope.HoldForever = false;
                Envelope.ChangeStopTime(time - StartTime, forceNoDecay);
            }

            public float DistanceDecay(float distance)
            {
                float radius = Mathf.Max(Radius, 0f);
                if (distance < radius)
                    return 1f;
                distance -= radius;
                if (DissipationDistance <= 0f)
                    return 1f;
                if (distance >= DissipationDistance)
                    return 0f;

                if (CustomDissipation >= 0f)
                {
                    float t = distance / DissipationDistance;
                    return Mathf.Pow(1f - t, Mathf.Lerp(1f, 6f, CustomDissipation));
                }

                switch (DissipationMode)
                {
                    case DissipationModes.LinearDecay:
                        return 1f - distance / DissipationDistance;
                    case DissipationModes.SoftDecay:
                    {
                        float t = distance / DissipationDistance;
                        return 1f - (3f * t * t - 2f * t * t * t);
                    }
                    case DissipationModes.ExponentialDecay:
                        return Mathf.Exp(-4.60517f * distance / DissipationDistance);
                    default:
                        return 1f;
                }
            }

            public bool GetDecayedSignal(
                Vector3 listenerPosition, bool use2D,
                out Vector3 pos, out Quaternion rot)
            {
                if (SignalSource != null)
                {
                    Vector3 delta = listenerPosition - Position;
                    if (use2D) delta.z = 0f;
                    float distance = delta.magnitude;
                    float travelDelay = (PropagationSpeed > 0.0001f && distance > Radius)
                        ? (distance - Radius) / PropagationSpeed
                        : 0f;
                    float time = Instance.CurrentTime - StartTime - travelDelay;
                    float decay = Envelope.GetValueAt(time) * DistanceDecay(distance);
                    if (decay > 0.0001f)
                    {
                        SignalSource.GetSignal(time, out pos, out rot);
                        pos *= decay;
                        rot = Quaternion.SlerpUnclamped(Quaternion.identity, rot, decay);
                        if (DirectionMode == DirectionModes.RotateTowardSource && distance > 0.0001f)
                        {
                            Quaternion q = Quaternion.FromToRotation(Vector3.up, delta / distance);
                            pos = q * pos;
                        }
                        return true;
                    }
                }
                pos = Vector3.zero;
                rot = Quaternion.identity;
                return false;
            }

            public void Clear()
            {
                Envelope.Clear();
                StartTime = 0f;
                SignalSource = null;
                Position = Vector3.zero;
                Channel = 0;
                Radius = 0f;
                DissipationDistance = 100f;
                DissipationMode = DissipationModes.ExponentialDecay;
                CustomDissipation = -1f;
                PropagationSpeed = 343f;
                DirectionMode = DirectionModes.Fixed;
            }
        }

        public ImpulseEvent NewImpulseEvent()
        {
            ImpulseEvent e;
            int last = m_ExpiredEvents.Count - 1;
            if (last >= 0)
            {
                e = m_ExpiredEvents[last];
                m_ExpiredEvents.RemoveAt(last);
            }
            else
            {
                e = new ImpulseEvent();
            }
            e.Clear();
            return e;
        }

        public void AddImpulseEvent(ImpulseEvent e)
        {
            if (e != null)
            {
                e.StartTime = CurrentTime;
                m_ActiveEvents.Add(e);
            }
        }

        public void Clear()
        {
            for (int i = 0; i < m_ActiveEvents.Count; i++)
            {
                m_ActiveEvents[i].Clear();
                if (m_ExpiredEvents.Count < 64)
                    m_ExpiredEvents.Add(m_ActiveEvents[i]);
            }
            m_ActiveEvents.Clear();
        }

        public bool GetImpulseAt(
            Vector3 listenerLocation, bool distance2D, int channelMask,
            out Vector3 pos, out Quaternion rot)
        {
            bool nonzero = false;
            pos = Vector3.zero;
            rot = Quaternion.identity;

            for (int i = m_ActiveEvents.Count - 1; i >= 0; i--)
            {
                var e = m_ActiveEvents[i];
                if (e == null || e.Expired)
                {
                    m_ActiveEvents.RemoveAt(i);
                    if (e != null)
                    {
                        e.Clear();
                        if (m_ExpiredEvents.Count < 64)
                            m_ExpiredEvents.Add(e);
                    }
                    continue;
                }
                if ((e.Channel & channelMask) != 0)
                {
                    if (e.GetDecayedSignal(listenerLocation, distance2D, out Vector3 pos2, out Quaternion rot2))
                    {
                        nonzero = true;
                        pos += pos2;
                        rot *= rot2;
                    }
                }
            }
            return nonzero;
        }

        public bool GetStrongestImpulseAt(
            Vector3 listenerLocation, bool distance2D, int channelMask,
            out Vector3 pos, out Quaternion rot)
        {
            bool nonzero = false;
            pos = Vector3.zero;
            rot = Quaternion.identity;
            float bestMagSq = -1f;

            for (int i = m_ActiveEvents.Count - 1; i >= 0; i--)
            {
                var e = m_ActiveEvents[i];
                if (e == null || e.Expired)
                {
                    m_ActiveEvents.RemoveAt(i);
                    if (e != null)
                    {
                        e.Clear();
                        if (m_ExpiredEvents.Count < 64)
                            m_ExpiredEvents.Add(e);
                    }
                    continue;
                }
                if ((e.Channel & channelMask) != 0)
                {
                    if (e.GetDecayedSignal(listenerLocation, distance2D, out Vector3 pos2, out Quaternion rot2))
                    {
                        float magSq = pos2.sqrMagnitude;
                        if (!nonzero || magSq > bestMagSq)
                        {
                            nonzero = true;
                            bestMagSq = magSq;
                            pos = pos2;
                            rot = rot2;
                        }
                    }
                }
            }
            return nonzero;
        }
    }
}
