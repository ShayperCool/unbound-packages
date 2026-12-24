// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Polybrush
{
    internal static class PreviewsDatabase
    {
        private static readonly Dictionary<int, Texture2D> s_Previews = new Dictionary<int, Texture2D>();

        internal static Texture2D GetAssetPreview(Object asset)
        {
            if (asset == null)
                return Texture2D.whiteTexture;

            int id = asset.GetInstanceID();
            if (s_Previews.TryGetValue(id, out Texture2D existing) && existing != null)
                return existing;

            Texture2D loaded = MeshPreview.GetPreviewTexture(asset);
            if (loaded != null && loaded != Texture2D.whiteTexture)
                s_Previews[id] = loaded;

            return loaded ?? Texture2D.whiteTexture;
        }

        internal static void Clear()
        {
            s_Previews.Clear();
            MeshPreview.ClearCache();
        }
    }
}
