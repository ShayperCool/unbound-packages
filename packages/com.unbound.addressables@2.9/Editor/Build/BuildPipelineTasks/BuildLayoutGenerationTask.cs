#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor.AddressableAssets.Build.DataBuilders;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Pipeline;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace UnityEditor.AddressableAssets.Build.BuildPipelineTasks
{
    public partial class BuildLayoutGenerationTask : IBuildTask
    {
        public Dictionary<string, string> BundleNameRemap { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
        public int Version => 1;

        [InjectContext(ContextUsage.In, true)]
        private IBundleBuildResults m_Results;

        public BuildLayoutGenerationTask()
        {
        }

        public static void GenerateErrorReport(string error, AddressableAssetsBuildContext aaContext, AddressablesContentState previousContentState)
        {
            if (!string.IsNullOrEmpty(error))
                Debug.LogError($"Addressables Build Error: {error}");
        }

        public ReturnCode Run()
        {
            if (!ProjectConfigData.GenerateBuildLayout)
                return ReturnCode.SuccessNotRun;

            try
            {
                string reportDir = Addressables.BuildReportPath;
                Directory.CreateDirectory(reportDir);
                string timestamp = DateTime.UtcNow.ToString("yyyy.MM.dd.HH.mm.ss");
                string reportPath = Path.Combine(reportDir, $"buildlayout_{timestamp}.json").Replace('\\', '/');

                var sb = new StringBuilder(512);
                sb.Append("{\n  \"BuildTarget\": \"").Append(EditorUserBuildSettings.activeBuildTarget).Append("\",\n");
                sb.Append("  \"Bundles\": [\n");
                int idx = 0;
                if (m_Results?.BundleInfos != null)
                {
                    foreach (var kvp in m_Results.BundleInfos)
                    {
                        if (idx++ > 0) sb.Append(",\n");
                        string mapped = BundleNameRemap != null && BundleNameRemap.TryGetValue(kvp.Key, out var r) ? r : kvp.Key;
                        sb.Append("    {\"InternalName\": \"").Append(kvp.Key.Replace("\\", "\\\\").Replace("\"", "\\\""))
                          .Append("\", \"Name\": \"").Append(mapped.Replace("\\", "\\\\").Replace("\"", "\\\""))
                          .Append("\", \"Hash\": \"").Append(kvp.Value.Hash)
                          .Append("\", \"Crc\": ").Append(kvp.Value.Crc).Append("}");
                    }
                }
                sb.Append("\n  ]\n}\n");
                File.WriteAllText(reportPath, sb.ToString(), new UTF8Encoding(false));
                ProjectConfigData.AddBuildReportFilePath(reportPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to write Addressables build layout report: {ex.Message}");
            }

            return ReturnCode.Success;
        }
    }
}
