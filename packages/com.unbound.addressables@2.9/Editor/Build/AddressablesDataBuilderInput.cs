#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;

namespace UnityEditor.AddressableAssets.Build
{
    public partial class AddressablesDataBuilderInput
    {
        public string PathSuffix;
        public string RuntimeCatalogFilename = "catalog.bin";
        public string RuntimeSettingsFilename = "settings.json";

        public AddressableAssetSettings AddressableSettings { get; }
        public bool DevelopmentBuild { get; set; }
        public string[] ExtraScriptingDefines { get; set; }
        public string PlayerVersion { get; set; }
        public AddressablesContentState PreviousContentState { get; set; }
        public FileRegistry Registry { get; } = new FileRegistry();
        public BuildTarget Target { get; }
        public BuildTargetGroup TargetGroup { get; }

        public AddressablesDataBuilderInput(AddressableAssetSettings settings)
            : this(settings, settings != null ? settings.PlayerBuildVersion : string.Empty)
        {
        }

        public AddressablesDataBuilderInput(AddressableAssetSettings settings, string playerBuildVersion)
        {
            AddressableSettings = settings;
            PlayerVersion = playerBuildVersion;
            Target = EditorUserBuildSettings.activeBuildTarget;
            TargetGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
        }

        public AddressablesDataBuilderInput(AddressableAssetSettings settings, string playerBuildVersion, IBuildSettingsProvider buildSettingsProvider)
            : this(settings, playerBuildVersion)
        {
        }

        public AddressablesDataBuilderInput(AddressableAssetSettings settings, IBuildSettingsProvider buildSettingsProvider)
            : this(settings)
        {
        }

        public AddressablesDataBuilderInput(AddressableAssetSettings settings, BuildPlayerOptions buildPlayerOptions)
            : this(settings)
        {
            Target = buildPlayerOptions.target;
            TargetGroup = buildPlayerOptions.targetGroup;
        }
    }
}
