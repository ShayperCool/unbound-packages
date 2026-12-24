using System.Collections.Generic;

namespace UnityEditor.Build.Pipeline.Utilities
{
    internal static class ExtensionMethods
    {
        public static void GetOrAdd<TKey, TValue>(this Dictionary<TKey, TValue> dict, TKey key, out TValue value)
            where TValue : new()
        {
            if (!dict.TryGetValue(key, out value))
            {
                value = new TValue();
                dict[key] = value;
            }
        }
    }
}
