// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;

namespace UnityEngine.Analytics
{
    [Serializable]
    public class TriggerListContainer
    {
        [SerializeField]
        private List<TriggerRule> m_Rules = new List<TriggerRule>();

        public TriggerListContainer()
        {
        }

        internal List<TriggerRule> RawRules => m_Rules;

        internal List<TriggerRule> EnsureRules()
        {
            if (m_Rules == null)
                m_Rules = new List<TriggerRule>();
            return m_Rules;
        }
    }

    [Serializable]
    public class EventTrigger
    {
        [SerializeField]
        private bool m_IsTriggerExpanded;

        [SerializeField]
        private TriggerType m_Type = TriggerType.Lifecycle;

        [SerializeField]
        private TriggerLifecycleEvent m_LifecycleEvent = TriggerLifecycleEvent.None;

        [SerializeField]
        private bool m_ApplyRules;

        [SerializeField]
        private TriggerListContainer m_Rules = new TriggerListContainer();

        [SerializeField]
        private TriggerBool m_TriggerBool = TriggerBool.All;

        [SerializeField]
        private float m_InitTime = 5f;

        [SerializeField]
        private float m_RepeatTime = 5f;

        [SerializeField]
        private int m_Repetitions;

        public int repetitionCount;

        public EventTrigger()
        {
        }

        public TriggerType triggerType => m_Type;

        public TriggerLifecycleEvent lifecycleEvent => m_LifecycleEvent;

        public float initTime
        {
            get => m_InitTime;
            set => m_InitTime = value;
        }

        public float repeatTime
        {
            get => m_RepeatTime;
            set => m_RepeatTime = value;
        }

        public int repetitions
        {
            get => m_Repetitions;
            set => m_Repetitions = value;
        }

        public void AddRule()
        {
            if (m_Rules == null)
                m_Rules = new TriggerListContainer();
            m_Rules.EnsureRules().Add(new TriggerRule());
        }

        public void RemoveRule(int index)
        {
            if (m_Rules == null)
                return;
            var rules = m_Rules.RawRules;
            if (rules != null && index >= 0 && index < rules.Count)
                rules.RemoveAt(index);
        }

        public bool Test(GameObject gameObject = null)
        {
            if (!m_ApplyRules)
                return true;

            if (m_Rules == null)
                return true;

            List<TriggerRule> rules = m_Rules.RawRules;
            if (rules == null || rules.Count == 0)
                return true;

            int count = rules.Count;
            switch (m_TriggerBool)
            {
                case TriggerBool.All:
                    for (int i = 0; i < count; i++)
                    {
                        TriggerRule rule = rules[i];
                        if (rule == null || !rule.Test())
                            return false;
                    }
                    return true;

                case TriggerBool.Any:
                    for (int i = 0; i < count; i++)
                    {
                        TriggerRule rule = rules[i];
                        if (rule != null && rule.Test())
                            return true;
                    }
                    return false;

                case TriggerBool.None:
                    for (int i = 0; i < count; i++)
                    {
                        TriggerRule rule = rules[i];
                        if (rule != null && rule.Test())
                            return false;
                    }
                    return true;

                default:
                    return false;
            }
        }
    }
}
