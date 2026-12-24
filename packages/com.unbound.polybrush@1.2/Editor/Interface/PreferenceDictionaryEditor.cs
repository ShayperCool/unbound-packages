// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Polybrush
{
    [CustomEditor(typeof(PreferenceDictionary))]
    internal class PreferenceDictionaryEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var dict = target as PreferenceDictionary;
            if (dict == null)
                return;

            EditorGUILayout.LabelField("Polybrush Preferences", PolyGUI.headerStyle);

            DrawSection("Booleans", dict.boolValues, (k, v) =>
            {
                bool next = EditorGUILayout.Toggle(k, v);
                if (next != v) dict.SetBool(k, next);
            });

            DrawSection("Integers", dict.intValues, (k, v) =>
            {
                int next = EditorGUILayout.IntField(k, v);
                if (next != v) dict.SetInt(k, next);
            });

            DrawSection("Floats", dict.floatValues, (k, v) =>
            {
                float next = EditorGUILayout.FloatField(k, v);
                if (!Mathf.Approximately(next, v)) dict.SetFloat(k, next);
            });

            DrawSection("Strings", dict.stringValues, (k, v) =>
            {
                string next = EditorGUILayout.TextField(k, v);
                if (next != v) dict.SetString(k, next);
            });

            DrawSection("Colors", dict.colorValues, (k, v) =>
            {
                Color next = EditorGUILayout.ColorField(k, v);
                if (next != v) dict.SetColor(k, next);
            });

            if (GUILayout.Button("Clear All"))
            {
                Undo.RecordObject(dict, "Clear PreferenceDictionary");
                dict.Clear();
            }
        }

        static void DrawSection<T>(string title, IReadOnlyDictionary<string, T> map, System.Action<string, T> drawRow)
        {
            if (map == null || map.Count == 0)
                return;

            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            var keys = new List<string>(map.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string k = keys[i];
                drawRow(k, map[k]);
            }
            EditorGUILayout.Space(4f);
        }
    }
}
