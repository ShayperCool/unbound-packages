using System;
using System.IO;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEngine;
using UnityEngine.Build.Pipeline;

namespace UnityEditor.Build.Pipeline
{
    public static class CompatibilityBuildPipeline
    {
        public static CompatibilityAssetBundleManifest BuildAssetBundles(
            string outputPath,
            BuildAssetBundleOptions assetBundleOptions,
            BuildTarget targetPlatform)
        {
            var builds = ContentBuildInterface.GenerateAssetBundleBuilds();
            return BuildAssetBundles(outputPath, builds, assetBundleOptions, targetPlatform);
        }

        public static CompatibilityAssetBundleManifest BuildAssetBundles(
            string outputPath,
            AssetBundleBuild[] builds,
            BuildAssetBundleOptions assetBundleOptions,
            BuildTarget targetPlatform)
        {
            if (string.IsNullOrEmpty(outputPath))
                throw new ArgumentException("Output path cannot be null or empty.", nameof(outputPath));

            var group = BuildPipeline.GetBuildTargetGroup(targetPlatform);
            var parameters = new BundleBuildParameters(targetPlatform, group, outputPath);

            if ((assetBundleOptions & BuildAssetBundleOptions.UncompressedAssetBundle) != 0)
                parameters.BundleCompression = UnityEngine.BuildCompression.Uncompressed;
            else if ((assetBundleOptions & BuildAssetBundleOptions.ChunkBasedCompression) != 0)
                parameters.BundleCompression = UnityEngine.BuildCompression.LZ4;
            else
                parameters.BundleCompression = UnityEngine.BuildCompression.LZMA;

            if ((assetBundleOptions & BuildAssetBundleOptions.DisableWriteTypeTree) != 0)
                parameters.ContentBuildFlags |= ContentBuildFlags.DisableWriteTypeTree;

            if ((assetBundleOptions & BuildAssetBundleOptions.ForceRebuildAssetBundle) != 0)
                parameters.UseCache = false;

            if ((assetBundleOptions & BuildAssetBundleOptions.AppendHashToAssetBundleName) != 0)
                parameters.AppendHash = true;

            var content = new BundleBuildContent(builds ?? Array.Empty<AssetBundleBuild>());
            var returnCode = ContentPipeline.BuildAssetBundles(parameters, content, out IBundleBuildResults results);
            if (returnCode < ReturnCode.Success)
            {
                BuildLogger.LogError($"CompatibilityBuildPipeline.BuildAssetBundles failed with ReturnCode.{returnCode}.");
                return null;
            }

            var manifest = ScriptableObject.CreateInstance<CompatibilityAssetBundleManifest>();
            manifest.SetResults(results.BundleInfos);

            try
            {
                Directory.CreateDirectory(outputPath);
                string trimmed = outputPath.TrimEnd('/', '\\');
                string manifestName = Path.GetFileName(trimmed);
                if (string.IsNullOrEmpty(manifestName))
                    manifestName = "AssetBundles";
                string manifestPath = Path.Combine(outputPath, manifestName + ".manifest");
                File.WriteAllText(manifestPath, manifest.ToString());
            }
            catch (Exception ex)
            {
                BuildLogger.LogWarning($"Failed to write compatibility manifest text file: {ex.Message}");
            }

            return manifest;
        }
    }
}
