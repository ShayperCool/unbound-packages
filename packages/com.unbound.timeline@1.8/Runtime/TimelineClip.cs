// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine.Playables;
using UnityEngine.Serialization;

namespace UnityEngine.Timeline
{
    [Serializable]
    public class TimelineClip : ICurvesOwner, ISerializationCallbackReceiver
    {
        public enum ClipExtrapolation
        {
            None = 0,
            Hold = 1,
            Loop = 2,
            PingPong = 3,
            Continue = 4
        }

        public enum BlendCurveMode
        {
            Auto = 0,
            Manual = 1
        }

        public static readonly ClipCaps kDefaultClipCaps = ClipCaps.Blending;
        public static readonly float kDefaultClipDurationInSeconds = 5.0f;
        public static readonly double kTimeScaleMin = 1e-3;
        public static readonly double kTimeScaleMax = 1e3;

        internal const double kMinDuration = 1.0 / 60.0 * 1e-4;
        internal const double kMaxTimeValue = 1e6;

        [SerializeField, HideInInspector]
        private int m_Version = 1;

        [SerializeField]
        private double m_Start;

        [SerializeField]
        private double m_ClipIn;

        [SerializeField]
        private Object m_Asset;

        [SerializeField, FormerlySerializedAs("m_HackDuration")]
        private double m_Duration = kDefaultClipDurationInSeconds;

        [SerializeField]
        private double m_TimeScale = 1.0;

        [SerializeField]
        private TrackAsset m_ParentTrack;

        [SerializeField]
        private double m_EaseInDuration;

        [SerializeField]
        private double m_EaseOutDuration;

        [SerializeField]
        private double m_BlendInDuration = -1.0;

        [SerializeField]
        private double m_BlendOutDuration = -1.0;

        [SerializeField]
        private AnimationCurve m_MixInCurve;

        [SerializeField]
        private AnimationCurve m_MixOutCurve;

        [SerializeField]
        private BlendCurveMode m_BlendInCurveMode = BlendCurveMode.Auto;

        [SerializeField]
        private BlendCurveMode m_BlendOutCurveMode = BlendCurveMode.Auto;

        [SerializeField]
        private List<string> m_ExposedParameterNames = new List<string>();

        [SerializeField]
        private AnimationClip m_AnimationCurves;

        [SerializeField]
        private bool m_Recordable;

        [SerializeField]
        private ClipExtrapolation m_PostExtrapolationMode = ClipExtrapolation.None;

        [SerializeField]
        private ClipExtrapolation m_PreExtrapolationMode = ClipExtrapolation.None;

        [SerializeField]
        private double m_PostExtrapolationTime;

        [SerializeField]
        private double m_PreExtrapolationTime;

        [SerializeField]
        private string m_DisplayName = string.Empty;

        internal TimelineClip(TrackAsset parent)
        {
            m_ParentTrack = parent;
        }

        public bool hasPreExtrapolation => m_PreExtrapolationMode != ClipExtrapolation.None && m_PreExtrapolationTime > 0.0;
        public bool hasPostExtrapolation => m_PostExtrapolationMode != ClipExtrapolation.None && m_PostExtrapolationTime > 0.0;

        public double timeScale
        {
            get
            {
                if (m_TimeScale == 1.0)
                    return 1.0;
                if ((clipCaps & ClipCaps.SpeedMultiplier) == 0)
                    return 1.0;
                return ClampTimeScale(m_TimeScale);
            }
            set
            {
                m_TimeScale = (clipCaps & ClipCaps.SpeedMultiplier) != 0
                    ? ClampTimeScale(value)
                    : 1.0;
            }
        }

        public double start
        {
            get => m_Start;
            set
            {
                double clamped = SanitizeStart(value);
                if (m_Start != clamped)
                {
                    m_Start = clamped;
                    m_ParentTrack?.OnClipModified();
                }
            }
        }

        public double duration
        {
            get => m_Duration;
            set
            {
                double clamped = SanitizeDuration(value);
                if (m_Duration != clamped)
                {
                    m_Duration = clamped;
                    m_ParentTrack?.OnClipModified();
                }
            }
        }

        public double end => m_Start + m_Duration;

        public double clipIn
        {
            get
            {
                if (m_ClipIn <= 0.0)
                    return 0.0;
                if ((clipCaps & ClipCaps.ClipIn) == 0)
                    return 0.0;
                return m_ClipIn;
            }
            set
            {
                m_ClipIn = (clipCaps & ClipCaps.ClipIn) != 0
                    ? SanitizeNonNegative(value)
                    : 0.0;
            }
        }

        public string displayName
        {
            get => m_DisplayName;
            set => m_DisplayName = value;
        }

