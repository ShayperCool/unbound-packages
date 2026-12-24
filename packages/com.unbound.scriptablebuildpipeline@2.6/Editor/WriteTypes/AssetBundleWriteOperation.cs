using System;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.WriteTypes
{
    [Serializable]
    public class AssetBundleWriteOperation : IWriteOperation
    {
        public WriteCommand Command { get; set; }
        public BuildUsageTagSet UsageSet { get; set; }
        public BuildReferenceMap ReferenceMap { get; set; }
        public Hash128 DependencyHash { get; set; }
        public AssetBundleInfo Info { get; set; }

        public AssetBundleWriteOperation()
        {
        }

        public WriteResult Write(string outputFolder, BuildSettings settings, BuildUsageTagGlobal globalUsage)
        {
            return ContentBuildInterface.WriteSerializedFile(
                outputFolder,
                NormalizeCommand(Command),
                settings,
                globalUsage,
                UsageSet,
                ReferenceMap,
                Info);
        }

        internal static WriteCommand NormalizeCommand(WriteCommand cmd)
        {
            if (cmd == null) return null;
            string fn = cmd.fileName;
            if (!string.IsNullOrEmpty(fn) && (fn.IndexOf('/') >= 0 || fn.IndexOf('\\') >= 0))
            {
                int sep = fn.LastIndexOfAny(new[] { '/', '\\' });
                string leaf = sep >= 0 ? fn.Substring(sep + 1) : fn;
                string internalName = !string.IsNullOrEmpty(cmd.internalName) && cmd.internalName.StartsWith("archive:/", StringComparison.Ordinal)
                    ? cmd.internalName
                    : (fn.StartsWith("archive:/", StringComparison.Ordinal) ? fn : cmd.internalName);
                return new WriteCommand
                {
                    fileName = leaf,
                    internalName = internalName,
                    serializeObjects = cmd.serializeObjects
                };
            }
            return cmd;
        }

        public Hash128 GetHash128()
        {
            return GetHash128(null);
        }

        public Hash128 GetHash128(IBuildLogger log)
        {
            return HashingMethods.Calculate(
                Command?.internalName,
                Command?.fileName,
                Command?.serializeObjects,
                UsageSet?.GetHash128(),
                ReferenceMap?.GetHash128(),
                DependencyHash,
                Info?.bundleName,
                Info?.bundleAssets).ToHash128();
        }
    }
}
