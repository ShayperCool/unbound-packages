// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace AssetBundleBrowser
{
    /// <summary>
    /// Inspect tab controller for loading and inspecting built AssetBundle files and folders
    /// with variant-safe automatic unloading and Play Mode lockout.
    /// </summary>
    [Serializable]
    internal class AssetBundleInspectTab
    {
        private const string DataFileMagic = "UBAI";
        private const int DataFileVersion = 1;
        private const float TopBarHeight = 24f;
        private const float LeftPaneWidthRatio = 0.35f;

        [Serializable]
        internal class InspectTabData
        {
            [Serializable]
            internal class BundleFolderData
            {
                [SerializeField]
                internal string path;

                [SerializeField]
                private List<string> m_ignoredFiles = new List<string>();

                internal BundleFolderData()
                {
                    path = string.Empty;
                    m_ignoredFiles = new List<string>();
                }

                internal BundleFolderData(string folderPath)
                {
                    path = folderPath ?? string.Empty;
                    m_ignoredFiles = new List<string>();
                }

                internal List<string> IgnoredFiles
                {
                    get
                    {
                        if (m_ignoredFiles == null)
                        {
                            m_ignoredFiles = new List<string>();
                        }
                        return m_ignoredFiles;
                    }
                }

                internal bool IsIgnored(string filePath)
                {
                    if (m_ignoredFiles == null || string.IsNullOrEmpty(filePath)) return false;
                    for (int i = 0; i < m_ignoredFiles.Count; i++)
                    {
                        if (string.Equals(m_ignoredFiles[i], filePath, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                    return false;
                }

                internal void AddIgnored(string filePath)
                {
                    if (string.IsNullOrEmpty(filePath) || IsIgnored(filePath)) return;
                    IgnoredFiles.Add(filePath);
                }
            }

            [SerializeField]
            private List<string> m_BundlePaths = new List<string>();

            [SerializeField]
            private List<BundleFolderData> m_BundleFolders = new List<BundleFolderData>();

            internal List<string> BundlePaths
            {
                get
                {
                    if (m_BundlePaths == null) m_BundlePaths = new List<string>();
                    return m_BundlePaths;
                }
            }

            internal List<BundleFolderData> BundleFolders
            {
                get
                {
                    if (m_BundleFolders == null) m_BundleFolders = new List<BundleFolderData>();
                    return m_BundleFolders;
                }
            }
        }

        [SerializeField]
        private InspectTabData m_Data = new InspectTabData();

        [NonSerialized]
        private TreeViewState m_TreeState;

        [NonSerialized]
        private InspectBundleTree m_BundleTree;

        [NonSerialized]
        private SingleBundleInspector m_SingleInspector;

        // Variant-safe registry keyed by normalized path without extension
        [NonSerialized]
        private readonly Dictionary<string, AssetBundleRecord> m_LoadedRecords =
            new Dictionary<string, AssetBundleRecord>(StringComparer.OrdinalIgnoreCase);

        [NonSerialized]
        private GUIStyle m_CenteredStyle;

        internal IReadOnlyList<string> BundlePaths => EnsureData().BundlePaths;
        internal IReadOnlyList<InspectTabData.BundleFolderData> BundleFolders => EnsureData().BundleFolders;

        internal void OnEnable(Rect pos)
        {
            EnsureData();
            LoadPersistedData();

            if (m_TreeState == null)
            {
                m_TreeState = new TreeViewState();
            }

            m_SingleInspector = new SingleBundleInspector(this);
            m_BundleTree = new InspectBundleTree(m_TreeState, this);
            RefreshBundles();
        }

        internal void OnDisable()
        {
            ClearData();
            SavePersistedData();
        }

        internal void OnGUI(Rect pos)
        {
            if (Application.isPlaying)
            {
                if (m_LoadedRecords.Count > 0)
                {
                    ClearData();
                }

                if (m_CenteredStyle == null)
                {
                    m_CenteredStyle = new GUIStyle(GUI.skin.label)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        wordWrap = true,
                    };
                }
                GUI.Label(pos, "Inspector unavailable while in PLAY mode", m_CenteredStyle);
                return;
            }

            if (m_BundleTree == null || m_SingleInspector == null)
            {
                OnEnable(pos);
            }

            Rect topBar = new Rect(pos.x, pos.y, pos.width, TopBarHeight);
            GUILayout.BeginArea(topBar);
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Button("Add File", EditorStyles.toolbarButton, GUILayout.Width(80f)))
            {
                string file = EditorUtility.OpenFilePanel("Select AssetBundle File", string.Empty, string.Empty);
                if (!string.IsNullOrEmpty(file))
                {
                    AddBundlePath(file);
                    RefreshBundles();
                }
            }
            if (GUILayout.Button("Add Folder", EditorStyles.toolbarButton, GUILayout.Width(85f)))
            {
                string folder = EditorUtility.OpenFolderPanel("Select AssetBundle Folder", string.Empty, string.Empty);
                if (!string.IsNullOrEmpty(folder))
                {
                    AddBundleFolder(folder);
                    RefreshBundles();
                }
            }
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
            GUILayout.EndArea();

            float contentY = pos.y + TopBarHeight;
            float contentH = Mathf.Max(0f, pos.height - TopBarHeight);
            float leftW = Mathf.Clamp(pos.width * LeftPaneWidthRatio, 150f, Mathf.Max(150f, pos.width - 150f));

            Rect leftRect = new Rect(pos.x, contentY, leftW, contentH);
            Rect rightRect = new Rect(pos.x + leftW + 2f, contentY, Mathf.Max(0f, pos.width - leftW - 2f), contentH);

            m_BundleTree.OnGUI(leftRect);
            m_SingleInspector.OnGUI(rightRect);
        }

        internal void AddBundlePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            string norm = path.Replace("\\", "/");
            List<string> paths = EnsureData().BundlePaths;
            for (int i = 0; i < paths.Count; i++)
            {
                if (string.Equals(paths[i], norm, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }
            paths.Add(norm);
        }

        internal void RemoveBundlePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            List<string> paths = EnsureData().BundlePaths;
            for (int i = paths.Count - 1; i >= 0; i--)
            {
                if (string.Equals(paths[i], path, StringComparison.OrdinalIgnoreCase))
                {
                    paths.RemoveAt(i);
                }
            }
            RefreshBundles();
        }

        internal void AddBundleFolder(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath)) return;
            string norm = folderPath.Replace("\\", "/").TrimEnd('/');
            List<InspectTabData.BundleFolderData> folders = EnsureData().BundleFolders;
            for (int i = 0; i < folders.Count; i++)
            {
                if (folders[i] != null && string.Equals(folders[i].path, norm, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }
            folders.Add(new InspectTabData.BundleFolderData(norm));
        }

        internal void RemoveBundleFolder(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath)) return;
            List<InspectTabData.BundleFolderData> folders = EnsureData().BundleFolders;
            for (int i = folders.Count - 1; i >= 0; i--)
            {
                if (folders[i] == null || string.Equals(folders[i].path, folderPath, StringComparison.OrdinalIgnoreCase))
                {
                    folders.RemoveAt(i);
                }
            }
            RefreshBundles();
        }

        internal void IgnoreFileInFolder(string folderPath, string filePath)
        {
            if (string.IsNullOrEmpty(folderPath) || string.IsNullOrEmpty(filePath)) return;
            List<InspectTabData.BundleFolderData> folders = EnsureData().BundleFolders;
            for (int i = 0; i < folders.Count; i++)
            {
                if (folders[i] != null && string.Equals(folders[i].path, folderPath, StringComparison.OrdinalIgnoreCase))
                {
                    folders[i].AddIgnored(filePath);
                    break;
                }
            }
            RefreshBundles();
        }

        internal void RefreshBundles()
        {
            ClearData();

            InspectTabData data = EnsureData();
            List<string> paths = data.BundlePaths;
            for (int i = paths.Count - 1; i >= 0; i--)
            {
                if (string.IsNullOrEmpty(paths[i]) || !File.Exists(paths[i]))
                {
                    paths.RemoveAt(i);
                }
            }

            List<InspectTabData.BundleFolderData> folders = data.BundleFolders;
            for (int i = folders.Count - 1; i >= 0; i--)
            {
                if (folders[i] == null || string.IsNullOrEmpty(folders[i].path) || !Directory.Exists(folders[i].path))
                {
                    folders.RemoveAt(i);
                }
            }

            m_BundleTree?.Reload();
        }

        internal void SelectBundle(string bundlePath, string folderPath)
        {
            if (Application.isPlaying || string.IsNullOrEmpty(bundlePath))
            {
                m_SingleInspector?.SetBundle(null);
                return;
            }

            string variantKey = GetVariantKey(bundlePath);
            if (m_LoadedRecords.TryGetValue(variantKey, out AssetBundleRecord existing))
            {
                if (!string.Equals(existing.path, bundlePath, StringComparison.OrdinalIgnoreCase))
                {
                    // Variant switch: release current inspector/editor before unloading prior variant
                    m_SingleInspector?.Clear();
                    existing.Unload();
                    m_LoadedRecords.Remove(variantKey);
                    existing = null;
                }
            }

            if (existing == null)
            {
                existing = new AssetBundleRecord(bundlePath, folderPath);
                existing.Load();
                m_LoadedRecords[variantKey] = existing;
            }
            else if (existing.bundle == null && !existing.attemptedLoad)
            {
                existing.Load();
            }

            m_SingleInspector?.SetBundle(existing);
        }

        internal void ClearData()
        {
            m_SingleInspector?.Clear();

            if (m_LoadedRecords.Count > 0)
            {
                foreach (KeyValuePair<string, AssetBundleRecord> kvp in m_LoadedRecords)
                {
                    kvp.Value?.Unload();
                }
                m_LoadedRecords.Clear();
            }
        }

        internal List<string> EnumerateFolderBundles(InspectTabData.BundleFolderData folderData)
        {
            var results = new List<string>();
            if (folderData == null || string.IsNullOrEmpty(folderData.path) || !Directory.Exists(folderData.path))
            {
                return results;
            }

            try
            {
                string[] files = Directory.GetFiles(folderData.path, "*", SearchOption.AllDirectories);
                for (int i = 0; i < files.Length; i++)
                {
                    string file = files[i].Replace("\\", "/");
                    if (ShouldSkipFile(file) || folderData.IsIgnored(file))
                    {
                        continue;
                    }
                    results.Add(file);
                }
                results.Sort(StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("AssetBundleBrowser: Failed to scan folder '" + folderData.path + "': " + ex.Message);
            }

            return results;
        }

        private static bool ShouldSkipFile(string path)
        {
            if (string.IsNullOrEmpty(path)) return true;
            return path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ||
                   path.EndsWith(".manifest", StringComparison.OrdinalIgnoreCase) ||
                   path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ||
                   path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
                   path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                   path.EndsWith(".js", StringComparison.OrdinalIgnoreCase);
        }

        private static string GetVariantKey(string path)
        {
            string norm = path.Replace("\\", "/");
            int slash = norm.LastIndexOf('/');
            int dot = norm.LastIndexOf('.');
            if (dot > slash)
            {
                return norm.Substring(0, dot);
            }
            return norm;
        }

        private InspectTabData EnsureData()
        {
            if (m_Data == null)
            {
                m_Data = new InspectTabData();
            }
            return m_Data;
        }

        private static string GetPersistencePath()
        {
            string root = Path.GetFullPath(".");
            return Path.Combine(root, "Library", "AssetBundleBrowserInspect.dat");
        }

        private void SavePersistedData()
        {
            InspectTabData data = EnsureData();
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

                    List<string> paths = data.BundlePaths;
                    bw.Write(paths.Count);
                    for (int i = 0; i < paths.Count; i++)
                    {
                        bw.Write(paths[i] ?? string.Empty);
                    }

                    List<InspectTabData.BundleFolderData> folders = data.BundleFolders;
                    bw.Write(folders.Count);
                    for (int i = 0; i < folders.Count; i++)
                    {
                        var folder = folders[i];
                        bw.Write(folder != null ? (folder.path ?? string.Empty) : string.Empty);
                        List<string> ignored = folder != null ? folder.IgnoredFiles : null;
                        int ignoredCount = ignored != null ? ignored.Count : 0;
                        bw.Write(ignoredCount);
                        for (int j = 0; j < ignoredCount; j++)
                        {
                            bw.Write(ignored[j] ?? string.Empty);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("AssetBundleBrowser: Failed to save inspect settings: " + ex.Message);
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
                        m_Data = new InspectTabData();
                        return;
                    }

                    var loaded = new InspectTabData();
                    int pathCount = br.ReadInt32();
                    for (int i = 0; i < pathCount; i++)
                    {
                        loaded.BundlePaths.Add(br.ReadString());
                    }

                    int folderCount = br.ReadInt32();
                    for (int i = 0; i < folderCount; i++)
                    {
                        string folderPath = br.ReadString();
                        var folderData = new InspectTabData.BundleFolderData(folderPath);
                        int ignoredCount = br.ReadInt32();
                        for (int j = 0; j < ignoredCount; j++)
                        {
                            folderData.IgnoredFiles.Add(br.ReadString());
                        }
                        loaded.BundleFolders.Add(folderData);
                    }

                    m_Data = loaded;
                }
            }
            catch (Exception)
            {
                // Gracefully fall back to default state if a legacy or corrupt file is encountered.
                m_Data = new InspectTabData();
            }
        }
    }
}
