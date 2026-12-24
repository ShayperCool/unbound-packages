// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEditor;
using UnityEngine;

namespace AssetBundleBrowser
{
    /// <summary>
    /// Right-pane Inspector host rendering a loaded <see cref="AssetBundle"/> via
    /// <see cref="Editor.CreateEditor(UnityEngine.Object)"/> with explicit destruction on clear/replace.
    /// </summary>
    internal sealed class SingleBundleInspector
    {
        private readonly AssetBundleInspectTab m_Tab;
        private AssetBundleRecord m_Record;
        private Editor m_Editor;
        private Vector2 m_ScrollPosition;

        internal SingleBundleInspector(AssetBundleInspectTab tab)
        {
            m_Tab = tab;
        }

        internal void SetBundle(AssetBundleRecord record)
        {
            DestroyCurrentEditor();
            m_Record = record;

            if (m_Record != null && m_Record.bundle != null)
            {
                AssetBundleEditor.RegisterFileSize(m_Record.bundle, m_Record.fileSize);
                m_Editor = Editor.CreateEditor(m_Record.bundle);
            }
        }

        internal void Clear()
        {
            DestroyCurrentEditor();
            m_Record = null;
        }

        private void DestroyCurrentEditor()
        {
            if (m_Record != null && m_Record.bundle != null)
            {
                AssetBundleEditor.UnregisterFileSize(m_Record.bundle);
            }

            if (m_Editor != null)
            {
                UnityEngine.Object.DestroyImmediate(m_Editor);
                m_Editor = null;
            }
        }

        internal void OnGUI(Rect pos)
        {
            GUILayout.BeginArea(pos);
            m_ScrollPosition = EditorGUILayout.BeginScrollView(m_ScrollPosition);

            if (m_Record == null)
            {
                EditorGUILayout.LabelField("Select a built AssetBundle to inspect.", EditorStyles.miniLabel);
            }
            else if (m_Record.bundle == null)
            {
                EditorGUILayout.HelpBox("Invalid bundle selected: " + m_Record.path, MessageType.Warning);
                if (!string.IsNullOrEmpty(m_Record.folder))
                {
                    if (GUILayout.Button("Ignore file", GUILayout.Width(120f)))
                    {
                        m_Tab.IgnoreFileInFolder(m_Record.folder, m_Record.path);
                    }
                }
            }
            else if (m_Editor != null)
            {
                m_Editor.OnInspectorGUI();
            }

            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }

    /// <summary>
    /// Custom read-only Unity Inspector for <see cref="AssetBundle"/> objects.
    /// </summary>
    [CustomEditor(typeof(AssetBundle))]
    internal class AssetBundleEditor : Editor
    {
        private static readonly System.Collections.Generic.Dictionary<int, long> s_FileSizeByInstanceId =
            new System.Collections.Generic.Dictionary<int, long>();

        private bool m_PathFoldout = true;
        private bool m_AdvancedFoldout;

        internal static void RegisterFileSize(AssetBundle bundle, long size)
        {
            if (bundle != null && size >= 0L)
            {
                s_FileSizeByInstanceId[bundle.GetInstanceID()] = size;
            }
        }

        internal static void UnregisterFileSize(AssetBundle bundle)
        {
            if (bundle != null)
            {
                s_FileSizeByInstanceId.Remove(bundle.GetInstanceID());
            }
        }

        public override void OnInspectorGUI()
        {
            var bundle = target as AssetBundle;
            if (bundle == null)
            {
                return;
            }

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.LabelField("Name: " + bundle.name);

                string sizeText = "Size: unknown";
                if (s_FileSizeByInstanceId.TryGetValue(bundle.GetInstanceID(), out long size) && size >= 0L)
                {
                    sizeText = "Size: " + EditorUtility.FormatBytes(size);
                }
                EditorGUILayout.LabelField(sizeText);
            }

            m_PathFoldout = EditorGUILayout.Foldout(m_PathFoldout, "Source Asset Paths", true);
            if (m_PathFoldout)
            {
                EditorGUI.indentLevel++;
                using (new EditorGUI.DisabledScope(true))
                {
                    string[] paths = bundle.GetAllAssetNames();
                    if (paths != null && paths.Length > 0)
                    {
                        for (int i = 0; i < paths.Length; i++)
                        {
                            EditorGUILayout.LabelField(paths[i]);
                        }
                    }
                    else
                    {
                        string[] scenes = bundle.GetAllScenePaths();
                        if (scenes != null && scenes.Length > 0)
                        {
                            for (int i = 0; i < scenes.Length; i++)
                            {
                                EditorGUILayout.LabelField(scenes[i]);
                            }
                        }
                        else
                        {
                            EditorGUILayout.LabelField("(none)");
                        }
                    }
                }
                EditorGUI.indentLevel--;
            }

            m_AdvancedFoldout = EditorGUILayout.Foldout(m_AdvancedFoldout, "Advanced Data", true);
            if (m_AdvancedFoldout)
            {
                EditorGUI.indentLevel++;
                base.OnInspectorGUI();
                EditorGUI.indentLevel--;
            }
        }
    }
}
