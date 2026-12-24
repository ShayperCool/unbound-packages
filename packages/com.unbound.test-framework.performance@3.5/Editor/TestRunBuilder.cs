// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Unity.PerformanceTesting.Data;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.TestTools;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

[assembly: PrebuildSetup(typeof(Unity.PerformanceTesting.Editor.TestRunBuilder))]
[assembly: PostBuildCleanup(typeof(Unity.PerformanceTesting.Editor.TestRunBuilder))]

namespace Unity.PerformanceTesting.Editor
{
    internal class TestRunBuilder : IPrebuildSetup, IPostBuildCleanup, IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        private const string ResourcesDir = "Assets/Resources";
        private const string RunInfoAssetPath = "Assets/Resources/PerformanceTestRunInfo.json";
        private const string RunSettingsAssetPath = "Assets/Resources/PerformanceTestRunSettings.json";

        private static bool s_CreatedResourcesDirectory;

        public int callbackOrder => 0;

        public void Setup()
        {
            var run = BuildRunMetadata();
            var settings = BuildRunSettings();

            PlayerPrefs.SetString(ResourcesLoader.RunPlayerPrefsKey, JsonUtility.ToJson(run));
            PlayerPrefs.SetString(ResourcesLoader.SettingsPlayerPrefsKey, JsonUtility.ToJson(settings));
            PlayerPrefs.Save();

            RunSettings.Instance = settings;
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            var run = BuildRunMetadata();
            var settings = BuildRunSettings();

            if (!Directory.Exists(ResourcesDir))
            {
                Directory.CreateDirectory(ResourcesDir);
                s_CreatedResourcesDirectory = true;
            }

            bool wroteAny = WriteIfChanged(RunInfoAssetPath, JsonUtility.ToJson(run));
            wroteAny |= WriteIfChanged(RunSettingsAssetPath, JsonUtility.ToJson(settings));

            if (wroteAny)
                AssetDatabase.Refresh();
        }

        public void Cleanup()
        {
            CleanupGeneratedResources();
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            CleanupGeneratedResources();
        }

        private static Run BuildRunMetadata()
        {
            var run = new Run
            {
                Date = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Editor = BuildEditorMetadata(),
                Player = BuildPlayerEditorMetadata(),
                Dependencies = CollectSortedDependencies(),
                Results = new List<PerformanceTestResult>()
            };

            return run;
        }

        private static Data.Editor BuildEditorMetadata()
        {
            var editor = new Data.Editor
            {
                Version = Application.unityVersion,
                Branch = TryInvokeInternalEditorString("GetUnityBuildBranch") ?? string.Empty,
                Changeset = TryInvokeInternalEditorChangeset() ?? string.Empty,
                Date = TryInvokeInternalEditorInt("GetUnityVersionDate")
            };
            return editor;
        }

        private static Player BuildPlayerEditorMetadata()
        {
            var group = EditorUserBuildSettings.selectedBuildTargetGroup;
            string scriptingBackend = string.Empty;
            if (group != BuildTargetGroup.Unknown)
            {
                try
                {
                    scriptingBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.FromBuildTargetGroup(group)).ToString();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"Failed to resolve scripting backend for build target group '{group}': {ex.Message}");
                    scriptingBackend = string.Empty;
                }
            }

            return new Player
            {
                GpuSkinning = PlayerSettings.gpuSkinning,
                BuildTarget = EditorUserBuildSettings.activeBuildTarget.ToString(),
                ScriptingBackend = scriptingBackend,
                AndroidTargetSdkVersion = PlayerSettings.Android.targetSdkVersion.ToString(),
                AndroidBuildSystem = EditorUserBuildSettings.androidBuildSystem.ToString(),
                StereoRenderingPath = PlayerSettings.stereoRenderingPath.ToString()
            };
        }

        private static List<string> CollectSortedDependencies()
        {
            var deps = new List<string>();
            try
            {
                var packages = PackageInfo.GetAllRegisteredPackages();
                if (packages != null)
                {
                    for (int i = 0; i < packages.Length; i++)
                    {
                        var pkg = packages[i];
                        if (pkg != null && !string.IsNullOrEmpty(pkg.name))
                            deps.Add($"{pkg.name}@{pkg.version}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to enumerate registered packages for performance test metadata: {ex.Message}");
            }

            deps.Sort(StringComparer.Ordinal);
            return deps;
        }

        private static RunSettings BuildRunSettings()
        {
            var settings = new RunSettings();
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "-performance-measurement-count", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(args[i + 1], out int parsed))
                {
                    settings.MeasurementCount = parsed;
                    break;
                }
            }
            return settings;
        }

        private static bool WriteIfChanged(string path, string content)
        {
            if (File.Exists(path))
            {
                string existing = File.ReadAllText(path);
                if (string.Equals(existing, content, StringComparison.Ordinal))
                    return false;
            }

            File.WriteAllText(path, content, new UTF8Encoding(false));
            return true;
        }

        private static void CleanupGeneratedResources()
        {
            bool deletedAny = DeleteFileWithMeta(RunInfoAssetPath);
            deletedAny |= DeleteFileWithMeta(RunSettingsAssetPath);

            if (s_CreatedResourcesDirectory && Directory.Exists(ResourcesDir))
            {
                if (Directory.GetFiles(ResourcesDir).Length == 0 && Directory.GetDirectories(ResourcesDir).Length == 0)
                {
                    Directory.Delete(ResourcesDir);
                    DeleteFileIfExists(ResourcesDir + ".meta");
                    deletedAny = true;
                }
                s_CreatedResourcesDirectory = false;
            }

            if (deletedAny)
                AssetDatabase.Refresh();
        }

        private static bool DeleteFileWithMeta(string path)
        {
            bool deleted = DeleteFileIfExists(path);
            deleted |= DeleteFileIfExists(path + ".meta");
            return deleted;
        }

        private static bool DeleteFileIfExists(string path)
        {
            if (!File.Exists(path))
                return false;

            File.Delete(path);
            return true;
        }

        private static string TryInvokeInternalEditorString(string methodName)
        {
            var mi = typeof(InternalEditorUtility).GetMethod(methodName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return mi != null ? mi.Invoke(null, null) as string : null;
        }

        private static int TryInvokeInternalEditorInt(string methodName)
        {
            var mi = typeof(InternalEditorUtility).GetMethod(methodName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (mi == null)
                return 0;

            object result = mi.Invoke(null, null);
            return result is int i ? i : 0;
        }

        private static string TryInvokeInternalEditorChangeset()
        {
            string full = TryInvokeInternalEditorString("GetFullUnityVersion");
            if (!string.IsNullOrEmpty(full))
            {
                int open = full.IndexOf('(');
                int close = full.IndexOf(')');
                if (open >= 0 && close > open + 1)
                    return full.Substring(open + 1, close - open - 1);
            }

            var mi = typeof(InternalEditorUtility).GetMethod("GetUnityRevision", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (mi != null)
            {
                object val = mi.Invoke(null, null);
                if (val is int rev)
                    return rev.ToString("x");
                if (val != null)
                    return val.ToString();
            }

            return string.Empty;
        }
    }
}
