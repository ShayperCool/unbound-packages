// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.IO;
using UnityEngine;

namespace Unity.Advertisement.IosSupport.Editor
{
    internal class SkAdNetworkLocalSource : ISkAdNetworkSource
    {
        private readonly string m_FilePath;
        private readonly string m_Extension;

        public SkAdNetworkLocalSource(string filePath)
        {
            m_FilePath = filePath ?? string.Empty;
            string rawExt = Path.GetExtension(m_FilePath);
            m_Extension = string.IsNullOrEmpty(rawExt)
                ? SkAdNetworkFileExtension.NONE
                : rawExt.TrimStart('.').ToLowerInvariant();
        }

        public string FilePath => m_FilePath;

        public string GetExtension()
        {
            return m_Extension;
        }

        public string ReadContent()
        {
            if (string.IsNullOrEmpty(m_FilePath) || !File.Exists(m_FilePath))
            {
                return null;
            }

            try
            {
                return File.ReadAllText(m_FilePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[com.unbound.ads.ios-support] Failed to read SKAdNetworks file '{m_FilePath}': {ex.Message}");
                return null;
            }
        }
    }
}
