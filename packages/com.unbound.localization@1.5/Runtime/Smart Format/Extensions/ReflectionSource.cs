// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Concurrent;
using System.Reflection;
using UnityEngine.Localization.SmartFormat.Core.Extensions;

namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [Serializable]
    public partial class ReflectionSource : ISource
    {
        private static readonly ConcurrentDictionary<(Type type, string name, bool ignoreCase), MemberInfo> s_MemberCache =
            new ConcurrentDictionary<(Type, string, bool), MemberInfo>();

        public ReflectionSource(SmartFormatter formatter) { }

        public bool TryEvaluateSelector(ISelectorInfo selectorInfo)
        {
            object current = selectorInfo.CurrentValue;
            if (current == null)
                return false;

            string name = selectorInfo.SelectorText;
            if (string.IsNullOrEmpty(name))
                return false;

            bool ignoreCase = selectorInfo.FormatDetails?.Settings?.CaseSensitivity == Core.Settings.CaseSensitivityType.CaseInsensitive;
            var type = current.GetType();
            var cacheKey = (type, name, ignoreCase);

            if (!s_MemberCache.TryGetValue(cacheKey, out var member))
            {
                var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
                if (ignoreCase)
                    flags |= BindingFlags.IgnoreCase;

                member = (MemberInfo)type.GetProperty(name, flags)
                    ?? (MemberInfo)type.GetField(name, flags)
                    ?? type.GetMethod(name, flags, null, Type.EmptyTypes, null);

                s_MemberCache[cacheKey] = member;
            }

            if (member == null)
                return false;

            if (member is PropertyInfo prop && prop.GetIndexParameters().Length == 0)
            {
                selectorInfo.Result = prop.GetValue(current);
                return true;
            }
            if (member is FieldInfo field)
            {
                selectorInfo.Result = field.GetValue(current);
                return true;
            }
            if (member is MethodInfo method && method.ReturnType != typeof(void))
            {
                selectorInfo.Result = method.Invoke(current, null);
                return true;
            }

            return false;
        }
    }
}
