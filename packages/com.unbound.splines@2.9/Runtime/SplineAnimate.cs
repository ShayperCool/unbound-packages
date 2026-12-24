using System;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    [AddComponentMenu("Splines/Spline Animate")]
    [ExecuteInEditMode]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.splines@latest/index.html?subfolder=/manual/animate-component.html")]
    public class SplineAnimate : SplineComponent
    {
        public enum Method
        {
            Time = 0,
            Speed = 1
        }

        public enum LoopMode
        {
            Once = 0,
            Loop = 1,
            LoopEaseInOnce = 2,
            PingPong = 3
        }

        public enum EasingMode
        {
            None = 0,
            EaseIn = 1,
            EaseOut = 2,
            EaseInOut = 3
        }

        public enum AlignmentMode
        {
            None = 0,
            SplineElement = 1,
            SplineObject = 2,
            World = 3
        }

        [SerializeField]
        private SplineContainer m_Target;

        [SerializeField]
        private bool m_PlayOnAwake = true;

        [SerializeField]
        private LoopMode m_LoopMode = LoopMode.Loop;

        [SerializeField]
        private Method m_Method = Method.Time;

        [SerializeField]
        private float m_Duration = 1f;

        [SerializeField]
        private float m_MaxSpeed = 10f;

        [SerializeField]
        private EasingMode m_EasingMode = EasingMode.None;

        [SerializeField]
        private AlignmentMode m_AlignmentMode = AlignmentMode.SplineElement;

        [SerializeField]
        private AlignAxis m_ObjectForwardAxis = AlignAxis.ZAxis;

        [SerializeField]
        private AlignAxis m_ObjectUpAxis = AlignAxis.YAxis;

        [SerializeField]
        private float m_StartOffset;

        [NonSerialized]
        private float m_StartOffsetT;

        [NonSerialized]
        private float m_SplineLength = -1f;

        [NonSerialized]
        private bool m_Playing;

        [NonSerialized]
        private float m_NormalizedTime;

        [NonSerialized]
        private float m_ElapsedTime;

        public event Action<Vector3, Quaternion> Updated;

        [Obsolete("Use Updated instead.", false)]
        public event Action<Vector3, Quaternion> onUpdated;

        public event Action Completed;

        public SplineContainer Container
        {
            get => m_Target;
            set
            {
                m_Target = value;
                RecalculateAnimationParameters();
            }
        }

        [Obsolete("Use Container instead.", false)]
        public SplineContainer splineContainer => Container;

        public bool PlayOnAwake
        {
            get => m_PlayOnAwake;
            set => m_PlayOnAwake = value;
        }

        [Obsolete("Use PlayOnAwake instead.", false)]
        public bool playOnAwake => PlayOnAwake;

        public LoopMode Loop
        {
            get => m_LoopMode;
            set => m_LoopMode = value;
        }

        [Obsolete("Use Loop instead.", false)]
        public LoopMode loopMode => Loop;

        public Method AnimationMethod
        {
            get => m_Method;
            set
            {
                m_Method = value;
                RecalculateAnimationParameters();
            }
        }

        [Obsolete("Use AnimationMethod instead.", false)]
        public Method method => AnimationMethod;

        public float Duration
        {
            get => m_Duration;
            set
            {
                if (m_Method == Method.Time)
                {
                    m_Duration = math.max(0f, value);
                    CalculateMaxSpeed();
                }
            }
        }

        [Obsolete("Use Duration instead.", false)]
        public float duration => Duration;

        public float MaxSpeed
        {
            get => m_MaxSpeed;
            set
            {
                if (m_Method == Method.Speed)
                {
                    m_MaxSpeed = math.max(0f, value);
                    CalculateDuration();
                }
            }
        }

        [Obsolete("Use MaxSpeed instead.", false)]
        public float maxSpeed => MaxSpeed;

        public EasingMode Easing
        {
            get => m_EasingMode;
            set => m_EasingMode = value;
        }

        [Obsolete("Use Easing instead.", false)]
        public EasingMode easingMode => Easing;

        public AlignmentMode Alignment
        {
            get => m_AlignmentMode;
            set => m_AlignmentMode = value;
        }

        [Obsolete("Use Alignment instead.", false)]
        public AlignmentMode alignmentMode => Alignment;

        public AlignAxis ObjectForwardAxis
        {
            get => m_ObjectForwardAxis;
            set => m_ObjectForwardAxis = value;
        }

        [Obsolete("Use ObjectForwardAxis instead.", false)]
        public AlignAxis objectForwardAxis => ObjectForwardAxis;

        public AlignAxis ObjectUpAxis
        {
            get => m_ObjectUpAxis;
            set => m_ObjectUpAxis = value;
        }

        [Obsolete("Use ObjectUpAxis instead.", false)]
        public AlignAxis objectUpAxis => ObjectUpAxis;

        public float StartOffset
        {
            get => m_StartOffset;
            set
            {
                m_StartOffset = math.clamp(value, 0f, 1f);
                m_StartOffsetT = m_StartOffset;
            }
        }

        public float NormalizedTime
        {
            get => m_NormalizedTime;
            set
            {
                m_NormalizedTime = m_LoopMode == LoopMode.Once
                    ? math.clamp(value, 0f, 1f)
                    : Repeat01(value);
                m_ElapsedTime = m_NormalizedTime * m_Duration;
                UpdateTransform();
            }
        }

        [Obsolete("Use NormalizedTime instead.", false)]
        public float normalizedTime => NormalizedTime;

        public float ElapsedTime
        {
            get => m_ElapsedTime;
            set
            {
                m_ElapsedTime = math.max(0f, value);
                CalculateNormalizedTime(0f);
                UpdateTransform();
            }
        }

        [Obsolete("Use ElapsedTime instead.", false)]
        public float elapsedTime => ElapsedTime;

        public bool IsPlaying => m_Playing;

        [Obsolete("Use IsPlaying instead.", false)]
        public bool isPlaying => IsPlaying;

        private void Awake()
        {
            Restart(m_PlayOnAwake);
        }

        private void OnEnable()
        {
            RecalculateAnimationParameters();
        }

        private void OnValidate()
        {
            m_Duration = math.max(0f, m_Duration);
            m_MaxSpeed = math.max(0f, m_MaxSpeed);
            m_StartOffset = math.clamp(m_StartOffset, 0f, 1f);
            RecalculateAnimationParameters();
        }

        private bool IsValidSpline()
        {
            return m_Target != null && m_Target.Splines != null && m_Target.Splines.Count > 0 && m_Target.Splines[0] != null && m_Target.Splines[0].Count > 0;
        }

        private void RecalculateAnimationParameters()
        {
            m_SplineLength = IsValidSpline() ? m_Target.CalculateLength(0) : 0f;
            m_StartOffsetT = m_StartOffset;
            if (m_Method == Method.Time)
                CalculateMaxSpeed();
            else
                CalculateDuration();
        }

        private void CalculateDuration()
        {
            if (m_SplineLength < 0f && IsValidSpline())
                m_SplineLength = m_Target.CalculateLength(0);
            if (m_SplineLength > 0f && m_MaxSpeed > 0f)
                m_Duration = m_SplineLength / m_MaxSpeed;
        }

        private void CalculateMaxSpeed()
        {
            if (m_SplineLength < 0f && IsValidSpline())
                m_SplineLength = m_Target.CalculateLength(0);
            if (m_SplineLength > 0f && m_Duration > 0f)
                m_MaxSpeed = m_SplineLength / m_Duration;
        }

        public void Play()
        {
            if (!IsValidSpline())
                return;
            RecalculateAnimationParameters();
            m_Playing = true;
        }

        public void Pause()
        {
            m_Playing = false;
        }

        public void Restart(bool autoplay)
        {
            m_Playing = false;
            m_ElapsedTime = 0f;
            m_NormalizedTime = 0f;
            RecalculateAnimationParameters();

            if (IsValidSpline())
            {
                UpdateTransform();
                if (autoplay)
                    m_Playing = true;
            }
        }

        public void Update()
        {
            if (!m_Playing || !IsValidSpline())
                return;

            float dt = Time.deltaTime;
            bool completedNow = CalculateNormalizedTime(dt);
            UpdateTransform();

            if (completedNow)
                Completed?.Invoke();
        }

        private bool CalculateNormalizedTime(float deltaTime)
        {
            m_ElapsedTime += deltaTime;
            float duration = m_Duration;
            bool completedNow = false;

            if (duration <= 0f)
            {
                m_NormalizedTime = 1f;
                if (m_LoopMode == LoopMode.Once && m_Playing)
                {
                    m_Playing = false;
                    completedNow = true;
                }
                return completedNow;
            }

            float t = m_ElapsedTime / duration;

            switch (m_LoopMode)
            {
                case LoopMode.Once:
                    if (t >= 1f)
                    {
                        t = 1f;
                        m_ElapsedTime = duration;
                        if (m_Playing)
                        {
                            m_Playing = false;
                            completedNow = true;
                        }
                    }
                    m_NormalizedTime = ApplyEasing(t, m_EasingMode);
                    break;

                case LoopMode.Loop:
                {
                    float wrapped = t - math.floor(t);
                    m_NormalizedTime = ApplyEasing(wrapped, m_EasingMode);
                    break;
                }

                case LoopMode.LoopEaseInOnce:
                {
                    if (t < 1f)
                        m_NormalizedTime = ApplyEasing(t, m_EasingMode);
                    else
                        m_NormalizedTime = t - math.floor(t);
                    break;
                }

                case LoopMode.PingPong:
                {
                    float cycle = t - math.floor(t * 0.5f) * 2f;
                    float ping = cycle <= 1f ? cycle : 2f - cycle;
                    m_NormalizedTime = ApplyEasing(ping, m_EasingMode);
                    break;
                }
            }

            return completedNow;
        }

        private static float Repeat01(float t)
        {
            if (t >= 0f && t <= 1f)
                return t;
            return t - math.floor(t);
        }

        private static float ApplyEasing(float t, EasingMode mode)
        {
            t = math.clamp(t, 0f, 1f);
            switch (mode)
            {
                case EasingMode.EaseIn:
                    return t * t;
                case EasingMode.EaseOut:
                    return t * (2f - t);
                case EasingMode.EaseInOut:
                    return t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);
                case EasingMode.None:
                default:
                    return t;
            }
        }

        private void UpdateTransform()
        {
            if (!IsValidSpline())
                return;

            float evalT = m_NormalizedTime;
            if (m_StartOffsetT > 0f)
            {
                evalT += m_StartOffsetT;
                if (evalT > 1f)
                    evalT -= math.floor(evalT);
            }

            m_Target.Evaluate(0, evalT, out float3 position, out float3 tangent, out float3 upVector);

            Quaternion rot = transform.rotation;
            if (m_AlignmentMode != AlignmentMode.None)
            {
                float3 targetForward;
                float3 targetUp;

                switch (m_AlignmentMode)
                {
                    case AlignmentMode.SplineElement:
                        targetForward = MathUtility.SafeNormalize(tangent, new float3(0f, 0f, 1f));
                        targetUp = MathUtility.SafeNormalize(upVector, new float3(0f, 1f, 0f));
                        break;
                    case AlignmentMode.SplineObject:
                    {
                        Quaternion targetRot = m_Target.transform.rotation;
                        targetForward = targetRot * Vector3.forward;
                        targetUp = targetRot * Vector3.up;
                        break;
                    }
                    case AlignmentMode.World:
                        targetForward = new float3(0f, 0f, 1f);
                        targetUp = new float3(0f, 1f, 0f);
                        break;
                    default:
                        targetForward = new float3(0f, 0f, 1f);
                        targetUp = new float3(0f, 1f, 0f);
                        break;
                }

                float3 remappedForward = GetAxis(m_ObjectForwardAxis);
                float3 remappedUp = GetAxis(m_ObjectUpAxis);
                quaternion axisRemap = quaternion.LookRotationSafe(remappedForward, remappedUp);
                quaternion targetLook = quaternion.LookRotationSafe(targetForward, targetUp);
                rot = math.mul(targetLook, math.inverse(axisRemap));
            }

            Vector3 posVec = new Vector3(position.x, position.y, position.z);
            transform.SetPositionAndRotation(posVec, rot);

            if (Updated != null)
                Updated.Invoke(posVec, rot);
            if (onUpdated != null)
                onUpdated.Invoke(posVec, rot);
        }
    }
}
