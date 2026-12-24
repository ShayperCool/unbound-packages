#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.AddressableAssets;

public partial class AddressablesPlayerBuildProcessor : BuildPlayerProcessor
{
    internal const string kBuildAddressablesWithPlayerBuildPrefKey = "Addressables.BuildAddressablesWithPlayerBuild";

    public static Func<AddressableAssetSettings, AddressablesPlayerBuildResult> BuildAddressablesOverride { get; set; }

    public override int callbackOrder => 1;

    public AddressablesPlayerBuildProcessor()
    {
    }

    internal static bool HasPlayerDataBuilder(AddressableAssetSettings settings)
    {
        if (settings == null)
            return false;
        if (settings.ActivePlayerDataBuilder != null)
            return true;
        var builders = settings.DataBuilders;
        if (builders != null)
        {
            for (int i = 0; i < builders.Count; i++)
            {
                if (builders[i] is IDataBuilder candidate && candidate.CanBuildData<AddressablesPlayerBuildResult>())
                    return true;
            }
        }
        return false;
    }

    internal static bool ShouldBuildAddressablesWithPlayer(AddressableAssetSettings settings)
    {
        if (settings == null)
            return false;

        switch (settings.BuildAddressablesWithPlayerBuild)
        {
            case AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer:
                return false;

            case AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer:
                return true;

            case AddressableAssetSettings.PlayerBuildOption.PreferencesValue:
            default:
                if (!EditorPrefs.GetBool(kBuildAddressablesWithPlayerBuildPrefKey, true))
                    return false;
                if (BuildAddressablesOverride == null && !HasPlayerDataBuilder(settings))
                {
                    Debug.LogWarning("AddressablesPlayerBuildProcessor: skipping automatic Addressables content build (BuildAddressablesWithPlayerBuild=PreferencesValue, no active player data builder configured).");
                    return false;
                }
                return true;
        }
    }

    public override void PrepareForBuild(BuildPlayerContext buildPlayerContext)
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
            return;

        if (ShouldBuildAddressablesWithPlayer(settings))
        {
            AddressablesPlayerBuildResult result;
            if (BuildAddressablesOverride != null)
            {
                result = BuildAddressablesOverride(settings);
            }
            else
            {
                var input = new AddressablesDataBuilderInput(settings, buildPlayerContext.BuildPlayerOptions);
                AddressableAssetSettings.BuildPlayerContent(out result, input);
            }

            if (result != null && !string.IsNullOrEmpty(result.Error))
            {
                throw new BuildFailedException($"Addressables content build failed: {result.Error}");
            }
        }

        string buildPath = Addressables.BuildPath;
        if (Directory.Exists(buildPath))
        {
            buildPlayerContext.AddAdditionalPathToStreamingAssets(buildPath, Addressables.StreamingAssetsSubFolder);
            int bundleCount = Directory.GetFiles(buildPath, "*.bundle", SearchOption.AllDirectories).Length;
            Debug.Log($"AddressablesPlayerBuildProcessor: staged '{buildPath}' -> StreamingAssets/{Addressables.StreamingAssetsSubFolder} ({bundleCount} bundles)");
        }
    }
}
