// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.IO;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [Serializable]
    public class OutputPath
    {
        public enum Root
        {
            Project = 0,
            AssetsFolder = 1,
            StreamingAssets = 2,
            PersistentData = 3,
            TemporaryCache = 4,
            Absolute = 5
        }

        [SerializeField]
        private Root m_Root = Root.Project;

        [SerializeField]
        private string m_Leaf = "Recordings";

        [SerializeField]
        private bool m_ForceAssetFolder;

        [SerializeField]
        private string m_AbsolutePath = string.Empty;

        public OutputPath()
        {
        }

        internal Root RootFolder
        {
            get => m_ForceAssetFolder ? Root.AssetsFolder : m_Root;
            set => m_Root = m_ForceAssetFolder ? Root.AssetsFolder : value;
        }

        internal string Leaf
        {
            get => m_Leaf ?? string.Empty;
            set => m_Leaf = value ?? string.Empty;
        }

        internal bool ForceAssetsFolder
        {
            get => m_ForceAssetFolder;
            set
            {
                m_ForceAssetFolder = value;
                if (m_ForceAssetFolder)
                    m_Root = Root.AssetsFolder;
            }
        }

        internal string AbsolutePath
        {
            get => m_AbsolutePath ?? string.Empty;
            set => m_AbsolutePath = value ?? string.Empty;
        }

        internal string GetBasePath()
        {
            Root effectiveRoot = RootFolder;
            switch (effectiveRoot)
            {
                case Root.Project:
                    return Path.GetDirectoryName(Application.dataPath) ?? Application.dataPath;
                case Root.AssetsFolder:
                    return Application.dataPath;
                case Root.StreamingAssets:
                    return Application.streamingAssetsPath;
                case Root.PersistentData:
                    return Application.persistentDataPath;
                case Root.TemporaryCache:
                    return Application.temporaryCachePath;
                case Root.Absolute:
                    return !string.IsNullOrEmpty(m_AbsolutePath) ? m_AbsolutePath : string.Empty;
                default:
                    return Path.GetDirectoryName(Application.dataPath) ?? Application.dataPath;
            }
        }

        internal string GetFullPath()
        {
            string basePath = GetBasePath();
            string leaf = m_Leaf ?? string.Empty;
            if (RootFolder == Root.Absolute)
            {
                if (string.IsNullOrEmpty(basePath))
                    return leaf;
                return string.IsNullOrEmpty(leaf) ? basePath : Path.Combine(basePath, leaf);
            }

            if (string.IsNullOrEmpty(leaf))
                return basePath;

            // Trim leading slashes so Path.Combine doesn't treat leaf as rooted
            int trim = 0;
            while (trim < leaf.Length && (leaf[trim] == '/' || leaf[trim] == '\\'))
                trim++;
            string cleanLeaf = trim > 0 ? leaf.Substring(trim) : leaf;
            return string.IsNullOrEmpty(cleanLeaf) ? basePath : Path.Combine(basePath, cleanLeaf);
        }

        internal static OutputPath FromPath(string path, bool forceAssetsFolder = false)
        {
            var result = new OutputPath { ForceAssetsFolder = forceAssetsFolder };
            if (string.IsNullOrEmpty(path))
                return result;

            string normalized = FileNameGenerator.SanitizePath(path);
            if (forceAssetsFolder)
            {
                string dataNorm = FileNameGenerator.SanitizePath(Application.dataPath);
                if (normalized.StartsWith(dataNorm, StringComparison.OrdinalIgnoreCase))
                    normalized = normalized.Substring(dataNorm.Length).TrimStart('/');
                else if (normalized.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                    normalized = normalized.Substring("Assets/".Length);
                else if (string.Equals(normalized, "Assets", StringComparison.OrdinalIgnoreCase))
                    normalized = string.Empty;

                result.RootFolder = Root.AssetsFolder;
                result.Leaf = normalized;
                return result;
            }

            if (Path.IsPathRooted(path))
            {
                result.RootFolder = Root.Absolute;
                result.AbsolutePath = normalized;
                result.Leaf = string.Empty;
            }
            else
            {
                result.RootFolder = Root.Project;
                result.Leaf = normalized;
            }
            return result;
        }
    }
}
