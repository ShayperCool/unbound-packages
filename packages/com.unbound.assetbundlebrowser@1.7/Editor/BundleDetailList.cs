// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using AssetBundleBrowser.AssetBundleModel;
using UnityEditor;
using UnityEngine;

namespace AssetBundleBrowser
{
    /// <summary>
    /// Bottom-left Configure tab panel displaying selected bundle sizes, cross-bundle dependencies,
    /// and bundle-level diagnostic messages.
    /// </summary>
    internal sealed class BundleDetailList
    {
        private readonly List<BundleInfo> m_SelectedBundles = new List<BundleInfo>();
        private readonly List<string> m_SortedDependencies = new List<string>();
        private readonly List<MessageSystem.Message> m_Messages = new List<MessageSystem.Message>();
        private readonly List<MessageSystem.Message> m_ScratchMessages = new List<MessageSystem.Message>();
        private readonly HashSet<string> m_SeenDeps = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> m_SeenMessages = new HashSet<string>(StringComparer.Ordinal);
        private Vector2 m_ScrollPosition;
        private bool m_ShowDependencies = true;
        private bool m_ShowMessages = true;

        internal void SetItems(IList<BundleInfo> bundles)
        {
            m_SelectedBundles.Clear();
            if (bundles != null)
            {
                for (int i = 0; i < bundles.Count; i++)
                {
                    if (bundles[i] != null)
                    {
                        m_SelectedBundles.Add(bundles[i]);
                    }
                }
            }
        }

        internal void OnGUI(Rect pos)
        {
            GUILayout.BeginArea(pos);
            m_ScrollPosition = EditorGUILayout.BeginScrollView(m_ScrollPosition);

            if (m_SelectedBundles.Count == 0)
            {
                EditorGUILayout.LabelField("No bundle selected.", EditorStyles.miniLabel);
            }
            else
            {
                long totalSize = 0L;
                m_SortedDependencies.Clear();
                m_Messages.Clear();
                m_SeenDeps.Clear();
                m_SeenMessages.Clear();

                for (int i = 0; i < m_SelectedBundles.Count; i++)
                {
                    BundleInfo b = m_SelectedBundles[i];
                    totalSize += b.TotalSize();

                    HashSet<string> deps = b.GetDependencies();
                    if (deps != null)
                    {
                        foreach (string dep in deps)
                        {
                            if (m_SeenDeps.Add(dep))
                            {
                                m_SortedDependencies.Add(dep);
                            }
                        }
                    }

                    m_ScratchMessages.Clear();
                    b.AppendMessages(m_ScratchMessages);
                    for (int m = 0; m < m_ScratchMessages.Count; m++)
                    {
                        if (m_SeenMessages.Add(m_ScratchMessages[m].message))
                        {
                            m_Messages.Add(m_ScratchMessages[m]);
                        }
                    }
                }

                string title = m_SelectedBundles.Count == 1
                    ? m_SelectedBundles[0].m_Name.fullNativeName
                    : m_SelectedBundles.Count + " Bundles Selected";
                EditorGUILayout.LabelField(title, EditorStyles.boldLabel);

                string sizeLabel = totalSize > 0L ? EditorUtility.FormatBytes(totalSize) : "--";
                EditorGUILayout.LabelField("Size", sizeLabel);

                m_SortedDependencies.Sort(StringComparer.Ordinal);
                m_ShowDependencies = EditorGUILayout.Foldout(m_ShowDependencies, "Dependent On: (" + m_SortedDependencies.Count + ")", true);
                if (m_ShowDependencies)
                {
                    EditorGUI.indentLevel++;
                    if (m_SortedDependencies.Count == 0)
                    {
                        EditorGUILayout.LabelField("None", EditorStyles.miniLabel);
                    }
                    else
                    {
                        for (int i = 0; i < m_SortedDependencies.Count; i++)
                        {
                            EditorGUILayout.LabelField(m_SortedDependencies[i], EditorStyles.miniLabel);
                        }
                    }
                    EditorGUI.indentLevel--;
                }

                if (m_Messages.Count > 0)
                {
                    m_ShowMessages = EditorGUILayout.Foldout(m_ShowMessages, "Messages: (" + m_Messages.Count + ")", true);
                    if (m_ShowMessages)
                    {
                        for (int i = 0; i < m_Messages.Count; i++)
                        {
                            EditorGUILayout.HelpBox(m_Messages[i].message, m_Messages[i].severity);
                        }
                    }
                }
            }

            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
