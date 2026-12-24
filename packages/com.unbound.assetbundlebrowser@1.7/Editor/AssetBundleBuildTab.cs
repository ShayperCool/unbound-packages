// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AssetBundleBrowser.AssetBundleDataSource;
using AssetBundleBrowser.AssetBundleModel;
using UnityEditor;
using UnityEngine;

namespace AssetBundleBrowser
{
    /// <summary>
    /// Build tab controller configuring target platform, output directory, compression,
    /// and <see cref="BuildAssetBundleOptions"/>, and executing builds via <see cref="Model.DataSource"/>.
    /// </summary>
    [Serializable]
    internal class AssetBundleBuildTab
    {
        private const string DataFileMagic = "UBAB";
        private const int DataFileVersion = 1;
        private const string StreamingAssetsPath = "Assets/StreamingAssets";

        internal enum CompressOptions
        {
            Uncompressed = 0,
            StandardCompression = 1,
            ChunkBasedCompression = 2,
        }

        [Serializable]
        internal class BuildTabData
        {
            internal BuildTarget m_BuildTarget = BuildTarget.StandaloneWindows;
            internal CompressOptions m_Compression = CompressOptions.StandardCompression;
            internal string m_OutputPath = string.Empty;
            internal bool m_UseDefaultPath = true;
            internal bool m_ClearFolders = false;
            internal bool m_CopyToStreaming = false;
            internal bool m_TypeDB = false;
            internal bool m_ForceRebuild = false;
            internal bool m_IgnoreTypeTreeChanges = false;
            internal bool m_AppendHash = false;
            internal bool m_StrictMode = false;
            internal bool m_DryRunBuild = false;
        }

        private static readonly GUIContent[] s_CompressionOptions =
        {
            new GUIContent("No Compression"),
            new GUIContent("Standard Compression (LZMA)"),
            new GUIContent("Chunk Based Compression (LZ4)"),
        };

        private static readonly BuildTarget[] s_SupportedBuildTargets =
        {
            BuildTarget.StandaloneWindows,
            BuildTarget.StandaloneWindows64,
            BuildTarget.StandaloneOSX,
            BuildTarget.StandaloneLinux64,
            BuildTarget.iOS,
            BuildTarget.Android,
            BuildTarget.WebGL,
            BuildTarget.WSAPlayer,
            BuildTarget.tvOS,
        };

        private static readonly string[] s_SupportedBuildTargetLabels =
        {
            "StandaloneWindows",
            "StandaloneWindows64",
            "StandaloneOSX",
            "StandaloneLinux64",
            "iOS",
            "Android",
            "WebGL",
            "WSAPlayer",
            "tvOS",
        };

        [SerializeField]
        private bool m_AdvancedSettings;

        [SerializeField]
        private Vector2 m_ScrollPosition;

        [SerializeField]
        private BuildTabData m_UserData = new BuildTabData();

        [NonSerialized]
        private EditorWindow m_Parent;

        [NonSerialized]
        private AssetBundleInspectTab m_InspectTab;

        internal void OnEnable(EditorWindow parent, AssetBundleInspectTab inspectTab = null)
        {
            m_Parent = parent;
            m_InspectTab = inspectTab;

            if (m_UserData == null)
            {
                m_UserData = new BuildTabData();
            }

            LoadPersistedData();

            if (m_UserData.m_UseDefaultPath || string.IsNullOrEmpty(m_UserData.m_OutputPath))
            {
                ResetOutputPathToDefault();
            }
        }

        internal void OnDisable()
        {
            SavePersistedData();
        }

