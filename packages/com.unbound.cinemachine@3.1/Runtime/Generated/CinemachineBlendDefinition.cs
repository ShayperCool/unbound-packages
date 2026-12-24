using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [Serializable]
    public partial struct CinemachineBlendDefinition
    {
        [FormerlySerializedAs("m_Style")]
        public Styles Style;
        [FormerlySerializedAs("m_Time")]
        public float Time;
        [FormerlySerializedAs("m_CustomCurve")]
        public AnimationCurve CustomCurve;

        public enum Styles
        {
            Cut = 0,
            EaseInOut = 1,
            EaseIn = 2,
            EaseOut = 3,
            HardIn = 4,
            HardOut = 5,
            Linear = 6,
            Custom = 7,
        }

        public delegate CinemachineBlendDefinition LookupBlendDelegate(
            ICinemachineCamera outgoing, ICinemachineCamera incoming);

        private static AnimationCurve[] s_StandardCurves;

        public CinemachineBlendDefinition(Styles style, float time)
        {
            Style = style;
            Time = time;
            CustomCurve = null;
        }

        public float BlendTime => Style == Styles.Cut ? 0f : Mathf.Max(0f, Time);

        private static void EnsureStandardCurves()
        {
            if (s_StandardCurves != null)
                return;

            s_StandardCurves = new AnimationCurve[(int)Styles.Custom];

            // Cut
            s_StandardCurves[(int)Styles.Cut] = new AnimationCurve();

            // EaseInOut: smooth S-curve (slope 0 at both ends, 0.5 at 0.5)
            s_StandardCurves[(int)Styles.EaseInOut] = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

            // EaseIn: fast start, eases softly into incoming camera (midpoint > 0.5)
            s_StandardCurves[(int)Styles.EaseIn] = new AnimationCurve(
                new Keyframe(0f, 0f, 2f, 2f),
                new Keyframe(1f, 1f, 0f, 0f));

            // EaseOut: eases softly out of outgoing camera, faster finish (midpoint < 0.5)
            s_StandardCurves[(int)Styles.EaseOut] = new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 0f),
                new Keyframe(1f, 1f, 2f, 2f));

            // HardIn: slow start, steep arrival into incoming camera (midpoint < 0.5)
            s_StandardCurves[(int)Styles.HardIn] = new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 0f),
                new Keyframe(1f, 1f, 3f, 3f));

            // HardOut: steep departure out of outgoing camera, soft finish (midpoint > 0.5)
            s_StandardCurves[(int)Styles.HardOut] = new AnimationCurve(
                new Keyframe(0f, 0f, 3f, 3f),
                new Keyframe(1f, 1f, 0f, 0f));

            // Linear
            s_StandardCurves[(int)Styles.Linear] = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        }

        public AnimationCurve BlendCurve
        {
            get
            {
                if (Style == Styles.Custom)
                {
                    if (CustomCurve == null || CustomCurve.length == 0)
                    {
                        EnsureStandardCurves();
                        return s_StandardCurves[(int)Styles.Linear];
                    }
                    return CustomCurve;
                }
                EnsureStandardCurves();
                int idx = (int)Style;
                if (idx >= 0 && idx < s_StandardCurves.Length)
                    return s_StandardCurves[idx];
                return s_StandardCurves[(int)Styles.EaseInOut];
            }
        }
    }
}
