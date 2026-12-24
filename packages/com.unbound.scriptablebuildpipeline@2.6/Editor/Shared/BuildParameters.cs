using System;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEditor.Build.Player;
using UnityEngine;

namespace UnityEditor.Build.Pipeline
{
    [Serializable]
    public class BuildParameters : IBuildParameters
    {
        public BuildTarget Target { get; set; }
        public BuildTargetGroup Group { get; set; }
        public string OutputFolder { get; set; }
        public string TempOutputFolder { get; set; }
        public string ScriptOutputFolder { get; set; }
        public TypeDB ScriptInfo { get; set; }
        public ContentBuildFlags ContentBuildFlags { get; set; }
        public ScriptCompilationOptions ScriptOptions { get; set; }
        public UnityEngine.BuildCompression BundleCompression { get; set; }
        public bool UseCache { get; set; }
        public string CacheServerHost { get; set; }
        public int CacheServerPort { get; set; }
        public bool NonRecursiveDependencies { get; set; }
        public bool WriteLinkXML { get; set; }

        internal BuildParameters()
        {
            TempOutputFolder = ContentPipeline.kTempBuildPath;
            ScriptOutputFolder = ContentPipeline.kScriptBuildPath;
            ContentBuildFlags = ContentBuildFlags.None;
            ScriptOptions = ScriptCompilationOptions.None;
            BundleCompression = UnityEngine.BuildCompression.LZMA;
            UseCache = true;
            CacheServerHost = ScriptableBuildPipeline.CacheServerHost ?? string.Empty;
            CacheServerPort = ScriptableBuildPipeline.CacheServerPort;
            NonRecursiveDependencies = true;
            WriteLinkXML = false;
        }

        public BuildParameters(BuildTarget target, BuildTargetGroup group, string outputFolder)
            : this()
        {
            if (string.IsNullOrEmpty(outputFolder))
                throw new ArgumentException("Output folder cannot be null or empty.", nameof(outputFolder));

            Target = target;
            Group = group;
            OutputFolder = outputFolder;
        }

        public virtual UnityEngine.BuildCompression GetCompressionForIdentifier(string identifier)
        {
            return BundleCompression;
        }

        public virtual string GetOutputFilePathForIdentifier(string identifier)
        {
            string folder = (OutputFolder ?? string.Empty).Replace('\\', '/').TrimEnd('/');
            string id = (identifier ?? string.Empty).Replace('\\', '/').TrimStart('/');
            if (string.IsNullOrEmpty(folder))
                return id;
            if (string.IsNullOrEmpty(id))
                return folder;
            return folder + "/" + id;
        }

        public virtual BuildSettings GetContentBuildSettings()
        {
            return new BuildSettings
            {
                target = Target,
                group = Group,
                typeDB = ScriptInfo,
                buildFlags = ContentBuildFlags
            };
        }

        public virtual ScriptCompilationSettings GetScriptCompilationSettings()
        {
            return new ScriptCompilationSettings
            {
                target = Target,
                group = Group,
                options = ScriptOptions
            };
        }
    }

    [Serializable]
    public class BundleBuildParameters : BuildParameters, IBundleBuildParameters
    {
        public bool AppendHash { get; set; }
        public bool ContiguousBundles { get; set; }
        public bool DisableVisibleSubAssetRepresentations { get; set; }

        public BundleBuildParameters()
        {
            AppendHash = false;
            ContiguousBundles = true;
            DisableVisibleSubAssetRepresentations = false;
        }

        public BundleBuildParameters(BuildTarget target, BuildTargetGroup group, string outputFolder)
            : base(target, group, outputFolder)
        {
            AppendHash = false;
            ContiguousBundles = true;
            DisableVisibleSubAssetRepresentations = false;
        }
    }
}
