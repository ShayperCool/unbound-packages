// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Polybrush
{
    public class PostProcessPrefabs : AssetPostprocessor
    {
        internal static event Action<string[]> onPrefabsDeleted;

        static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (deletedAssets == null || deletedAssets.Length == 0)
                return;

            bool anyPrefabDeleted = false;
            for (int i = 0; i < deletedAssets.Length; i++)
            {
                if (deletedAssets[i] != null && deletedAssets[i].EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    anyPrefabDeleted = true;
                    break;
                }
            }

            if (!anyPrefabDeleted)
                return;

            List<PrefabPalette> palettes = PolyEditorUtility.FindAssetsOfType<PrefabPalette>();
            for (int i = 0; i < palettes.Count; i++)
            {
                var palette = palettes[i];
                if (palette == null)
                    continue;

                if (palette.RemoveNullEntries() > 0)
                    EditorUtility.SetDirty(palette);
            }

            onPrefabsDeleted?.Invoke(deletedAssets);
        }
    }
}
