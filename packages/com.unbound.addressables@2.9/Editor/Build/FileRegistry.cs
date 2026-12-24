#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using System.IO;

namespace UnityEditor.AddressableAssets.Build
{
    public partial class FileRegistry
    {
        private readonly List<string> m_FilePaths = new List<string>();
        private readonly HashSet<string> m_FileSet = new HashSet<string>(StringComparer.Ordinal);

        public FileRegistry()
        {
        }

        public void AddFile(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;
            string normalized = path.Replace('\\', '/');
            if (m_FileSet.Add(normalized))
                m_FilePaths.Add(normalized);
        }

        public string GetFilePathForBundle(string bundleName)
        {
            if (string.IsNullOrEmpty(bundleName))
                return null;
            string targetLeaf = Path.GetFileName(bundleName);
            string targetStem = Path.GetFileNameWithoutExtension(bundleName);
            for (int i = 0; i < m_FilePaths.Count; i++)
            {
                string fp = m_FilePaths[i];
                string leaf = Path.GetFileName(fp);
                if (string.Equals(leaf, targetLeaf, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(fp, bundleName, StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrEmpty(targetStem) && leaf.StartsWith(targetStem + "_", StringComparison.OrdinalIgnoreCase)))
                {
                    return fp;
                }
            }
            return null;
        }

        public IEnumerable<string> GetFilePaths()
        {
            return m_FilePaths;
        }

        public void RemoveFile(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;
            string normalized = path.Replace('\\', '/');
            if (m_FileSet.Remove(normalized))
                m_FilePaths.Remove(normalized);
        }

        public bool ReplaceBundleEntry(string bundleName, string newFileRegistryEntry)
        {
            if (string.IsNullOrEmpty(bundleName) || string.IsNullOrEmpty(newFileRegistryEntry))
                return false;
            string existing = GetFilePathForBundle(bundleName);
            if (existing == null)
                return false;
            int idx = m_FilePaths.IndexOf(existing);
            string normalized = newFileRegistryEntry.Replace('\\', '/');
            m_FileSet.Remove(existing);
            if (idx >= 0)
                m_FilePaths[idx] = normalized;
            else
                m_FilePaths.Add(normalized);
            m_FileSet.Add(normalized);
            return true;
        }
    }
}
