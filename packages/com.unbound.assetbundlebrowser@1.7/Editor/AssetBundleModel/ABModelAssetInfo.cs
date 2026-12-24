// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace AssetBundleBrowser.AssetBundleModel
{
    /// <summary>
    /// Represents a single explicit or implicitly pulled asset (or assigned folder) inside a bundle.
    /// </summary>
    internal sealed class AssetInfo
    {
        private static readonly Color s_ImplicitColor = new Color(0.65f, 0.65f, 0.65f, 1f);

        internal readonly string fullAssetName;
        internal readonly string displayName;
        internal string bundleName;
        internal readonly bool isFolder;
        internal readonly bool isFolderIncluded;
        internal readonly bool isScene;
        internal long fileSize;

        private readonly List<string> m_Parents = new List<string>();
        private MessageSystem.MessageState m_MessageState;
        private List<AssetInfo> m_CachedDependencies;
        private string m_CachedSizeString;

        internal AssetInfo(string assetPath, string assignedBundleName, bool folder = false, bool folderIncluded = false)
        {
            fullAssetName = assetPath ?? string.Empty;
            bundleName = assignedBundleName ?? string.Empty;
            isFolder = folder;
            isFolderIncluded = folderIncluded;

            if (isFolder)
            {
                displayName = Path.GetFileName(fullAssetName);
                isScene = false;
                fileSize = 0L;
            }
            else
            {
                displayName = Path.GetFileNameWithoutExtension(fullAssetName);
                if (string.IsNullOrEmpty(displayName))
                {
                    displayName = Path.GetFileName(fullAssetName);
                }

                Type mainType = AssetDatabase.GetMainAssetTypeAtPath(fullAssetName);
                isScene = mainType == typeof(SceneAsset);

                fileSize = 0L;
                if (!string.IsNullOrEmpty(fullAssetName))
                {
                    try
                    {
                        var fi = new FileInfo(fullAssetName);
                        if (fi.Exists)
                        {
                            fileSize = fi.Length;
                        }
                    }
                    catch (Exception)
                    {
                        fileSize = 0L;
                    }
                }
            }
        }

        internal bool IsImplicit => string.Equals(bundleName, "auto", StringComparison.Ordinal);

        internal Color GetColor()
        {
            return IsImplicit ? s_ImplicitColor : Color.white;
        }

        internal string GetSizeString()
        {
            if (m_CachedSizeString == null)
            {
                m_CachedSizeString = fileSize > 0L ? EditorUtility.FormatBytes(fileSize) : "--";
            }
            return m_CachedSizeString;
        }

        internal void AddParent(string parentName)
        {
            if (string.IsNullOrEmpty(parentName))
            {
                return;
            }
            for (int i = 0; i < m_Parents.Count; i++)
            {
                if (string.Equals(m_Parents[i], parentName, StringComparison.Ordinal))
                {
                    return;
                }
            }
            m_Parents.Add(parentName);
        }

        internal IReadOnlyList<string> Parents => m_Parents;

        internal void SetMessageFlag(MessageSystem.MessageFlag flag, bool on)
        {
            m_MessageState.SetFlag(flag, on);
        }

        internal bool HasMessageFlag(MessageSystem.MessageFlag flag)
        {
            return m_MessageState.IsSet(flag);
        }

        internal MessageType HighestMessageLevel()
        {
            return m_MessageState.HighestMessageLevel();
        }

        internal List<MessageSystem.Message> GetMessages()
        {
            var list = new List<MessageSystem.Message>(4);

            if (m_MessageState.IsSet(MessageSystem.MessageFlag.SceneBundleConflict))
            {
                list.Add(MessageSystem.GetMessage(MessageSystem.MessageFlag.SceneBundleConflict));
            }
            if (m_MessageState.IsSet(MessageSystem.MessageFlag.DependencySceneConflict))
            {
                list.Add(MessageSystem.GetMessage(MessageSystem.MessageFlag.DependencySceneConflict));
            }

            if (m_MessageState.IsSet(MessageSystem.MessageFlag.AssetsDuplicatedInMultBundles))
            {
                IReadOnlyList<string> bundles = Model.GetBundlesReferencingAsset(fullAssetName);
                var sb = new StringBuilder();
                sb.Append(displayName);
                sb.Append(" is auto-included in multiple bundles and will be duplicated:\n");
                for (int i = 0; i < bundles.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(bundles[i]);
                }
                list.Add(new MessageSystem.Message(sb.ToString(), MessageType.Warning));
            }

            if (IsImplicit && m_Parents.Count > 0)
            {
                var sb = new StringBuilder();
                sb.Append(displayName);
                sb.Append(" is auto-included by:\n");
                for (int i = 0; i < m_Parents.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(m_Parents[i]);
                }
                list.Add(new MessageSystem.Message(sb.ToString(), MessageType.Info));
            }

            if (!string.IsNullOrEmpty(fullAssetName))
            {
                list.Add(new MessageSystem.Message("Asset Path: " + fullAssetName, MessageType.Info));
            }

            return list;
        }

        internal List<AssetInfo> GetDependencies()
        {
            if (m_CachedDependencies != null)
            {
                return m_CachedDependencies;
            }

            m_CachedDependencies = new List<AssetInfo>();
            if (isFolder || string.IsNullOrEmpty(fullAssetName))
            {
                return m_CachedDependencies;
            }

            string[] deps = AssetDatabase.GetDependencies(fullAssetName, true);
            if (deps == null)
            {
                return m_CachedDependencies;
            }

            for (int i = 0; i < deps.Length; i++)
            {
                string depPath = deps[i];
                if (string.IsNullOrEmpty(depPath) ||
                    string.Equals(depPath, fullAssetName, StringComparison.Ordinal) ||
                    !Model.ValidateAsset(depPath))
                {
                    continue;
                }

                string implicitBundle = Model.DataSource.GetImplicitAssetBundleName(depPath);
                if (string.IsNullOrEmpty(implicitBundle))
                {
                    var child = new AssetInfo(depPath, "auto", false);
                    child.AddParent(displayName);
                    m_CachedDependencies.Add(child);
                }
            }

            return m_CachedDependencies;
        }
    }
}
