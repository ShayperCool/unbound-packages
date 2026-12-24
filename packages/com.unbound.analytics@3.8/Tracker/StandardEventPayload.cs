// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;

namespace UnityEngine.Analytics
{
    [Serializable]
    public class StandardEventPayload
    {
        private const int k_MaxCacheEntries = 256;

        private static readonly ConcurrentDictionary<Type, string> s_TypeSendNameCache =
            new ConcurrentDictionary<Type, string>();

        private static readonly ConcurrentDictionary<string, string> s_NameSendNameCache =
            new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        [ThreadStatic]
        private static Dictionary<string, object> t_ScratchParams;

        [ThreadStatic]
        private static bool t_ScratchInUse;

        [SerializeField]
        private bool m_IsEventExpanded;

        [SerializeField]
        private string m_StandardEventType = "CustomEvent";

        [SerializeField]
        private AnalyticsEventParamListContainer m_Parameters = new AnalyticsEventParamListContainer();

        [SerializeField]
        private string m_Name = string.Empty;

        [NonSerialized]
        public Type standardEventType;

        public StandardEventPayload()
        {
        }

        public string name
        {
            get => m_Name;
            set => m_Name = value;
        }

        public AnalyticsEventParamListContainer parameters => m_Parameters;

        public virtual AnalyticsResult Send()
        {
            string sendName = ResolveEventSendName();
            if (string.IsNullOrEmpty(sendName))
            {
                throw new Exception(
                    "Analytics Event Tracker failed to send the CustomEvent. The event Name field cannot be empty.");
            }

            List<AnalyticsEventParam> list = m_Parameters != null ? m_Parameters.parameters : null;
            if (list == null || list.Count == 0)
                return AnalyticsEvent.Custom(sendName, null);

            bool usingScratch = false;
            Dictionary<string, object> dict = null;
            try
            {
                int count = list.Count;
                for (int i = 0; i < count; i++)
                {
                    AnalyticsEventParam param = list[i];
                    if (param == null || string.IsNullOrEmpty(param.name))
                        continue;
                    if (param.valueProperty != null && param.valueProperty.propertyType == ValueProperty.PropertyType.Disabled)
                        continue;

                    object val = param.value;
                    if (val == null)
                        continue;

                    if (dict == null)
                        dict = AcquireScratch(count, out usingScratch);

                    dict[param.name] = val;
                }

                return AnalyticsEvent.Custom(sendName, dict);
            }
            finally
            {
                if (usingScratch && dict != null)
                {
                    dict.Clear();
                    t_ScratchInUse = false;
                }
            }
        }

        private static Dictionary<string, object> AcquireScratch(int capacity, out bool usingScratch)
        {
            if (!t_ScratchInUse)
            {
                var dict = t_ScratchParams;
                if (dict == null)
                {
                    dict = new Dictionary<string, object>(capacity < 8 ? 8 : capacity);
                    t_ScratchParams = dict;
                }
                else
                {
                    dict.Clear();
                }
                t_ScratchInUse = true;
                usingScratch = true;
                return dict;
            }

            usingScratch = false;
            return new Dictionary<string, object>(capacity);
        }

        private string ResolveEventSendName()
        {
            if (standardEventType != null && standardEventType != typeof(CustomEvent))
            {
                string cachedByType = GetCachedSendName(standardEventType);
                if (!string.IsNullOrEmpty(cachedByType))
                    return cachedByType;
            }

            if (!string.IsNullOrEmpty(m_StandardEventType) &&
                !string.Equals(m_StandardEventType, "CustomEvent", StringComparison.Ordinal) &&
                !string.Equals(m_StandardEventType, typeof(CustomEvent).FullName, StringComparison.Ordinal))
            {
                string cachedByName = GetCachedSendName(m_StandardEventType);
                if (!string.IsNullOrEmpty(cachedByName))
                    return cachedByName;
            }

            return m_Name;
        }

        private static string GetCachedSendName(Type eventType)
        {
            if (s_TypeSendNameCache.TryGetValue(eventType, out string sendName))
                return sendName;

            var attr = eventType.GetCustomAttribute<StandardEventName>();
            sendName = attr != null ? (attr.sendName ?? string.Empty) : string.Empty;

            if (s_TypeSendNameCache.Count < k_MaxCacheEntries)
                s_TypeSendNameCache.TryAdd(eventType, sendName);

            return sendName;
        }

        private static string GetCachedSendName(string typeName)
        {
            if (s_NameSendNameCache.TryGetValue(typeName, out string sendName))
                return sendName;

            Type resolved = ResolveStandardEventType(typeName);
            sendName = (resolved != null && resolved != typeof(CustomEvent))
                ? GetCachedSendName(resolved)
                : string.Empty;

            if (resolved != null && s_NameSendNameCache.Count < k_MaxCacheEntries)
                s_NameSendNameCache.TryAdd(typeName, sendName);

            return sendName;
        }

        private static Type ResolveStandardEventType(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
                return null;

            Type direct = Type.GetType(typeName, false);
            if (direct != null)
                return direct;

            string bareName = typeName;
            int comma = bareName.IndexOf(',');
            if (comma > 0)
                bareName = bareName.Substring(0, comma).Trim();

            Assembly asm = typeof(AnalyticsEvent).Assembly;
            Type t = asm.GetType(bareName, false);
            if (t != null)
                return t;

            return asm.GetType("UnityEngine.Analytics." + bareName, false);
        }
    }
}
