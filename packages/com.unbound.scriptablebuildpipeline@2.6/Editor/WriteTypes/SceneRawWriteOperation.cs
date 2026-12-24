using System;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.WriteTypes
{
    [Obsolete("SceneRawWriteOperation obsolete and no longer maintained.")]
    [Serializable]
    public class SceneRawWriteOperation : IWriteOperation
    {
        public WriteCommand Command { get; set; }
        public BuildUsageTagSet UsageSet { get; set; }
        public BuildReferenceMap ReferenceMap { get; set; }
        public Hash128 DependencyHash { get; set; }
        public string Scene { get; set; }
        public string ProcessedScene { get; set; }

        public SceneRawWriteOperation()
        {
        }

        public WriteResult Write(string outputFolder, BuildSettings settings, BuildUsageTagGlobal globalUsage)
        {
            return ContentBuildInterface.WriteSceneSerializedFile(
                outputFolder,
                Scene,
                ProcessedScene,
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
                Scene,
                ProcessedScene,
                Command?.internalName,
                Command?.fileName,
                Command?.serializeObjects,
                UsageSet?.GetHash128(),
                ReferenceMap?.GetHash128(),
                DependencyHash).ToHash128();
        }
    }
}
