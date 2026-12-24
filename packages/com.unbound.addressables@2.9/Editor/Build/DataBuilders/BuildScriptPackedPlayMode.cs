#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.IO;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace UnityEditor.AddressableAssets.Build.DataBuilders
{
    [CreateAssetMenu(fileName = "BuildScriptPackedPlayMode.asset", menuName = "Addressables/Content Builders/Use Existing Build (requires built groups)")]
    [Serializable]
    public partial class BuildScriptPackedPlayMode : BuildScriptBase
    {
        public override string Name => "Use Existing Build (requires built groups)";

        public BuildScriptPackedPlayMode()
        {
        }

        public override bool CanBuildData<T>()
        {
            return typeof(T).IsAssignableFrom(typeof(AddressablesPlayModeBuildResult));
        }

        public override void ClearCachedData()
        {
        }

        public override bool IsDataBuilt()
        {
            return File.Exists(Path.Combine(Addressables.BuildPath, "settings.json"));
        }

        protected override TResult BuildDataImplementation<TResult>(AddressablesDataBuilderInput builderInput)
        {
            string settingsPath = Path.Combine(Addressables.BuildPath, builderInput?.RuntimeSettingsFilename ?? "settings.json");
            if (!File.Exists(settingsPath))
            {
                return AddressableAssetBuildResult.CreateResult<TResult>(
                    string.Empty,
                    0,
                    $"No existing Addressables build found at '{settingsPath}'. Run Build Player Content first.");
            }
            return AddressableAssetBuildResult.CreateResult<TResult>(settingsPath, 0, string.Empty);
        }
    }
}
