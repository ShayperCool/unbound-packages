using System;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.WriteTypes
{
    [Obsolete("RawWriteOperation obsolete and no longer maintained.")]
    [Serializable]
    public class RawWriteOperation : IWriteOperation
    {
        public WriteCommand Command { get; set; }
        public BuildUsageTagSet UsageSet { get; set; }
        public BuildReferenceMap ReferenceMap { get; set; }
        public Hash128 DependencyHash { get; set; }

        public RawWriteOperation()
        {
        }

        public WriteResult Write(string outputFolder, BuildSettings settings, BuildUsageTagGlobal globalUsage)
        {
            return ContentBuildInterface.WriteSerializedFile(
                outputFolder,
                Command,
                settings,
                globalUsage,
                UsageSet,
                ReferenceMap);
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
                DependencyHash).ToHash128();
        }
    }
}
