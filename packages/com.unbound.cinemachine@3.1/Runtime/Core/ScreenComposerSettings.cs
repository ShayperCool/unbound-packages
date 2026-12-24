using System;
using UnityEngine;

namespace Unity.Cinemachine
{
    [Serializable]
    public partial struct ScreenComposerSettings
    {
        public Vector2 ScreenPosition;
        public DeadZoneSettings DeadZone;
        public HardLimitSettings HardLimits;

        [Serializable]
        public partial struct DeadZoneSettings
        {
            public bool Enabled;
            public Vector2 Size;
        }

        [Serializable]
        public partial struct HardLimitSettings
        {
            public bool Enabled;
            public Vector2 Size;
            public Vector2 Offset;
        }

        public static ScreenComposerSettings Default => new ScreenComposerSettings
        {
            ScreenPosition = Vector2.zero,
            DeadZone = new DeadZoneSettings { Enabled = false, Size = new Vector2(0.2f, 0.2f) },
            HardLimits = new HardLimitSettings { Enabled = false, Size = new Vector2(0.8f, 0.8f), Offset = Vector2.zero },
        };

        public Vector2 EffectiveDeadZoneSize => DeadZone.Enabled ? DeadZone.Size : Vector2.zero;
        public Vector2 EffectiveHardLimitSize => HardLimits.Enabled ? HardLimits.Size : new Vector2(2f, 2f);

        public Rect DeadZoneRect
        {
            get
            {
                Vector2 sz = EffectiveDeadZoneSize;
                Vector2 center = ScreenPosition + new Vector2(0.5f, 0.5f);
                return new Rect(center - sz * 0.5f, sz);
            }
            set
            {
                ScreenPosition = value.center - new Vector2(0.5f, 0.5f);
                DeadZone.Size = new Vector2(Mathf.Clamp01(value.width), Mathf.Clamp01(value.height));
            }
        }

        public Rect HardLimitsRect
        {
            get
            {
                Vector2 sz = EffectiveHardLimitSize;
                Vector2 center = ScreenPosition + new Vector2(0.5f, 0.5f);
                Vector2 maxOff = (sz - EffectiveDeadZoneSize) * 0.5f;
                Vector2 off = new Vector2(
                    Mathf.Clamp(HardLimits.Offset.x, -1f, 1f) * maxOff.x,
                    Mathf.Clamp(HardLimits.Offset.y, -1f, 1f) * maxOff.y);
                return new Rect(center + off - sz * 0.5f, sz);
            }
            set
            {
                HardLimits.Size = new Vector2(Mathf.Clamp(value.width, 0f, 2f), Mathf.Clamp(value.height, 0f, 2f));
                Vector2 center = ScreenPosition + new Vector2(0.5f, 0.5f);
                Vector2 maxOff = (HardLimits.Size - EffectiveDeadZoneSize) * 0.5f;
                Vector2 delta = value.center - center;
                HardLimits.Offset = new Vector2(
                    maxOff.x > 0.0001f ? Mathf.Clamp(delta.x / maxOff.x, -1f, 1f) : 0f,
                    maxOff.y > 0.0001f ? Mathf.Clamp(delta.y / maxOff.y, -1f, 1f) : 0f);
            }
        }

        public void Validate()
        {
            ScreenPosition.x = Mathf.Clamp(ScreenPosition.x, -0.5f, 0.5f);
            ScreenPosition.y = Mathf.Clamp(ScreenPosition.y, -0.5f, 0.5f);
            DeadZone.Size.x = Mathf.Clamp01(DeadZone.Size.x);
            DeadZone.Size.y = Mathf.Clamp01(DeadZone.Size.y);
            HardLimits.Size.x = Mathf.Clamp(HardLimits.Size.x, DeadZone.Enabled ? DeadZone.Size.x : 0f, 2f);
            HardLimits.Size.y = Mathf.Clamp(HardLimits.Size.y, DeadZone.Enabled ? DeadZone.Size.y : 0f, 2f);
            HardLimits.Offset.x = Mathf.Clamp(HardLimits.Offset.x, -1f, 1f);
            HardLimits.Offset.y = Mathf.Clamp(HardLimits.Offset.y, -1f, 1f);
        }

        public static ScreenComposerSettings Lerp(in ScreenComposerSettings a, in ScreenComposerSettings b, float t)
        {
            t = Mathf.Clamp01(t);
            return new ScreenComposerSettings
            {
                ScreenPosition = Vector2.Lerp(a.ScreenPosition, b.ScreenPosition, t),
                DeadZone = new DeadZoneSettings
                {
                    Enabled = a.DeadZone.Enabled || b.DeadZone.Enabled,
                    Size = Vector2.Lerp(a.EffectiveDeadZoneSize, b.EffectiveDeadZoneSize, t),
                },
                HardLimits = new HardLimitSettings
                {
                    Enabled = a.HardLimits.Enabled || b.HardLimits.Enabled,
                    Size = Vector2.Lerp(a.EffectiveHardLimitSize, b.EffectiveHardLimitSize, t),
                    Offset = Vector2.Lerp(a.HardLimits.Offset, b.HardLimits.Offset, t),
                },
            };
        }

        public static bool Approximately(in ScreenComposerSettings a, in ScreenComposerSettings b)
        {
            return Mathf.Approximately(a.ScreenPosition.x, b.ScreenPosition.x)
                && Mathf.Approximately(a.ScreenPosition.y, b.ScreenPosition.y)
                && a.DeadZone.Enabled == b.DeadZone.Enabled
                && Mathf.Approximately(a.DeadZone.Size.x, b.DeadZone.Size.x)
                && Mathf.Approximately(a.DeadZone.Size.y, b.DeadZone.Size.y)
                && a.HardLimits.Enabled == b.HardLimits.Enabled
                && Mathf.Approximately(a.HardLimits.Size.x, b.HardLimits.Size.x)
                && Mathf.Approximately(a.HardLimits.Size.y, b.HardLimits.Size.y)
                && Mathf.Approximately(a.HardLimits.Offset.x, b.HardLimits.Offset.x)
                && Mathf.Approximately(a.HardLimits.Offset.y, b.HardLimits.Offset.y);
        }
    }
}
