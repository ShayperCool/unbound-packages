#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using UnityEditor.AddressableAssets.Build.AnalyzeRules;

namespace UnityEditor.AddressableAssets.Build
{
    [Serializable]
    public static partial class AnalyzeSystem
    {
        private static readonly List<AnalyzeRule> s_Rules = new List<AnalyzeRule>();

        public static void RegisterNewRule<TRule>() where TRule : AnalyzeRule, new()
        {
            for (int i = 0; i < s_Rules.Count; i++)
            {
                if (s_Rules[i].GetType() == typeof(TRule))
                    return;
            }
            s_Rules.Add(new TRule());
        }

        public static void SerializeData(string path) { }
        public static void DeserializeData(string path) { }
    }
}
