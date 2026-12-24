// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Polybrush
{
    [CustomEditor(typeof(PrefabPalette))]
    public class PrefabPaletteEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var palette = target as PrefabPalette;
            if (palette == null)
                return;

            if (palette.prefabs == null)
                palette.prefabs = new List<PrefabAndSettings>();

            EditorGUILayout.LabelField("Prefab Palette", PolyGUI.headerStyle);

            for (int i = 0; i < palette.prefabs.Count; i++)
            {
                var entry = palette.prefabs[i];
                if (entry == null)
                    continue;

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();

                EditorGUI.BeginChangeCheck();
                entry.gameObject = (GameObject)EditorGUILayout.ObjectField(
                    string.IsNullOrEmpty(entry.name) ? $"Prefab {i}" : entry.name,
                    entry.gameObject,
                    typeof(GameObject),
                    false);
                if (EditorGUI.EndChangeCheck())
                {
                    if (entry.gameObject != null && string.IsNullOrEmpty(entry.name))
                        entry.name = entry.gameObject.name;
                    EditorUtility.SetDirty(palette);
                }

                using (new EditorGUI.DisabledScope(i == 0))
                {
                    if (GUILayout.Button("▲", GUILayout.Width(24f)))
                    {
                        Undo.RecordObject(palette, "Reorder Prefab Palette");
                        var tmp = palette.prefabs[i - 1];
                        palette.prefabs[i - 1] = entry;
                        palette.prefabs[i] = tmp;
                        EditorUtility.SetDirty(palette);
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndVertical();
                        break;
                    }
                }

                using (new EditorGUI.DisabledScope(i == palette.prefabs.Count - 1))
                {
                    if (GUILayout.Button("▼", GUILayout.Width(24f)))
                    {
                        Undo.RecordObject(palette, "Reorder Prefab Palette");
                        var tmp = palette.prefabs[i + 1];
                        palette.prefabs[i + 1] = entry;
                        palette.prefabs[i] = tmp;
                        EditorUtility.SetDirty(palette);
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndVertical();
                        break;
                    }
                }

                Texture2D deleteIcon = IconUtility.GetIcon("PaintPrefabs/Delete");
                if (PolyGUILayout.IconButton(deleteIcon, "X", "Remove prefab from palette", 24f, 18f))
                {
                    Undo.RecordObject(palette, "Remove Prefab From Palette");
                    palette.prefabs.RemoveAt(i);
                    EditorUtility.SetDirty(palette);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }

                EditorGUILayout.EndHorizontal();

                if (entry.settings != null)
                {
                    EditorGUI.BeginChangeCheck();
                    entry.settings.strength = EditorGUILayout.Slider("Weight", entry.settings.strength, 0f, 1f);
                    entry.settings.useUniformScale = EditorGUILayout.Toggle("Uniform Scale", entry.settings.useUniformScale);
                    if (entry.settings.useUniformScale)
                        entry.settings.uniformScale = EditorGUILayout.Vector2Field("Scale Min/Max", entry.settings.uniformScale);
                    if (EditorGUI.EndChangeCheck())
                        EditorUtility.SetDirty(palette);
                }

                EditorGUILayout.EndVertical();
            }

            if (GUILayout.Button("Add Prefab Slot"))
            {
                Undo.RecordObject(palette, "Add Prefab Slot");
                palette.prefabs.Add(new PrefabAndSettings());
                EditorUtility.SetDirty(palette);
            }
        }
    }
}
