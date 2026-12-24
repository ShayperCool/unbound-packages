// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections;

namespace UnityEngine.Analytics
{
    [AddComponentMenu("Analytics/Analytics Event Tracker")]
    public class AnalyticsEventTracker : MonoBehaviour
    {
        [SerializeField]
        public EventTrigger m_Trigger = new EventTrigger();

        [SerializeField]
        private StandardEventPayload m_EventPayload = new StandardEventPayload();

        private Coroutine m_TimerCoroutine;
        private bool m_Started;

        public AnalyticsEventTracker()
        {
        }

        public StandardEventPayload payload => m_EventPayload;

        public void TriggerEvent()
        {
            if (m_EventPayload == null)
                return;

            if (m_Trigger == null || m_Trigger.Test(gameObject))
                m_EventPayload.Send();
        }

        private void Awake()
        {
            if (m_Trigger != null &&
                m_Trigger.triggerType == TriggerType.Lifecycle &&
                m_Trigger.lifecycleEvent == TriggerLifecycleEvent.Awake)
            {
                TriggerEvent();
            }
        }

        private void OnEnable()
        {
            if (m_Trigger == null)
                return;

            if (m_Trigger.triggerType == TriggerType.Lifecycle &&
                m_Trigger.lifecycleEvent == TriggerLifecycleEvent.OnEnable)
            {
                TriggerEvent();
            }
            else if (m_Started &&
                     m_Trigger.triggerType == TriggerType.Timer &&
                     m_TimerCoroutine == null)
            {
                m_TimerCoroutine = StartCoroutine(TimedTriggerRoutine());
            }
        }

        private void Start()
        {
            m_Started = true;
            if (m_Trigger == null)
                return;

            if (m_Trigger.triggerType == TriggerType.Lifecycle &&
                m_Trigger.lifecycleEvent == TriggerLifecycleEvent.Start)
            {
                TriggerEvent();
            }
            else if (m_Trigger.triggerType == TriggerType.Timer && m_TimerCoroutine == null)
            {
                m_TimerCoroutine = StartCoroutine(TimedTriggerRoutine());
            }
        }

        private void OnDisable()
        {
            if (m_TimerCoroutine != null)
            {
                StopCoroutine(m_TimerCoroutine);
                m_TimerCoroutine = null;
            }

            if (m_Trigger != null &&
                m_Trigger.triggerType == TriggerType.Lifecycle &&
                m_Trigger.lifecycleEvent == TriggerLifecycleEvent.OnDisable)
            {
                TriggerEvent();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (m_Trigger == null || m_Trigger.triggerType != TriggerType.Lifecycle)
                return;

            if (paused && m_Trigger.lifecycleEvent == TriggerLifecycleEvent.OnApplicationPause)
            {
                TriggerEvent();
            }
            else if (!paused && m_Trigger.lifecycleEvent == TriggerLifecycleEvent.OnApplicationUnpause)
            {
                TriggerEvent();
            }
        }

        private void OnDestroy()
        {
            if (m_Trigger != null &&
                m_Trigger.triggerType == TriggerType.Lifecycle &&
                m_Trigger.lifecycleEvent == TriggerLifecycleEvent.OnDestroy)
            {
                TriggerEvent();
            }
        }

        private IEnumerator TimedTriggerRoutine()
        {
            if (m_Trigger == null)
                yield break;

            if (m_Trigger.initTime > 0f)
                yield return new WaitForSeconds(m_Trigger.initTime);

            m_Trigger.repetitionCount = 0;
            TriggerEvent();

            int maxReps = m_Trigger.repetitions;
            if (maxReps <= 0)
            {
                m_TimerCoroutine = null;
                yield break;
            }

            WaitForSeconds repeatWait = m_Trigger.repeatTime > 0f
                ? new WaitForSeconds(m_Trigger.repeatTime)
                : null;

            while (m_Trigger != null && m_Trigger.repetitionCount < m_Trigger.repetitions)
            {
                if (repeatWait != null)
                    yield return repeatWait;
                else
                    yield return null;

                m_Trigger.repetitionCount++;
                TriggerEvent();
            }

            m_TimerCoroutine = null;
        }
    }
}
