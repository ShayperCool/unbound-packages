// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.IO;
using UnityEngine;

namespace Unity.Services.Analytics.Internal
{
    internal sealed class DiskCache
    {
        private const int MaxCachedBytes = 256 * 1024;
        private readonly string _cacheFilePath;

        public DiskCache()
        {
            try
            {
                string persistentDir = Application.persistentDataPath;
                if (!string.IsNullOrEmpty(persistentDir))
                {
                    _cacheFilePath = Path.Combine(persistentDir, "unbound_analytics_cache.json");
                }
            }
            catch (Exception)
            {
                _cacheFilePath = null;
            }
        }

        public bool Write(byte[] payload, int count)
        {
            if (string.IsNullOrEmpty(_cacheFilePath) || payload == null || count <= 0 || count > MaxCachedBytes)
            {
                return false;
            }

            try
            {
                string dir = Path.GetDirectoryName(_cacheFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                using (var fs = new FileStream(_cacheFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    fs.Write(payload, 0, count);
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public void Clear()
        {
            if (string.IsNullOrEmpty(_cacheFilePath))
            {
                return;
            }

            try
            {
                if (File.Exists(_cacheFilePath))
                {
                    File.Delete(_cacheFilePath);
                }
            }
            catch (Exception)
            {
                // Ignore cleanup errors on read-only file systems.
            }
        }
    }
}
