// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AssetBundleBrowser.AssetBundleDataSource
{
    /// <summary>
    /// Built-in <see cref="ABDataSource"/> backed directly by Unity's <see cref="AssetDatabase"/>
    /// and <see cref="BuildPipeline"/>.
    /// </summary>
    internal sealed class AssetDatabaseABDataSource : ABDataSource
    {
        public static List<ABDataSource> CreateDataSources()
        {
            return new List<ABDataSource>(1) { new AssetDatabaseABDataSource() };
        }

        public string Name => "Default";
        public string ProviderName => "Built-in";
        public bool CanSpecifyBuildTarget => true;
        public bool CanSpecifyBuildOutputDirectory => true;
        public bool CanSpecifyBuildOptions => true;

        public string[] GetAssetPathsFromAssetBundle(string assetBundleName)
        {
            if (string.IsNullOrEmpty(assetBundleName))
            {
                return Array.Empty<string>();
            }
            return AssetDatabase.GetAssetPathsFromAssetBundle(assetBundleName) ?? Array.Empty<string>();
        }

        public string GetAssetBundleName(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return string.Empty;
            }

            AssetImporter importer = AssetImporter.GetAtPath(assetPath);
            if (importer == null)
            {
                return string.Empty;
            }

            string bundleName = importer.assetBundleName;
            if (string.IsNullOrEmpty(bundleName))
            {
                return string.Empty;
            }

            string variant = importer.assetBundleVariant;
            if (!string.IsNullOrEmpty(variant))
            {
                return bundleName + "." + variant;
            }

            return bundleName;
        }

        public string GetImplicitAssetBundleName(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return string.Empty;
            }

            return AssetDatabase.GetImplicitAssetBundleName(assetPath) ?? string.Empty;
        }

        public string[] GetAllAssetBundleNames()
        {
            return AssetDatabase.GetAllAssetBundleNames() ?? Array.Empty<string>();
        }

        public bool IsReadOnly()
        {
            return false;
        }

        public void SetAssetBundleNameAndVariant(string assetPath, string bundleName, string variantName)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return;
            }

            AssetImporter importer = AssetImporter.GetAtPath(assetPath);
            if (importer != null)
            {
                importer.SetAssetBundleNameAndVariant(bundleName ?? string.Empty, variantName ?? string.Empty);
            }
        }

        public void RemoveUnusedAssetBundleNames()
        {
            AssetDatabase.RemoveUnusedAssetBundleNames();
        }

        public bool BuildAssetBundles(ABBuildInfo info)
        {
            if (info == null)
            {
                Debug.Log("Error in build");
                return false;
            }

            AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(
                info.outputDirectory,
                info.options,
                info.buildTarget);

            if (manifest == null)
            {
                Debug.Log("Error in build");
                return false;
            }

            Action<string> callback = info.onBuild;
            if (callback != null)
            {
                string[] builtBundles = manifest.GetAllAssetBundles();
                if (builtBundles != null)
                {
                    for (int i = 0; i < builtBundles.Length; i++)
                    {
                        callback(builtBundles[i]);
                    }
                }
            }

            return true;
        }
    }
}
