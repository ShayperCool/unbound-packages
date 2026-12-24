// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEditor.Polybrush
{
    internal static class PrefabLoadoutEditor
    {
        internal static void DrawGUI(PrefabLoadout loadout)
        {
            if (loadout == null)
                return;

            EditorGUILayout.LabelField("Active Prefab Loadout", EditorStyles.boldLabel);
            if (loadout.infos == null || loadout.infos.Count == 0)
            {
                EditorGUILayout.HelpBox("No prefabs are currently active in the brush loadout.", MessageType.Info);
                return;
            }

            Texture2D deleteIcon = IconUtility.GetIcon("PaintPrefabs/Delete");
            for (int i = 0; i < loadout.infos.Count; i++)
            {
                var info = loadout.infos[i];
                if (info == null)
                    continue;

                EditorGUILayout.BeginHorizontal();
                Texture2D preview = PreviewsDatabase.GetAssetPreview(info.prefab);
                GUILayout.Box(preview, GUILayout.Width(28f), GUILayout.Height(28f));
                EditorGUILayout.LabelField(info.prefab != null ? info.prefab.name : "(Missing Prefab)");
                if (PolyGUILayout.IconButton(deleteIcon, "X", "Remove from loadout", 22f, 20f))
                {
                    loadout.infos.RemoveAt(i);
                    EditorGUILayout.EndHorizontal();
                    break;
                }
                EditorGUILayout.EndHorizontal();
            }
        }
    }
}