        public double clipAssetDuration
        {
            get
            {
                if (m_Asset is IPlayableAsset playableAsset)
                    return playableAsset.duration;
                return double.MaxValue;
            }
        }

        public AnimationClip curves => m_AnimationCurves;

        string ICurvesOwner.defaultCurvesName => "Clip Parameters";

        public bool hasCurves => m_AnimationCurves != null && !m_AnimationCurves.empty;

        public Object asset
        {
            get => m_Asset;
            set => m_Asset = value;
        }

        Object ICurvesOwner.assetOwner => m_ParentTrack != null ? (Object)m_ParentTrack.timelineAsset : null;

        TrackAsset ICurvesOwner.targetTrack => m_ParentTrack;

        [Obsolete("underlyingAsset property is obsolete. Use asset property instead", true)]
        public Object underlyingAsset
        {
            get => m_Asset;
            set => m_Asset = value;
        }

        [Obsolete("parentTrack is deprecated and will be removed in a future release. Use GetParentTrack() and TimelineClipExtensions::MoveToTrack() or TimelineClipExtensions::TryMoveToTrack() instead.", false)]
        public TrackAsset parentTrack
        {
            get => m_ParentTrack;
            set => SetParentTrack_Internal(value);
        }

        public TrackAsset GetParentTrack() => m_ParentTrack;

        internal void SetParentTrack_Internal(TrackAsset newParentTrack)
        {
            if (m_ParentTrack == newParentTrack)
                return;

            if (m_ParentTrack != null)
                m_ParentTrack.RemoveClipInternal(this);

            m_ParentTrack = newParentTrack;

            if (m_ParentTrack != null)
                m_ParentTrack.AddClipInternal(this);
        }

        internal void SetParentTrackDirect(TrackAsset parent)
        {
            m_ParentTrack = parent;
        }

        public double easeInDuration
        {
            get => (clipCaps & ClipCaps.Blending) != 0 ? Math.Max(0.0, m_EaseInDuration) : 0.0;
            set
            {
                if ((clipCaps & ClipCaps.Blending) == 0)
                    return;
                m_EaseInDuration = Math.Clamp(SanitizeNonNegative(value), 0.0, m_Duration);
            }
        }

        public double easeOutDuration
        {
            get => (clipCaps & ClipCaps.Blending) != 0 ? Math.Max(0.0, m_EaseOutDuration) : 0.0;
            set
            {
                if ((clipCaps & ClipCaps.Blending) == 0)
                    return;
                m_EaseOutDuration = Math.Clamp(SanitizeNonNegative(value), 0.0, m_Duration);
            }
        }

        [Obsolete("Use easeOutTime instead (UnityUpgradable) -> easeOutTime", true)]
        public double eastOutTime => m_Duration - easeOutDuration;

        public double easeOutTime => m_Duration - easeOutDuration;

        public double blendInDuration
        {
            get => (clipCaps & ClipCaps.Blending) != 0 ? m_BlendInDuration : -1.0;
            set
            {
                if ((clipCaps & ClipCaps.Blending) == 0)
                {
                    m_BlendInDuration = -1.0;
                    return;
                }
                m_BlendInDuration = double.IsNaN(value) || value <= 0.0 ? -1.0 : Math.Min(value, m_Duration);
            }
        }

        public double blendOutDuration
        {
            get => (clipCaps & ClipCaps.Blending) != 0 ? m_BlendOutDuration : -1.0;
            set
            {
                if ((clipCaps & ClipCaps.Blending) == 0)
                {
                    m_BlendOutDuration = -1.0;
                    return;
                }
                m_BlendOutDuration = double.IsNaN(value) || value <= 0.0 ? -1.0 : Math.Min(value, m_Duration);
            }
        }

        public BlendCurveMode blendInCurveMode
        {
            get => m_BlendInCurveMode;
            set => m_BlendInCurveMode = value;
        }

        public BlendCurveMode blendOutCurveMode
        {
            get => m_BlendOutCurveMode;
            set => m_BlendOutCurveMode = value;
        }

        public bool hasBlendIn => (clipCaps & ClipCaps.Blending) != 0 && m_BlendInDuration > 0.0;
        public bool hasBlendOut => (clipCaps & ClipCaps.Blending) != 0 && m_BlendOutDuration > 0.0;

        public AnimationCurve mixInCurve
        {
            get
            {
                if (m_MixInCurve == null || m_MixInCurve.length < 2)
                    m_MixInCurve = GetDefaultMixInCurve();
                return m_MixInCurve;
            }
            set => m_MixInCurve = value;
        }

        public float mixInPercentage => m_Duration > 0.0 ? (float)(mixInDuration / m_Duration) : 0f;

