// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    public class InspectorUtility
    {
        public static GameObject CreateGameObject(string name, params Type[] types)
        {
            GameObject go = new GameObject(name, types);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            return go;
        }

        public static void RepaintGameView(UnityEngine.Object unused = null)
        {
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }

        public static string NicifyClassName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return string.Empty;
            if (name.StartsWith("Cinemachine"))
                name = name.Substring("Cinemachine".Length);
            var sb = new StringBuilder(name.Length + 8);
            for (int i = 0; i < name.Length; ++i)
            {
                char c = name[i];
                if (i > 0 && char.IsUpper(c) && !char.IsUpper(name[i - 1]))
                    sb.Append(' ');
                sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        public static AnimationCurve NormalizeCurve(AnimationCurve curve)
        {
            return RuntimeUtility.NormalizeCurve(curve, true, true);
        }

        public static void MultiPropertyOnLine(
            Rect rect, GUIContent label, SerializedProperty[] props, GUIContent[] subLabels)
        {
            if (props == null || props.Length == 0)
                return;

            int oldIndent = EditorGUI.indentLevel;
            if (label != null && label != GUIContent.none)
                rect = EditorGUI.PrefixLabel(rect, label);

            EditorGUI.indentLevel = 0;
            float spacing = 4f;
            float width = (rect.width - spacing * (props.Length - 1)) / props.Length;
            float oldLabelWidth = EditorGUIUtility.labelWidth;

            for (int i = 0; i < props.Length; ++i)
            {
                Rect r = new Rect(rect.x + i * (width + spacing), rect.y, width, rect.height);
                GUIContent sub = (subLabels != null && i < subLabels.Length && subLabels[i] != null)
                    ? subLabels[i]
                    : GUIContent.none;
                EditorGUIUtility.labelWidth = sub == GUIContent.none ? 0f : Mathf.Min(width * 0.45f, GUI.skin.label.CalcSize(sub).x + 4f);
                if (props[i] != null)
                    EditorGUI.PropertyField(r, props[i], sub);
            }

            EditorGUIUtility.labelWidth = oldLabelWidth;
            EditorGUI.indentLevel = oldIndent;
        }

        public static void AddAssetsFromPackageSubDirectory(Type type, List<ScriptableObject> assets, string path)
        {
            if (type == null || assets == null || string.IsNullOrEmpty(path))
                return;

            string root = ScriptableObjectUtility.CinemachineRealativeInstallPath;
            string searchDir = Path.Combine(root, path).Replace('\\', '/');
            string[] guids = AssetDatabase.FindAssets("t:" + type.Name, new[] { searchDir });
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                ScriptableObject obj = AssetDatabase.LoadAssetAtPath(assetPath, type) as ScriptableObject;
                if (obj != null && !assets.Contains(obj))
                    assets.Add(obj);
            }
        }
    }
}
