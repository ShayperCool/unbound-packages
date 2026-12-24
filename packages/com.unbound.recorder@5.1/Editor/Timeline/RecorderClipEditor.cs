// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEditor.Recorder.Timeline
{
    [CustomEditor(typeof(RecorderClip))]
    internal class RecorderClipEditor : Editor
    {
        private RecorderSelector m_Selector;
        private Editor m_SettingsEditor;

        private void OnEnable()
        {
            m_Selector = new RecorderSelector();
        }

        private void OnDisable()
        {
            DestroySettingsEditor();
        }

        public override void OnInspectorGUI()
        {
            var clip = target as RecorderClip;
            if (clip == null)
                return;

            Type currentType = clip.settings != null ? clip.settings.GetType() : null;
            Type nextType = m_Selector.OnGui(currentType);

            if (nextType != null && nextType != currentType)
            {
                DestroySettingsEditor();
                var created = RecordersInventory.CreateDefaultRecorderSettings(nextType);
                if (created != null)
                {
                    string assetPath = AssetDatabase.GetAssetPath(clip);
                    if (!string.IsNullOrEmpty(assetPath))
                        AssetDatabase.AddObjectToAsset(created, clip);
                    clip.settings = created;
                    EditorUtility.SetDirty(clip);
                }
            }

            if (clip.settings != null)
            {
                if (m_SettingsEditor == null || m_SettingsEditor.target != clip.settings)
                {
                    DestroySettingsEditor();
                    m_SettingsEditor = CreateEditor(clip.settings);
                }

                if (m_SettingsEditor != null)
                    m_SettingsEditor.OnInspectorGUI();
            }
        }

        private void DestroySettingsEditor()
        {
            if (m_SettingsEditor != null)
            {
                DestroyImmediate(m_SettingsEditor);
                m_SettingsEditor = null;
            }
        }
    }
}