        public double mixInDuration
        {
            get
            {
                if (m_BlendInDuration <= 0.0 && m_EaseInDuration <= 0.0)
                    return 0.0;
                if ((clipCaps & ClipCaps.Blending) == 0)
                    return 0.0;
                return m_BlendInDuration > 0.0 ? m_BlendInDuration : m_EaseInDuration;
            }
        }

        public AnimationCurve mixOutCurve
        {
            get
            {
                if (m_MixOutCurve == null || m_MixOutCurve.length < 2)
                    m_MixOutCurve = GetDefaultMixOutCurve();
                return m_MixOutCurve;
            }
            set => m_MixOutCurve = value;
        }

        public double mixOutTime => m_Duration - mixOutDuration;

        public double mixOutDuration
        {
            get
            {
                if (m_BlendOutDuration <= 0.0 && m_EaseOutDuration <= 0.0)
                    return 0.0;
                if ((clipCaps & ClipCaps.Blending) == 0)
                    return 0.0;
                return m_BlendOutDuration > 0.0 ? m_BlendOutDuration : m_EaseOutDuration;
            }
        }

        public float mixOutPercentage => m_Duration > 0.0 ? (float)(mixOutDuration / m_Duration) : 0f;

        public bool recordable
        {
            get => m_Recordable;
            internal set => m_Recordable = value;
        }

        [Obsolete("exposedParameter is deprecated and will be removed in a future release", true)]
        public List<string> exposedParameters => m_ExposedParameterNames ?? (m_ExposedParameterNames = new List<string>());

        public ClipCaps clipCaps
        {
            get
            {
                if (m_Asset is ITimelineClipAsset clipAsset)
                    return clipAsset.clipCaps;
                return kDefaultClipCaps;
            }
        }

        public AnimationClip animationClip
        {
            get
            {
                if (m_Asset is AnimationPlayableAsset apa)
                    return apa.clip;
                return m_AnimationCurves;
            }
        }

        public ClipExtrapolation postExtrapolationMode
        {
            get => m_PostExtrapolationMode;
            internal set => m_PostExtrapolationMode = value;
        }

        public ClipExtrapolation preExtrapolationMode
        {
            get => m_PreExtrapolationMode;
            internal set => m_PreExtrapolationMode = value;
        }

        internal double preExtrapolationTime
        {
            get => m_PreExtrapolationTime;
            set => m_PreExtrapolationTime = value > 0.0 ? value : 0.0;
        }

        internal double postExtrapolationTime
        {
            get => m_PostExtrapolationTime;
            set => m_PostExtrapolationTime = value > 0.0 ? value : 0.0;
        }

        public double extrapolatedStart
        {
            get
            {
                if (hasPreExtrapolation)
                    return m_Start - m_PreExtrapolationTime;
                return m_Start;
            }
        }

        public double extrapolatedDuration
        {
            get
            {
                double total = m_Duration;
                if (hasPreExtrapolation)
                    total += m_PreExtrapolationTime;
                if (hasPostExtrapolation)
                {
                    if (double.IsPositiveInfinity(m_PostExtrapolationTime))
                        return double.PositiveInfinity;
                    total += m_PostExtrapolationTime;
                }
                return total;
            }
        }

        public double ToLocalTime(double time)
        {
            if (double.IsNaN(time))
                return 0.0;

            double rel = time - m_Start;
            if (IsPreExtrapolatedTime(time))
                rel = EvaluateExtrapolation(rel, m_Duration, m_PreExtrapolationMode);
            else if (IsPostExtrapolatedTime(time))
                rel = EvaluateExtrapolation(rel, m_Duration, m_PostExtrapolationMode);

            return rel * timeScale + clipIn;
        }

        public double ToLocalTimeUnbound(double time)
        {
            return (time - m_Start) * timeScale + clipIn;
        }

        public float EvaluateMixOut(double time)
        {
            double dur = mixOutDuration;
            if (dur <= 0.0)
                return 1f;

            double mixStart = m_Duration - dur;
            if (time <= mixStart)
                return 1f;
            if (time >= m_Duration)
                return 0f;

            float t = (float)((time - mixStart) / dur);
            if (m_BlendOutCurveMode == BlendCurveMode.Manual && m_MixOutCurve != null && m_MixOutCurve.length > 0)
                return Mathf.Clamp01(m_MixOutCurve.Evaluate(t));

            // Hermite smoothstep 1 -> 0 (0 B allocation)
            float s = t * t * (3f - 2f * t);
            return 1f - s;
        }

