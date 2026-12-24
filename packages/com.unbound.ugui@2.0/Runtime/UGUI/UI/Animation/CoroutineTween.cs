// Clean-room Unbound UGUI CoroutineTween (MIT License)
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace UnityEngine.UI.CoroutineTween
{
    internal interface ITweenValue
    {
        void TweenValue(float floatPercentage);
        bool ignoreTimeScale { get; }
        float duration { get; }
        bool ValidTarget();
    }

    internal struct ColorTween : ITweenValue
    {
        public enum ColorTweenMode
        {
            All,
            RGB,
            Alpha
        }

        public class ColorTweenCallback : UnityEvent<Color> { }

        private ColorTweenCallback m_Target;
        private Color m_StartColor;
        private Color m_TargetColor;
        private ColorTweenMode m_TweenMode;
        private float m_Duration;
        private bool m_IgnoreTimeScale;

        public Color startColor { get => m_StartColor; set => m_StartColor = value; }
        public Color targetColor { get => m_TargetColor; set => m_TargetColor = value; }
        public ColorTweenMode tweenMode { get => m_TweenMode; set => m_TweenMode = value; }
        public float duration { get => m_Duration; set => m_Duration = value; }
        public bool ignoreTimeScale { get => m_IgnoreTimeScale; set => m_IgnoreTimeScale = value; }

        public void TweenValue(float floatPercentage)
        {
            if (!ValidTarget())
                return;

            Color c = Color.Lerp(m_StartColor, m_TargetColor, floatPercentage);
            if (m_TweenMode == ColorTweenMode.Alpha)
            {
                c.r = m_StartColor.r;
                c.g = m_StartColor.g;
                c.b = m_StartColor.b;
            }
            else if (m_TweenMode == ColorTweenMode.RGB)
            {
                c.a = m_StartColor.a;
            }
            m_Target.Invoke(c);
        }

        public void AddOnChangedCallback(UnityAction<Color> callback)
        {
            if (m_Target == null)
                m_Target = new ColorTweenCallback();
            m_Target.AddListener(callback);
        }

        public bool GetIgnoreTimescale() => m_IgnoreTimeScale;
        public float GetDuration() => m_Duration;
        public bool ValidTarget() => m_Target != null;
    }

    internal struct FloatTween : ITweenValue
    {
        public class FloatTweenCallback : UnityEvent<float> { }

        private FloatTweenCallback m_Target;
        private float m_StartValue;
        private float m_TargetValue;
        private float m_Duration;
        private bool m_IgnoreTimeScale;

        public float startValue { get => m_StartValue; set => m_StartValue = value; }
        public float targetValue { get => m_TargetValue; set => m_TargetValue = value; }
        public float duration { get => m_Duration; set => m_Duration = value; }
        public bool ignoreTimeScale { get => m_IgnoreTimeScale; set => m_IgnoreTimeScale = value; }

        public void TweenValue(float floatPercentage)
        {
            if (!ValidTarget())
                return;
            m_Target.Invoke(Mathf.Lerp(m_StartValue, m_TargetValue, floatPercentage));
        }

        public void AddOnChangedCallback(UnityAction<float> callback)
        {
            if (m_Target == null)
                m_Target = new FloatTweenCallback();
            m_Target.AddListener(callback);
        }

        public bool GetIgnoreTimescale() => m_IgnoreTimeScale;
        public float GetDuration() => m_Duration;
        public bool ValidTarget() => m_Target != null;
    }

    internal class TweenRunner<T> where T : struct, ITweenValue
    {
        protected MonoBehaviour m_CoroutineContainer;
        protected IEnumerator m_Tween;

        private static IEnumerator Start(T tweenInfo)
        {
            if (!tweenInfo.ValidTarget())
                yield break;

            float elapsedTime = 0.0f;
            while (elapsedTime < tweenInfo.duration)
            {
                elapsedTime += tweenInfo.ignoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
                float percentage = Mathf.Clamp01(elapsedTime / tweenInfo.duration);
                tweenInfo.TweenValue(percentage);
                yield return null;
            }
            tweenInfo.TweenValue(1.0f);
        }

        public void Init(MonoBehaviour coroutineContainer)
        {
            m_CoroutineContainer = coroutineContainer;
        }

        public void StartTween(T info)
        {
            if (m_CoroutineContainer == null)
                return;
            StopTween();
            if (!m_CoroutineContainer.gameObject.activeInHierarchy)
            {
                info.TweenValue(1.0f);
                return;
            }
            m_Tween = Start(info);
            m_CoroutineContainer.StartCoroutine(m_Tween);
        }

        public void StopTween()
        {
            if (m_Tween != null)
            {
                if (m_CoroutineContainer != null)
                    m_CoroutineContainer.StopCoroutine(m_Tween);
                m_Tween = null;
            }
        }
    }
}
