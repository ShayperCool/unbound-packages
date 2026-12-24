// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections.Generic;
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.API)]
    public class CinemachineImpulseManager
    {
        private static CinemachineImpulseManager sInstance;

        public bool IgnoreTimeScale;

        private readonly List<ImpulseEvent> m_ExpiredEvents = new List<ImpulseEvent>(16);
        private readonly List<ImpulseEvent> m_ActiveEvents = new List<ImpulseEvent>(16);

        private CinemachineImpulseManager()
        {
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitializeModule()
        {
            if (sInstance != null)
                sInstance.Clear();
            sInstance = null;
        }

        public static CinemachineImpulseManager Instance
        {
            get
            {
                if (sInstance == null)
                    sInstance = new CinemachineImpulseManager();
                return sInstance;
            }
        }

        public float CurrentTime => IgnoreTimeScale ? Time.realtimeSinceStartup : CinemachineCore.CurrentTime;

        [Serializable]
        public struct EnvelopeDefinition
        {
            [Tooltip("Normalized curve defining the shape of the start of the envelope. If blank a default curve will be used")]
            public AnimationCurve m_AttackShape;

            [Tooltip("Normalized curve defining the shape of the end of the envelope. If blank a default curve will be used")]
            public AnimationCurve m_DecayShape;

            [Tooltip("Duration in seconds of the attack. Attack curve will be scaled to fit. Must be >= 0.")]
            public float m_AttackTime;

            [Tooltip("Duration in seconds of the central fully-scaled part of the envelope. Must be >= 0.")]
            public float m_SustainTime;

            [Tooltip("Duration in seconds of the decay. Decay curve will be scaled to fit. Must be >= 0.")]
            public float m_DecayTime;

            [Tooltip("If checked, signal amplitude scaling will also be applied to the time envelope of the signal. Stronger signals will last longer.")]
            public bool m_ScaleWithImpact;

            [Tooltip("If true, then duration is infinite.")]
            public bool m_HoldForever;

            public static EnvelopeDefinition Default()
            {
                return new EnvelopeDefinition
                {
                    m_DecayTime = 0.7f,
                    m_SustainTime = 0.2f,
                    m_ScaleWithImpact = true
                };
            }

            public float Duration => m_HoldForever ? -1f : m_AttackTime + m_SustainTime + m_DecayTime;

            public float GetValueAt(float offset)
            {
                if (offset >= 0f)
                {
                    if (offset < m_AttackTime && m_AttackTime > UnityVectorExtensions.Epsilon)
                    {
                        if (m_AttackShape == null || m_AttackShape.length < 2)
                            return Damper.Damp(1f, m_AttackTime, offset);
                        return m_AttackShape.Evaluate(offset / m_AttackTime);
                    }
                    offset -= m_AttackTime;
                    if (m_HoldForever || offset < m_SustainTime)
                        return 1f;
                    offset -= m_SustainTime;
                    if (offset < m_DecayTime && m_DecayTime > UnityVectorExtensions.Epsilon)
                    {
                        if (m_DecayShape == null || m_DecayShape.length < 2)
                            return 1f - Damper.Damp(1f, m_DecayTime, offset);
                        return m_DecayShape.Evaluate(offset / m_DecayTime);
                    }
                }
                return 0f;
            }

            public void ChangeStopTime(float offset, bool forceNoDecay)
            {
                if (offset < 0f)
                    offset = 0f;
                if (offset < m_AttackTime)
                    m_AttackTime = 0f;
                m_SustainTime = offset - m_AttackTime;
                if (forceNoDecay)
                    m_DecayTime = 0f;
            }

            public void Clear()
            {
                m_AttackShape = m_DecayShape = null;
                m_AttackTime = m_SustainTime = m_DecayTime = 0f;
            }

            public void Validate()
            {
                m_AttackTime = Mathf.Max(0f, m_AttackTime);
                m_DecayTime = Mathf.Max(0f, m_DecayTime);
                m_SustainTime = Mathf.Max(0f, m_SustainTime);
                m_AttackShape = RuntimeUtility.NormalizeCurve(m_AttackShape, true, true);
                m_DecayShape = RuntimeUtility.NormalizeCurve(m_DecayShape, true, true);
            }
        }

        public class ImpulseEvent
        {
            public enum DirectionMode
            {
                Fixed = 0,
                RotateTowardSource = 1
            }

            public enum DissipationMode
            {
                LinearDecay = 0,
                SoftDecay = 1,
                ExponentialDecay = 2
            }

            public float m_StartTime;
            public EnvelopeDefinition m_Envelope;
            public ISignalSource6D m_SignalSource;
            public Vector3 m_Position;
            public float m_Radius;
            public DirectionMode m_DirectionMode = DirectionMode.Fixed;
            public int m_Channel;
            public DissipationMode m_DissipationMode = DissipationMode.ExponentialDecay;
            public float m_DissipationDistance;
            public float m_CustomDissipation;
            public float m_PropagationSpeed;

            internal ImpulseEvent()
            {
            }

            public bool Expired
            {
                get
                {
                    float d = m_Envelope.Duration;
                    float maxDistance = m_Radius + m_DissipationDistance;
                    float time = Instance.CurrentTime - maxDistance / Mathf.Max(1f, m_PropagationSpeed);
                    return d > 0f && m_StartTime + d <= time;
                }
            }

            public void Cancel(float time, bool forceNoDecay)
            {
                m_Envelope.m_HoldForever = false;
                m_Envelope.ChangeStopTime(time - m_StartTime, forceNoDecay);
            }

            public float DistanceDecay(float distance)
            {
                float radius = Mathf.Max(m_Radius, 0f);
                if (distance < radius)
                    return 1f;
                distance -= radius;
                if (distance >= m_DissipationDistance)
                    return 0f;
                if (m_CustomDissipation >= 0f)
                    return EvaluateDissipationScale(m_CustomDissipation, distance / m_DissipationDistance);
                switch (m_DissipationMode)
                {
                    case DissipationMode.LinearDecay:
                        return Mathf.Lerp(1f, 0f, distance / m_DissipationDistance);
                    case DissipationMode.SoftDecay:
                        return 0.5f * (1f + Mathf.Cos(Mathf.PI * (distance / m_DissipationDistance)));
                    case DissipationMode.ExponentialDecay:
                    default:
                        return 1f - Damper.Damp(1f, m_DissipationDistance, distance);
                }
            }

            public bool GetDecayedSignal(Vector3 listenerPosition, bool use2D, out Vector3 pos, out Quaternion rot)
            {
                if (m_SignalSource != null)
                {
                    float distance = use2D
                        ? Vector2.Distance(listenerPosition, m_Position)
                        : Vector3.Distance(listenerPosition, m_Position);
                    float time = Instance.CurrentTime - m_StartTime - distance / Mathf.Max(1f, m_PropagationSpeed);
                    float scale = m_Envelope.GetValueAt(time) * DistanceDecay(distance);
                    if (scale != 0f)
                    {
                        m_SignalSource.GetSignal(time, out pos, out rot);
                        pos *= scale;
                        rot = Quaternion.SlerpUnclamped(Quaternion.identity, rot, scale);
                        if (m_DirectionMode == DirectionMode.RotateTowardSource && distance > UnityVectorExtensions.Epsilon)
                        {
                            Quaternion q = Quaternion.FromToRotation(Vector3.up, listenerPosition - m_Position);
                            if (m_Radius > UnityVectorExtensions.Epsilon)
                            {
                                float t = Mathf.Clamp01(distance / m_Radius);
                                q = Quaternion.Slerp(Quaternion.identity, q, t * t);
                            }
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
                m_Envelope.Clear();
                m_StartTime = 0f;
                m_SignalSource = null;
                m_Position = Vector3.zero;
                m_Channel = 0;
                m_Radius = 0f;
                m_DissipationDistance = 100f;
                m_DissipationMode = DissipationMode.ExponentialDecay;
                m_CustomDissipation = -1f;
                m_PropagationSpeed = 343f;
                m_DirectionMode = DirectionMode.Fixed;
            }
        }

        internal static float EvaluateDissipationScale(float spread, float normalizedDistance)
        {
            const float kMin = -0.8f;
            const float kMax = 0.8f;
            spread = kMin + (kMax - kMin) * (1f - Mathf.Clamp01(spread));
            float b = (2f * spread) / (1f - spread);
            float x = 1f - Mathf.Clamp01(normalizedDistance);
            return x / (b * (1f - x) + 1f);
        }

        public bool GetImpulseAt(Vector3 listenerLocation, bool distance2D, int channelMask, out Vector3 pos, out Quaternion rot)
        {
            bool nonzero = false;
            pos = Vector3.zero;
            rot = Quaternion.identity;

            if (m_ActiveEvents.Count > 0)
            {
                for (int i = m_ActiveEvents.Count - 1; i >= 0; --i)
                {
                    ImpulseEvent e = m_ActiveEvents[i];
                    if (e == null || e.Expired)
                    {
                        m_ActiveEvents.RemoveAt(i);
                        if (e != null)
                        {
                            e.Clear();
                            m_ExpiredEvents.Add(e);
                        }
                    }
                    else if ((e.m_Channel & channelMask) != 0)
                    {
                        if (e.GetDecayedSignal(listenerLocation, distance2D, out Vector3 pos2, out Quaternion rot2))
                        {
                            nonzero = true;
                            pos += pos2;
                            rot *= rot2;
                        }
                    }
                }
            }
            return nonzero;
        }

        public ImpulseEvent NewImpulseEvent()
        {
            ImpulseEvent e;
            if (m_ExpiredEvents.Count == 0)
            {
                e = new ImpulseEvent { m_CustomDissipation = -1f };
            }
            else
            {
                int last = m_ExpiredEvents.Count - 1;
                e = m_ExpiredEvents[last];
                m_ExpiredEvents.RemoveAt(last);
            }
            return e;
        }

        public void AddImpulseEvent(ImpulseEvent e)
        {
            if (e != null)
            {
                e.m_StartTime = CurrentTime;
                m_ActiveEvents.Add(e);
            }
        }

        public void Clear()
        {
            for (int i = 0; i < m_ActiveEvents.Count; ++i)
            {
                if (m_ActiveEvents[i] != null)
                {
                    m_ActiveEvents[i].Clear();
                    m_ExpiredEvents.Add(m_ActiveEvents[i]);
                }
            }
            m_ActiveEvents.Clear();
        }
    }
}
