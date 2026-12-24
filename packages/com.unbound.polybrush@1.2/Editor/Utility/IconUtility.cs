// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Polybrush
{
    internal static class IconUtility
    {
        const string k_UnboundIconsRoot = "Packages/com.unbound.polybrush/Content/Icons/";
        const string k_CompatIconsRoot = "Packages/com.unity.polybrush/Content/Icons/";

        private static readonly Dictionary<string, Texture2D> s_IconCache = new Dictionary<string, Texture2D>();

        internal static Texture2D GetIcon(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
                return null;

            string key = relativePath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)
                ? relativePath
                : relativePath + ".png";

            if (s_IconCache.TryGetValue(key, out Texture2D cached) && cached != null)
                return cached;

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(k_UnboundIconsRoot + key);
            if (tex == null)
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(k_CompatIconsRoot + key);

            if (tex != null)
                s_IconCache[key] = tex;

            return tex;
        }

        internal static void ClearCache()
        {
            s_IconCache.Clear();
        }
    }
}
