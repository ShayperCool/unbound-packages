// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System.Collections.Generic;
using AssetBundleBrowser.AssetBundleModel;
using UnityEditor;
using UnityEngine;

namespace AssetBundleBrowser
{
    /// <summary>
    /// Bottom-right Configure tab panel displaying diagnostic messages for selected assets.
    /// </summary>
    internal sealed class MessageList
    {
        private readonly List<AssetInfo> m_SelectedAssets = new List<AssetInfo>();
        private Vector2 m_ScrollPosition;

        internal void SetItems(IList<AssetInfo> assets)
        {
            m_SelectedAssets.Clear();
            if (assets != null)
            {
                for (int i = 0; i < assets.Count; i++)
                {
                    if (assets[i] != null)
                    {
                        m_SelectedAssets.Add(assets[i]);
                    }
                }
            }
        }

        internal void OnGUI(Rect pos)
        {
            GUILayout.BeginArea(pos);
            m_ScrollPosition = EditorGUILayout.BeginScrollView(m_ScrollPosition);

            if (m_SelectedAssets.Count == 0)
            {
                EditorGUILayout.LabelField("Select an asset to view details and messages.", EditorStyles.miniLabel);
            }
            else
            {
                for (int i = 0; i < m_SelectedAssets.Count; i++)
                {
                    AssetInfo asset = m_SelectedAssets[i];
                    List<MessageSystem.Message> messages = asset.GetMessages();
                    for (int m = 0; m < messages.Count; m++)
                    {
                        EditorGUILayout.HelpBox(messages[m].message, messages[m].severity);
                    }
                }
            }

            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
