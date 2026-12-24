// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Polybrush
{
    [CustomEditor(typeof(ColorPalette))]
    internal class ColorPaletteEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var palette = target as ColorPalette;
            if (palette == null)
                return;

            if (palette.colors == null)
                palette.colors = new List<Color>();

            EditorGUI.BeginChangeCheck();
            palette.current = EditorGUILayout.ColorField("Current Color", palette.current);
            if (EditorGUI.EndChangeCheck())
                EditorUtility.SetDirty(palette);

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("Swatches", EditorStyles.boldLabel);

            Texture2D trashIcon = IconUtility.GetIcon("PaintVertexColors/Trashcan");
            for (int i = 0; i < palette.colors.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUI.BeginChangeCheck();
                Color c = EditorGUILayout.ColorField($"Swatch {i + 1}", palette.colors[i]);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(palette, "Modify Palette Color");
                    palette.colors[i] = c;
                    EditorUtility.SetDirty(palette);
                }

                if (PolyGUILayout.IconButton(trashIcon, "-", "Delete swatch", 24f, 18f))
                {
                    Undo.RecordObject(palette, "Remove Palette Color");
                    palette.RemoveColorAt(i);
                    EditorUtility.SetDirty(palette);
                    EditorGUILayout.EndHorizontal();
                    break;
                }
                EditorGUILayout.EndHorizontal();
            }

            Texture2D addIcon = IconUtility.GetIcon("PaintVertexColors/Addcolor");
            if (PolyGUILayout.IconButton(addIcon, "+", "Add current color to palette", 40f, 22f))
            {
                Undo.RecordObject(palette, "Add Palette Color");
                palette.AddColor(palette.current);
                EditorUtility.SetDirty(palette);
            }
        }
    }
}
