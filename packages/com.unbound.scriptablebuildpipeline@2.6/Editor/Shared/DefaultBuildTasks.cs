using System;
using System.Collections.Generic;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Tasks;

namespace UnityEditor.Build.Pipeline
{
    public static class DefaultBuildTasks
    {
        public enum Preset
        {
            PlayerScriptsOnly = 0,
            AssetBundleCompatible = 1,
            AssetBundleBuiltInShaderExtraction = 2,
            AssetBundleShaderAndScriptExtraction = 3
        }

        public static IList<IBuildTask> Create(Preset preset)
        {
            switch (preset)
            {
                case Preset.PlayerScriptsOnly:
                    return new List<IBuildTask>
                    {
                        new SwitchToBuildPlatform(),
                        new BuildPlayerScripts(),
                        new PostScriptsCallback()
                    };

                case Preset.AssetBundleCompatible:
                    return CreateAssetBundlePipeline(includeBuiltIn: false, includeMonoScripts: false);

                case Preset.AssetBundleBuiltInShaderExtraction:
                    return CreateAssetBundlePipeline(includeBuiltIn: true, includeMonoScripts: false);

                case Preset.AssetBundleShaderAndScriptExtraction:
                    return CreateAssetBundlePipeline(includeBuiltIn: true, includeMonoScripts: true);

                default:
                    throw new ArgumentOutOfRangeException(nameof(preset), preset, "Unsupported DefaultBuildTasks.Preset value.");
            }
        }

        public static IList<IBuildTask> ContentFileCompatible()
        {
            return ContentFileCompatible(false);
        }

        public static IList<IBuildTask> ContentFileCompatible(bool useContentIdsForClusterName)
        {
            return new List<IBuildTask>
            {
                new SwitchToBuildPlatform(),
                new RebuildSpriteAtlasCache(),
                new BuildPlayerScripts(),
                new PostScriptsCallback(),
                new CalculateSceneDependencyData(),
                new CalculateCustomDependencyData(),
                new CalculateAssetDependencyData(),
                new StripUnusedSpriteSources(),
                new PostDependencyCallback(),
                new ClusterBuildLayout(useContentIdsForClusterName),
                new PostPackingCallback(),
                new WriteSerializedFiles(),
                new ArchiveAndCompressBundles(),
                new GenerateLinkXml(),
                new PostWritingCallback()
            };
        }

        private static List<IBuildTask> CreateAssetBundlePipeline(bool includeBuiltIn, bool includeMonoScripts)
        {
            var tasks = new List<IBuildTask>(22)
            {
                new SwitchToBuildPlatform(),
                new RebuildSpriteAtlasCache(),
                new BuildPlayerScripts(),
                new PostScriptsCallback(),
                new CalculateSceneDependencyData(),
                new CalculateCustomDependencyData(),
                new CalculateAssetDependencyData(),
                new StripUnusedSpriteSources()
            };

            if (includeBuiltIn)
                tasks.Add(new CreateBuiltInBundle("UnityBuiltInShaders"));
            if (includeMonoScripts)
                tasks.Add(new CreateMonoScriptBundle("UnityMonoScripts"));

            tasks.Add(new PostDependencyCallback());
            tasks.Add(new GenerateBundlePacking());

            if (includeBuiltIn || includeMonoScripts)
                tasks.Add(new UpdateBundleObjectLayout());

            tasks.Add(new GenerateBundleCommands());
            tasks.Add(new GenerateSubAssetPathMaps());
            tasks.Add(new GenerateBundleMaps());
            tasks.Add(new PostPackingCallback());
            tasks.Add(new WriteSerializedFiles());
            tasks.Add(new ArchiveAndCompressBundles());
            tasks.Add(new AppendBundleHash());
            tasks.Add(new GenerateLinkXml());
            tasks.Add(new PostWritingCallback());

            return tasks;
        }
    }
}