        public float EvaluateMixIn(double time)
        {
            double dur = mixInDuration;
            if (dur <= 0.0)
                return 1f;

            if (time <= 0.0)
                return 0f;
            if (time >= dur)
                return 1f;

            float t = (float)(time / dur);
            if (m_BlendInCurveMode == BlendCurveMode.Manual && m_MixInCurve != null && m_MixInCurve.length > 0)
                return Mathf.Clamp01(m_MixInCurve.Evaluate(t));

            // Hermite smoothstep 0 -> 1 (0 B allocation)
            return t * t * (3f - 2f * t);
        }

        public bool IsExtrapolatedTime(double sequenceTime)
        {
            return IsPreExtrapolatedTime(sequenceTime) || IsPostExtrapolatedTime(sequenceTime);
        }

        public bool IsPreExtrapolatedTime(double sequenceTime)
        {
            return hasPreExtrapolation && sequenceTime < m_Start && sequenceTime >= m_Start - m_PreExtrapolationTime;
        }

        public bool IsPostExtrapolatedTime(double sequenceTime)
        {
            double clipEnd = m_Start + m_Duration;
            return hasPostExtrapolation && sequenceTime > clipEnd && sequenceTime <= clipEnd + m_PostExtrapolationTime;
        }

        public void CreateCurves(string curvesClipName)
        {
            if (m_AnimationCurves != null)
                return;
            m_AnimationCurves = new AnimationClip
            {
                name = string.IsNullOrEmpty(curvesClipName) ? "Clip Parameters" : curvesClipName
            };
        }

        public void ConformEaseValues()
        {
            double maxDur = Math.Max(0.0, m_Duration);
            m_EaseInDuration = Math.Clamp(SanitizeNonNegative(m_EaseInDuration), 0.0, maxDur);
            m_EaseOutDuration = Math.Clamp(SanitizeNonNegative(m_EaseOutDuration), 0.0, maxDur);
            double sum = m_EaseInDuration + m_EaseOutDuration;
            if (sum > maxDur && sum > 0.0)
            {
                double scale = maxDur / sum;
                m_EaseInDuration *= scale;
                m_EaseOutDuration *= scale;
            }
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            m_Version = 1;
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            if (m_ExposedParameterNames == null)
                m_ExposedParameterNames = new List<string>();
            if (m_Duration <= 0.0 || double.IsNaN(m_Duration) || double.IsInfinity(m_Duration))
                m_Duration = kDefaultClipDurationInSeconds;
            if (m_Start < 0.0 || double.IsNaN(m_Start))
                m_Start = 0.0;
            if (m_TimeScale <= 0.0 || double.IsNaN(m_TimeScale))
                m_TimeScale = 1.0;
        }

        public override string ToString()
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} ({1:0.###}..{2:0.###})",
                string.IsNullOrEmpty(m_DisplayName) ? "TimelineClip" : m_DisplayName,
                m_Start,
                end);
        }

        internal static AnimationCurve GetDefaultMixInCurve()
        {
            return AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        }

        internal static AnimationCurve GetDefaultMixOutCurve()
        {
            return AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
        }

        internal static double EvaluateExtrapolation(double relTime, double duration, ClipExtrapolation mode)
        {
            switch (mode)
            {
                case ClipExtrapolation.Hold:
                    if (relTime < 0.0) return 0.0;
                    if (relTime > duration) return duration;
                    return relTime;

                case ClipExtrapolation.Loop:
                    if (duration <= 0.0) return 0.0;
                    double looped = relTime % duration;
                    if (looped < 0.0) looped += duration;
                    return looped;

                case ClipExtrapolation.PingPong:
                    if (duration <= 0.0) return 0.0;
                    double period = duration * 2.0;
                    double wrapped = relTime % period;
                    if (wrapped < 0.0) wrapped += period;
                    return wrapped <= duration ? wrapped : period - wrapped;

                case ClipExtrapolation.Continue:
                    return relTime;

                default:
                    return relTime;
            }
        }

        private static double ClampTimeScale(double value)
        {
            if (double.IsNaN(value) || value < kTimeScaleMin)
                return kTimeScaleMin;
            if (value > kTimeScaleMax)
                return kTimeScaleMax;
            return value;
        }

        private static double SanitizeStart(double value)
        {
            if (double.IsNaN(value) || value < 0.0)
                return 0.0;
            if (value > kMaxTimeValue)
                return kMaxTimeValue;
            return value;
        }

        private static double SanitizeDuration(double value)
        {
            if (double.IsNaN(value) || value < kMinDuration)
                return kMinDuration;
            if (value > kMaxTimeValue)
                return kMaxTimeValue;
            return value;
        }

        private static double SanitizeNonNegative(double value)
        {
            if (double.IsNaN(value) || value < 0.0)
                return 0.0;
            return value;
        }
    }
}
