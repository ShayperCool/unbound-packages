// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Polybrush
{
    public class MeshPreview
    {
        private static readonly Dictionary<int, Texture2D> s_PreviewCache = new Dictionary<int, Texture2D>();

        internal MeshPreview()
        {
        }

        internal static Texture2D GetPreviewTexture(Object asset)
        {
            if (asset == null)
                return Texture2D.whiteTexture;

            int id = asset.GetInstanceID();
            if (s_PreviewCache.TryGetValue(id, out Texture2D cached) && cached != null)
                return cached;

            Texture2D preview = AssetPreview.GetAssetPreview(asset);
            if (preview != null)
            {
                s_PreviewCache[id] = preview;
                return preview;
            }

            Texture2D mini = AssetPreview.GetMiniThumbnail(asset);
            return mini != null ? mini : Texture2D.whiteTexture;
        }

        internal static void ClearCache()
        {
            s_PreviewCache.Clear();
        }
    }
}
