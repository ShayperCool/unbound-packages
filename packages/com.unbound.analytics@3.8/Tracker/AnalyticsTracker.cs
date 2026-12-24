// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Reflection;

namespace UnityEngine.Analytics
{
    [Serializable]
    internal class TrackableProperty
    {
        [Serializable]
        internal class FieldWithTarget
        {
            [SerializeField]
            private string m_ParamName;

            [SerializeField]
            private Object m_Target;

            [SerializeField]
            private string m_FieldPath;

            [SerializeField]
            private string m_TypeString;

            [SerializeField]
            private bool m_DoStatic;

            [SerializeField]
            private string m_StaticString;

            internal string paramName => m_ParamName;

            internal object GetValue()
            {
                if (m_DoStatic)
                    return m_StaticString;

                if (m_Target == null)
                    return null;

                if (string.IsNullOrEmpty(m_FieldPath))
                    return m_Target;

                object current = m_Target;
                string path = m_FieldPath;
                int start = 0;
                int length = path.Length;
                while (start < length && current != null)
                {
                    if (current is Object unityObj && unityObj == null)
                        return null;

                    int dot = path.IndexOf('.', start);
                    string segment = dot < 0
                        ? (start == 0 ? path : path.Substring(start))
                        : path.Substring(start, dot - start);

                    Type type = current.GetType();
                    PropertyInfo prop = TrackableField.FindReadableProperty(type, segment);
                    if (prop != null)
                    {
                        current = prop.GetValue(current, null);
                    }
                    else
                    {
                        FieldInfo field = FindField(type, segment);
                        if (field == null)
                            return current;
                        current = field.GetValue(current);
                    }

                    if (dot < 0)
                        break;
                    start = dot + 1;
                }

                if (current is Object finalObj && finalObj == null)
                    return null;

                return current;
            }

            private static FieldInfo FindField(Type type, string name)
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
                for (Type cur = type; cur != null; cur = cur.BaseType)
                {
                    FieldInfo f = cur.GetField(name, flags);
                    if (f != null)
                        return f;
                }
                return null;
            }
        }

        [SerializeField]
        private List<FieldWithTarget> m_Fields;

        internal List<FieldWithTarget> fields => m_Fields;
    }

    [Obsolete("Analytics Tracker is deprecated. Use Analytics Event Tracker instead!")]
    [AddComponentMenu("")]
    public class AnalyticsTracker : MonoBehaviour
    {
        internal enum Trigger
        {
            External = 0,
            Awake = 1,
            Start = 2,
            OnEnable = 3,
            OnDisable = 4,
            OnApplicationPause = 5,
            OnApplicationUnpause = 6,
            OnDestroy = 7
        }

        [SerializeField]
        private string m_EventName;

        [SerializeField]
        private TrackableProperty m_TrackableProperty = new TrackableProperty();

        [SerializeField]
        internal Trigger m_Trigger = Trigger.External;

        private readonly Dictionary<string, object> m_Dict = new Dictionary<string, object>();

        public AnalyticsTracker()
        {
        }

        public string eventName
        {
            get => m_EventName;
            set => m_EventName = value;
        }

        public void TriggerEvent()
        {
            try
            {
                BuildParameters();
                SendEvent();
            }
            finally
            {
                m_Dict.Clear();
            }
        }

        private void Awake()
        {
            if (m_Trigger == Trigger.Awake)
                TriggerEvent();
        }

        private void Start()
        {
            if (m_Trigger == Trigger.Start)
                TriggerEvent();
        }

        private void OnEnable()
        {
            if (m_Trigger == Trigger.OnEnable)
                TriggerEvent();
        }

        private void OnDisable()
        {
            if (m_Trigger == Trigger.OnDisable)
                TriggerEvent();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && m_Trigger == Trigger.OnApplicationPause)
                TriggerEvent();
            else if (!paused && m_Trigger == Trigger.OnApplicationUnpause)
                TriggerEvent();
        }

        private void OnDestroy()
        {
            try
            {
                if (m_Trigger == Trigger.OnDestroy)
                    TriggerEvent();
            }
            finally
            {
                m_Dict.Clear();
            }
        }

        private void BuildParameters()
        {
            m_Dict.Clear();
            List<TrackableProperty.FieldWithTarget> fields = m_TrackableProperty != null
                ? m_TrackableProperty.fields
                : null;
            if (fields == null)
                return;

            for (int i = 0; i < fields.Count; i++)
            {
                var field = fields[i];
                if (field == null || string.IsNullOrEmpty(field.paramName))
                    continue;
                object val = field.GetValue();
                if (val != null)
                    m_Dict[field.paramName] = val;
            }
        }

        private void SendEvent()
        {
            if (string.IsNullOrEmpty(m_EventName))
                return;
            if (m_Dict.Count == 0)
                Analytics.CustomEvent(m_EventName);
            else
                Analytics.CustomEvent(m_EventName, m_Dict);
        }
    }
}