        internal void OnGUI(Rect pos)
        {
            if (m_UserData == null)
            {
                m_UserData = new BuildTabData();
                ResetOutputPathToDefault();
            }

            ABDataSource ds = Model.DataSource;

            GUILayout.BeginArea(pos);
            m_ScrollPosition = EditorGUILayout.BeginScrollView(m_ScrollPosition);

            EditorGUILayout.Space();

            // Build Target
            using (new EditorGUI.DisabledScope(!ds.CanSpecifyBuildTarget))
            {
                int currentIdx = FindBuildTargetIndex(m_UserData.m_BuildTarget);
                if (currentIdx < 0) currentIdx = 0;

                int nextIdx = EditorGUILayout.Popup("Build Target", currentIdx, s_SupportedBuildTargetLabels);
                if (nextIdx != currentIdx && nextIdx >= 0 && nextIdx < s_SupportedBuildTargets.Length)
                {
                    m_UserData.m_BuildTarget = s_SupportedBuildTargets[nextIdx];
                    if (m_UserData.m_UseDefaultPath)
                    {
                        ResetOutputPathToDefault();
                    }
                }
            }

            EditorGUILayout.Space();

            // Output Path + Clear Folders + Copy to StreamingAssets
            using (new EditorGUI.DisabledScope(!ds.CanSpecifyBuildOutputDirectory))
            {
                EditorGUILayout.BeginHorizontal();
                string newPath = EditorGUILayout.TextField("Output Path", m_UserData.m_OutputPath);
                if (!string.Equals(newPath, m_UserData.m_OutputPath, StringComparison.Ordinal))
                {
                    m_UserData.m_OutputPath = newPath;
                    m_UserData.m_UseDefaultPath = false;
                }

                if (GUILayout.Button("Browse", GUILayout.Width(70f)))
                {
                    BrowseForOutputFolder();
                }

                if (GUILayout.Button("Reset", GUILayout.Width(60f)))
                {
                    ResetOutputPathToDefault();
                }
                EditorGUILayout.EndHorizontal();

                m_UserData.m_ClearFolders = EditorGUILayout.Toggle("Clear Folders", m_UserData.m_ClearFolders);
                m_UserData.m_CopyToStreaming = EditorGUILayout.Toggle("Copy to StreamingAssets", m_UserData.m_CopyToStreaming);
            }

            EditorGUILayout.Space();

            // Advanced Settings
            using (new EditorGUI.DisabledScope(!ds.CanSpecifyBuildOptions))
            {
                m_AdvancedSettings = EditorGUILayout.Foldout(m_AdvancedSettings, "Advanced Settings", true);
                if (m_AdvancedSettings)
                {
                    EditorGUI.indentLevel++;

                    m_UserData.m_Compression = (CompressOptions)EditorGUILayout.Popup(
                        new GUIContent("Compression"),
                        (int)m_UserData.m_Compression,
                        s_CompressionOptions);

                    m_UserData.m_TypeDB = EditorGUILayout.Toggle("Exclude Type Information", m_UserData.m_TypeDB);
                    m_UserData.m_ForceRebuild = EditorGUILayout.Toggle("Force Rebuild", m_UserData.m_ForceRebuild);
                    m_UserData.m_IgnoreTypeTreeChanges = EditorGUILayout.Toggle("Ignore Type Tree Changes", m_UserData.m_IgnoreTypeTreeChanges);
                    m_UserData.m_AppendHash = EditorGUILayout.Toggle("Append Hash", m_UserData.m_AppendHash);
                    m_UserData.m_StrictMode = EditorGUILayout.Toggle("Strict Mode", m_UserData.m_StrictMode);
                    m_UserData.m_DryRunBuild = EditorGUILayout.Toggle("Dry Run Build", m_UserData.m_DryRunBuild);

                    EditorGUI.indentLevel--;
                }
            }

            EditorGUILayout.Space();

            if (GUILayout.Button("Build", GUILayout.Height(28f)))
            {
                EditorApplication.delayCall += ExecuteBuild;
            }

            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void BrowseForOutputFolder()
        {
            string startDir = string.IsNullOrEmpty(m_UserData.m_OutputPath) ? Application.dataPath : m_UserData.m_OutputPath;
            string selected = EditorUtility.OpenFolderPanel("Select AssetBundle Output Folder", startDir, string.Empty);
            if (!string.IsNullOrEmpty(selected))
            {
                string projectRoot = Path.GetFullPath(".").Replace("\\", "/");
                string normalized = selected.Replace("\\", "/");
                if (normalized.StartsWith(projectRoot + "/", StringComparison.OrdinalIgnoreCase))
                {
                    normalized = normalized.Substring(projectRoot.Length + 1);
                }
                m_UserData.m_OutputPath = normalized;
                m_UserData.m_UseDefaultPath = false;
            }
        }

        private void ResetOutputPathToDefault()
        {
            m_UserData.m_UseDefaultPath = true;
            m_UserData.m_OutputPath = "AssetBundles/" + m_UserData.m_BuildTarget;
        }

        internal void ExecuteBuild()
        {
            if (m_UserData == null)
            {
                m_UserData = new BuildTabData();
                ResetOutputPathToDefault();
            }

            ABDataSource ds = Model.DataSource;
            string outputDir = m_UserData.m_OutputPath;

            if (ds.CanSpecifyBuildOutputDirectory)
            {
                if (string.IsNullOrEmpty(outputDir))
                {
                    ResetOutputPathToDefault();
                    outputDir = m_UserData.m_OutputPath;
                }

                if (m_UserData.m_ClearFolders)
                {
                    string message = m_UserData.m_CopyToStreaming
                        ? "Do you want to delete all files in the output directory '" + outputDir + "' and '" + StreamingAssetsPath + "'?"
                        : "Do you want to delete all files in the output directory '" + outputDir + "'?";

                    if (!EditorUtility.DisplayDialog("Clear Folders", message, "Yes", "No"))
                    {
                        return;
                    }

                    DeleteDirectoryIfExists(outputDir);
                    if (m_UserData.m_CopyToStreaming)
                    {
                        DeleteDirectoryIfExists(StreamingAssetsPath);
                    }
                }

                if (!Directory.Exists(outputDir))
                {
                    Directory.CreateDirectory(outputDir);
                }
            }

            BuildAssetBundleOptions opt = BuildAssetBundleOptions.None;
            if (ds.CanSpecifyBuildOptions)
            {
                if (m_UserData.m_Compression == CompressOptions.Uncompressed)
                {
                    opt |= BuildAssetBundleOptions.UncompressedAssetBundle;
                }
                else if (m_UserData.m_Compression == CompressOptions.ChunkBasedCompression)
                {
                    opt |= BuildAssetBundleOptions.ChunkBasedCompression;
                }

                if (m_UserData.m_TypeDB) opt |= BuildAssetBundleOptions.DisableWriteTypeTree;
                if (m_UserData.m_ForceRebuild) opt |= BuildAssetBundleOptions.ForceRebuildAssetBundle;
                if (m_UserData.m_IgnoreTypeTreeChanges) opt |= BuildAssetBundleOptions.IgnoreTypeTreeChanges;
                if (m_UserData.m_AppendHash) opt |= BuildAssetBundleOptions.AppendHashToAssetBundleName;
                if (m_UserData.m_StrictMode) opt |= BuildAssetBundleOptions.StrictMode;
                if (m_UserData.m_DryRunBuild) opt |= BuildAssetBundleOptions.DryRunBuild;
            }

            bool inspectRegistered = false;
            var buildInfo = new ABBuildInfo
            {
                outputDirectory = outputDir,
                options = opt,
                buildTarget = m_UserData.m_BuildTarget,
                onBuild = _ =>
                {
                    if (!inspectRegistered && m_InspectTab != null && !string.IsNullOrEmpty(outputDir))
                    {
                        inspectRegistered = true;
                        m_InspectTab.AddBundleFolder(outputDir);
                        m_InspectTab.RefreshBundles();
                    }
                },
            };

            bool ok = ds.BuildAssetBundles(buildInfo);
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            if (ok && ds.CanSpecifyBuildOutputDirectory && m_UserData.m_CopyToStreaming && Directory.Exists(outputDir))
            {
                CopyDirectoryContents(outputDir, StreamingAssetsPath);
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            }
        }

        private static void DeleteDirectoryIfExists(string path)
        {
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return;
            try
            {
                Directory.Delete(path, true);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("AssetBundleBrowser: Could not clear directory '" + path + "': " + ex.Message);
            }
        }

        private static void CopyDirectoryContents(string sourceDir, string destDir)
        {
            if (!Directory.Exists(destDir))
            {
                Directory.CreateDirectory(destDir);
            }

            string[] files = Directory.GetFiles(sourceDir);
            for (int i = 0; i < files.Length; i++)
            {
                string destFile = Path.Combine(destDir, Path.GetFileName(files[i]));
                File.Copy(files[i], destFile, true);
            }

            string[] subDirs = Directory.GetDirectories(sourceDir);
            for (int i = 0; i < subDirs.Length; i++)
            {
                string destSub = Path.Combine(destDir, Path.GetFileName(subDirs[i]));
                CopyDirectoryContents(subDirs[i], destSub);
            }
        }

        private static int FindBuildTargetIndex(BuildTarget target)
        {
            for (int i = 0; i < s_SupportedBuildTargets.Length; i++)
            {
                if (s_SupportedBuildTargets[i] == target)
                {
                    return i;
                }
            }
            return -1;
        }

        private static string GetPersistencePath()
        {
            string root = Path.GetFullPath(".");
            return Path.Combine(root, "Library", "AssetBundleBrowserBuild.dat");
        }

        private void SavePersistedData()
        {
            if (m_UserData == null)
            {
                m_UserData = new BuildTabData();
            }

            try
            {
                string path = GetPersistencePath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var bw = new BinaryWriter(fs, Encoding.UTF8))
                {
                    bw.Write(DataFileMagic);
                    bw.Write(DataFileVersion);
                    bw.Write((int)m_UserData.m_BuildTarget);
                    bw.Write((int)m_UserData.m_Compression);
                    bw.Write(m_UserData.m_OutputPath ?? string.Empty);
                    bw.Write(m_UserData.m_UseDefaultPath);
                    bw.Write(m_UserData.m_ClearFolders);
                    bw.Write(m_UserData.m_CopyToStreaming);
                    bw.Write(m_UserData.m_TypeDB);
                    bw.Write(m_UserData.m_ForceRebuild);
                    bw.Write(m_UserData.m_IgnoreTypeTreeChanges);
                    bw.Write(m_UserData.m_AppendHash);
                    bw.Write(m_UserData.m_StrictMode);
                    bw.Write(m_UserData.m_DryRunBuild);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("AssetBundleBrowser: Failed to save build settings: " + ex.Message);
            }
        }

        private void LoadPersistedData()
        {
            string path = GetPersistencePath();
            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var br = new BinaryReader(fs, Encoding.UTF8))
                {
                    string magic = br.ReadString();
                    int version = br.ReadInt32();
                    if (!string.Equals(magic, DataFileMagic, StringComparison.Ordinal) || version != DataFileVersion)
                    {
                        m_UserData = new BuildTabData();
                        return;
                    }

                    var loaded = new BuildTabData
                    {
                        m_BuildTarget = (BuildTarget)br.ReadInt32(),
                        m_Compression = (CompressOptions)br.ReadInt32(),
                        m_OutputPath = br.ReadString(),
                        m_UseDefaultPath = br.ReadBoolean(),
                        m_ClearFolders = br.ReadBoolean(),
                        m_CopyToStreaming = br.ReadBoolean(),
                        m_TypeDB = br.ReadBoolean(),
                        m_ForceRebuild = br.ReadBoolean(),
                        m_IgnoreTypeTreeChanges = br.ReadBoolean(),
                        m_AppendHash = br.ReadBoolean(),
                        m_StrictMode = br.ReadBoolean(),
                        m_DryRunBuild = br.ReadBoolean(),
                    };
                    m_UserData = loaded;
                }
            }
            catch (Exception)
            {
                // Gracefully fall back to default settings if a legacy or corrupt file is encountered.
                m_UserData = new BuildTabData();
            }
        }
    }
}
