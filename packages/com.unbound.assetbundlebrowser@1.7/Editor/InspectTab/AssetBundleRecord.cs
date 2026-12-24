// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.IO;
using UnityEngine;

namespace AssetBundleBrowser
{
    /// <summary>
    /// Tracks a built AssetBundle file loaded into memory by <see cref="AssetBundleInspectTab"/>
    /// and guarantees deterministic unloading via <see cref="Unload"/>.
    /// </summary>
    internal sealed class AssetBundleRecord
    {
        internal readonly string path;
        internal readonly string folder;
        internal AssetBundle bundle { get; private set; }
        internal long fileSize { get; private set; }
        internal bool attemptedLoad { get; private set; }

        internal AssetBundleRecord(string bundlePath, string parentFolder = null)
        {
            path = bundlePath ?? string.Empty;
            folder = parentFolder;
            fileSize = QueryFileSize(path);
        }

        internal AssetBundle Load()
        {
            if (bundle != null)
            {
                return bundle;
            }

            attemptedLoad = true;
            fileSize = QueryFileSize(path);

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return null;
            }

            bundle = AssetBundle.LoadFromFile(path);
            if (bundle != null && !bundle.isStreamedSceneAssetBundle)
            {
                bundle.LoadAllAssets();
            }

            return bundle;
        }

        internal void Unload()
        {
            if (bundle != null)
            {
                AssetBundleEditor.UnregisterFileSize(bundle);
                bundle.Unload(true);
                bundle = null;
            }
        }

        private static long QueryFileSize(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return -1L;
            try
            {
                var fi = new FileInfo(filePath);
                return fi.Exists ? fi.Length : -1L;
            }
            catch (Exception)
            {
                return -1L;
            }
        }
    }
}
