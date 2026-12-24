using UnityEditor.Build.Content;
using UnityEditor.Build.Player;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Interfaces
{
    public interface IBuildParameters : IContextObject
    {
        UnityEngine.BuildCompression BundleCompression { get; set; }
        string CacheServerHost { get; set; }
        int CacheServerPort { get; set; }
        ContentBuildFlags ContentBuildFlags { get; set; }
        BuildTargetGroup Group { get; set; }
        bool NonRecursiveDependencies { get; set; }
        TypeDB ScriptInfo { get; set; }
        ScriptCompilationOptions ScriptOptions { get; set; }
        string ScriptOutputFolder { get; set; }
        BuildTarget Target { get; set; }
        string TempOutputFolder { get; set; }
        bool UseCache { get; set; }
        bool WriteLinkXML { get; set; }

        UnityEngine.BuildCompression GetCompressionForIdentifier(string identifier);
        BuildSettings GetContentBuildSettings();
        string GetOutputFilePathForIdentifier(string identifier);
        ScriptCompilationSettings GetScriptCompilationSettings();
    }

    public interface IBundleBuildParameters : IBuildParameters
    {
        bool AppendHash { get; set; }
        bool ContiguousBundles { get; set; }
        bool DisableVisibleSubAssetRepresentations { get; set; }
    }
}
