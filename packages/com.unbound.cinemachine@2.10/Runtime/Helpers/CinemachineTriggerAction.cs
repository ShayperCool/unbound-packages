// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [SaveDuringPlay]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineTriggerAction.html")]
    public class CinemachineTriggerAction : MonoBehaviour
    {
        [Serializable]
        public struct ActionSettings
        {
            public enum Mode
            {
                Custom = 0,
                PriorityBoost = 1,
                Activate = 2,
                Deactivate = 3,
                Enable = 4,
                Disable = 5,
                Play = 6,
                Stop = 7
            }

            public enum TimeMode
            {
                FromStart = 0,
                FromEnd = 1,
                BeforeNow = 2,
                AfterNow = 3
            }

            [Serializable]
            public class TriggerEvent : UnityEvent
            {
            }

            [Tooltip("What action to take")]
            public Mode m_Action;

            [Tooltip("The target object on which to operate. If null, then the current behaviour/GameObject will be used")]
            public UnityEngine.Object m_Target;

            [Tooltip("If PriorityBoost, this amount will be added to the virtual camera's priority")]
            public int m_BoostAmount;

            [Tooltip("If playing a timeline, start at this time")]
            public float m_StartTime;

            [Tooltip("How to interpret the start time")]
            public TimeMode m_Mode;

            [Tooltip("This event will be invoked")]
            public TriggerEvent m_Event;

            public ActionSettings(Mode action)
            {
                m_Action = action;
                m_Target = null;
                m_BoostAmount = 0;
                m_StartTime = 0f;
                m_Mode = TimeMode.FromStart;
                m_Event = new TriggerEvent();
            }

            public void Invoke()
            {
                UnityEngine.Object currentTarget = m_Target;
                if (currentTarget != null)
                {
                    GameObject targetGameObject = currentTarget as GameObject;
                    Behaviour targetBehaviour = currentTarget as Behaviour;
                    if (targetBehaviour != null)
                        targetGameObject = targetBehaviour.gameObject;

                    switch (m_Action)
                    {
                        case Mode.PriorityBoost:
                        {
                            CinemachineVirtualCameraBase vcam = targetGameObject != null
                                ? targetGameObject.GetComponent<CinemachineVirtualCameraBase>()
                                : null;
                            if (vcam != null)
                            {
                                vcam.Priority += m_BoostAmount;
                                vcam.MoveToTopOfPrioritySubqueue();
                            }
                            break;
                        }
                        case Mode.Activate:
                            if (targetGameObject != null)
                            {
                                targetGameObject.SetActive(true);
                                var vcam = targetGameObject.GetComponent<CinemachineVirtualCameraBase>();
                                if (vcam != null)
                                    vcam.MoveToTopOfPrioritySubqueue();
                            }
                            break;
                        case Mode.Deactivate:
                            if (targetGameObject != null)
                                targetGameObject.SetActive(false);
                            break;
                        case Mode.Enable:
                            if (targetBehaviour != null)
                                targetBehaviour.enabled = true;
                            break;
                        case Mode.Disable:
                            if (targetBehaviour != null)
                                targetBehaviour.enabled = false;
                            break;
                        case Mode.Play:
                        {
                            PlayableDirector director = targetGameObject != null
                                ? targetGameObject.GetComponent<PlayableDirector>()
                                : null;
                            if (director != null)
                            {
                                double startTime = 0.0;
                                double duration = director.duration;
                                double current = director.time;
                                switch (m_Mode)
                                {
                                    case TimeMode.FromStart: startTime += m_StartTime; break;
                                    case TimeMode.FromEnd: startTime = duration - m_StartTime; break;
                                    case TimeMode.BeforeNow: startTime = current - m_StartTime; break;
                                    case TimeMode.AfterNow: startTime = current + m_StartTime; break;
                                }
                                director.time = startTime;
                                director.Play();
                            }
                            else
                            {
#if CINEMACHINE_UNITY_ANIMATION
                                Animation anim = targetGameObject != null ? targetGameObject.GetComponent<Animation>() : null;
                                if (anim != null)
                                    anim.Play();
#endif
                            }
                            break;
                        }
                        case Mode.Stop:
                        {
                            PlayableDirector director = targetGameObject != null
                                ? targetGameObject.GetComponent<PlayableDirector>()
                                : null;
                            if (director != null)
                                director.Stop();
                            else
                            {
#if CINEMACHINE_UNITY_ANIMATION
                                Animation anim = targetGameObject != null ? targetGameObject.GetComponent<Animation>() : null;
                                if (anim != null)
                                    anim.Stop();
#endif
                            }
                            break;
                        }
                    }
                }
                if (m_Event != null)
                    m_Event.Invoke();
            }
        }

        [Header("Trigger Object Filter")]
        [Tooltip("Only triggers generated by objects on these layers will be considered")]
        public LayerMask m_LayerMask = 1;

        [TagField]
        [Tooltip("If set, only triggers generated by objects with this tag will be considered")]
        public string m_WithTag = string.Empty;

        [TagField]
        [Tooltip("Triggers generated by objects with this tag will be ignored")]
        public string m_WithoutTag = string.Empty;

        [NoSaveDuringPlay]
        [Tooltip("Skip this many trigger entries before taking action")]
        public int m_SkipFirst;

        [Tooltip("Repeat the action for all subsequent trigger entries")]
        public bool m_Repeating = true;

        public ActionSettings m_OnObjectEnter = new ActionSettings(ActionSettings.Mode.Custom);
        public ActionSettings m_OnObjectExit = new ActionSettings(ActionSettings.Mode.Custom);

        private readonly HashSet<GameObject> m_ActiveTriggerObjects = new HashSet<GameObject>();

        private bool Filter(GameObject other)
        {
            if (!enabled)
                return false;
            if (((1 << other.layer) & m_LayerMask) == 0)
                return false;
            if (m_WithTag.Length != 0 && !other.CompareTag(m_WithTag))
                return false;
            if (m_WithoutTag.Length != 0 && other.CompareTag(m_WithoutTag))
                return false;
            return true;
        }

        private void InternalDoTriggerEnter(GameObject other)
        {
            if (!Filter(other))
                return;
            --m_SkipFirst;
            if (m_SkipFirst > -1)
                return;
            if (!m_Repeating && m_SkipFirst != -1)
                return;
            m_ActiveTriggerObjects.Add(other);
            m_OnObjectEnter.Invoke();
        }

        private void InternalDoTriggerExit(GameObject other)
        {
            if (!m_ActiveTriggerObjects.Contains(other))
                return;
            m_ActiveTriggerObjects.Remove(other);
            if (enabled)
                m_OnObjectExit.Invoke();
        }

        private void OnEnable()
        {
        }

#if CINEMACHINE_PHYSICS
        private void OnTriggerEnter(Collider other) => InternalDoTriggerEnter(other.gameObject);
        private void OnTriggerExit(Collider other) => InternalDoTriggerExit(other.gameObject);
        private void OnCollisionEnter(Collision other) => InternalDoTriggerEnter(other.gameObject);
        private void OnCollisionExit(Collision other) => InternalDoTriggerExit(other.gameObject);
#endif

#if CINEMACHINE_PHYSICS_2D
        private void OnTriggerEnter2D(Collider2D other) => InternalDoTriggerEnter(other.gameObject);
        private void OnTriggerExit2D(Collider2D other) => InternalDoTriggerExit(other.gameObject);
        private void OnCollisionEnter2D(Collision2D other) => InternalDoTriggerEnter(other.gameObject);
        private void OnCollisionExit2D(Collision2D other) => InternalDoTriggerExit(other.gameObject);
#endif
    }
}
