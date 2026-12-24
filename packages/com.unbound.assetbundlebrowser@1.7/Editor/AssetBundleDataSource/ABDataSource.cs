// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEditor;

namespace AssetBundleBrowser.AssetBundleDataSource
{
    /// <summary>
    /// Configuration parameters passed to <see cref="ABDataSource.BuildAssetBundles"/>.
    /// </summary>
    public partial class ABBuildInfo
    {
        public string outputDirectory { get; set; }
        public BuildAssetBundleOptions options { get; set; }
        public BuildTarget buildTarget { get; set; }
        public Action<string> onBuild { get; set; }
    }

    /// <summary>
    /// Extensible data source contract supplying AssetBundle definitions and build execution to AssetBundle Browser.
    /// Concrete implementations declaring <c>public static List&lt;ABDataSource&gt; CreateDataSources()</c>
    /// are discovered automatically.
    /// </summary>
    public partial interface ABDataSource
    {
        string Name { get; }
        string ProviderName { get; }
        bool CanSpecifyBuildTarget { get; }
        bool CanSpecifyBuildOutputDirectory { get; }
        bool CanSpecifyBuildOptions { get; }

        string[] GetAssetPathsFromAssetBundle(string assetBundleName);
        string GetAssetBundleName(string assetPath);
        string GetImplicitAssetBundleName(string assetPath);
        string[] GetAllAssetBundleNames();
        bool IsReadOnly();
        void SetAssetBundleNameAndVariant(string assetPath, string bundleName, string variantName);
        void RemoveUnusedAssetBundleNames();
        bool BuildAssetBundles(ABBuildInfo info);
    }
}
