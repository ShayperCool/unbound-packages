// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Localization.SmartFormat.Core.Extensions;

namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [Serializable]
    public partial class DictionarySource : ISource
    {
        public DictionarySource(SmartFormatter formatter) { }

        public bool TryEvaluateSelector(ISelectorInfo selectorInfo)
        {
            object current = selectorInfo.CurrentValue;
            if (current == null)
                return false;

            string key = selectorInfo.SelectorText;
            var cmp = selectorInfo.FormatDetails?.Settings?.GetCaseSensitivityComparison() ?? StringComparison.Ordinal;

            if (current is IDictionary<string, object> genericDict)
            {
                if (genericDict.TryGetValue(key, out var val))
                {
                    selectorInfo.Result = val;
                    return true;
                }
                if (cmp == StringComparison.OrdinalIgnoreCase)
                {
                    foreach (var kv in genericDict)
                    {
                        if (string.Equals(kv.Key, key, cmp))
                        {
                            selectorInfo.Result = kv.Value;
                            return true;
                        }
                    }
                }
                return false;
            }

            if (current is IDictionary rawDict)
            {
                if (rawDict.Contains(key))
                {
                    selectorInfo.Result = rawDict[key];
                    return true;
                }
                if (cmp == StringComparison.OrdinalIgnoreCase)
                {
                    foreach (DictionaryEntry entry in rawDict)
                    {
                        if (entry.Key is string sk && string.Equals(sk, key, cmp))
                        {
                            selectorInfo.Result = entry.Value;
                            return true;
                        }
                    }
                }
            }

            return false;
        }
    }
}
