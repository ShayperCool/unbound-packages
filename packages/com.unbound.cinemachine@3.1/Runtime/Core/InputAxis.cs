using System;
using UnityEngine;

namespace Unity.Cinemachine
{
    [Serializable]
    public partial struct InputAxis
    {
        public float Value;
        [Delayed]
        public float Center;
        public Vector2 Range;
        public bool Wrap;
        public RecenteringSettings Recentering;
        [HideInInspector]
        public RestrictionFlags Restrictions;

        private float m_LastValue;
        private float m_RecenteringWaitTimer;
        private bool m_RecenteringActive;

        [Serializable]
        public partial struct RecenteringSettings
        {
            public bool Enabled;
            public float Wait;
            public float Time;

            public static RecenteringSettings Default => new RecenteringSettings
            {
                Enabled = false,
                Wait = 1f,
                Time = 2f,
            };

            public void Validate()
            {
                Wait = Mathf.Max(0f, Wait);
                Time = Mathf.Max(0f, Time);
            }
        }

        [Flags]
        public enum RestrictionFlags
        {
            None = 0,
            RangeIsDriven = 1,
            NoRecentering = 2,
            Momentary = 4,
        }

        public static InputAxis DefaultMomentary => new InputAxis
        {
            Value = 0f,
            Center = 0f,
            Range = new Vector2(-1f, 1f),
            Wrap = false,
            Restrictions = RestrictionFlags.Momentary | RestrictionFlags.NoRecentering,
        };

        public void Validate()
        {
            Range.y = Mathf.Max(Range.x, Range.y);
            Center = ClampValue(Center);
            Value = ClampValue(Value);
            Recentering.Validate();
        }

        public float ClampValue(float v)
        {
            float range = Range.y - Range.x;
            if (range <= 0f)
                return Range.x;
            if (Wrap)
            {
                v = (v - Range.x) % range;
                if (v < 0f) v += range;
                return v + Range.x;
            }
            return Mathf.Clamp(v, Range.x, Range.y);
        }

        public float GetClampedValue() => ClampValue(Value);

        public float GetNormalizedValue()
        {
            float range = Range.y - Range.x;
            return range > 0.0001f ? Mathf.Clamp01((GetClampedValue() - Range.x) / range) : 0f;
        }

        public void Reset()
        {
            Value = Center;
            m_LastValue = Value;
            m_RecenteringWaitTimer = 0f;
            m_RecenteringActive = false;
        }

        public bool TrackValueChange()
        {
            bool changed = Mathf.Abs(Value - m_LastValue) > 0.0001f;
            m_LastValue = Value;
            if (changed)
            {
                m_RecenteringWaitTimer = 0f;
                m_RecenteringActive = false;
            }
            return changed;
        }

        public void TriggerRecentering()
        {
            if ((Restrictions & RestrictionFlags.NoRecentering) != 0)
                return;
            m_RecenteringActive = true;
            m_RecenteringWaitTimer = Recentering.Wait;
        }

        public void CancelRecentering()
        {
            m_RecenteringActive = false;
            m_RecenteringWaitTimer = 0f;
        }

        public void UpdateRecentering(float deltaTime, bool forceCancel)
        {
            UpdateRecentering(deltaTime, forceCancel, Center);
        }

        public void UpdateRecentering(float deltaTime, bool forceCancel, float center)
        {
            if (forceCancel || (Restrictions & RestrictionFlags.NoRecentering) != 0 || deltaTime <= 0f)
            {
                CancelRecentering();
                return;
            }

            if (!m_RecenteringActive)
            {
                if (!Recentering.Enabled)
                    return;
                m_RecenteringWaitTimer += deltaTime;
                if (m_RecenteringWaitTimer < Recentering.Wait)
                    return;
                m_RecenteringActive = true;
            }

            float target = ClampValue(center);
            float diff = target - Value;
            if (Wrap)
            {
                float range = Range.y - Range.x;
                if (range > 0.0001f)
                {
                    if (diff > range * 0.5f) diff -= range;
                    else if (diff < -range * 0.5f) diff += range;
                }
            }

            if (Mathf.Abs(diff) < 0.0001f)
            {
                Value = target;
                m_LastValue = Value;
                m_RecenteringActive = false;
                return;
            }

            float step = Damper.Damp(diff, Recentering.Time, deltaTime);
            Value = ClampValue(Value + step);
            m_LastValue = Value;
        }
    }
}
