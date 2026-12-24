#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline;
using UnityEditor.Build.Player;
using UnityEngine;

namespace UnityEditor.AddressableAssets.Build.DataBuilders
{
    public partial class AddressableAssetsBundleBuildParameters : BundleBuildParameters
    {
        private readonly AddressableAssetSettings m_Settings;
        private readonly Dictionary<string, string> m_BundleToAssetGroup;
        private readonly AddressablesDataBuilderInput m_BuilderInput;

        public AddressableAssetsBundleBuildParameters(
            AddressableAssetSettings aaSettings,
            Dictionary<string, string> bundleToAssetGroup,
            AddressablesDataBuilderInput builderInput,
            string outputFolder)
            : base(
                builderInput != null ? builderInput.Target : EditorUserBuildSettings.activeBuildTarget,
                builderInput != null ? builderInput.TargetGroup : EditorUserBuildSettings.selectedBuildTargetGroup,
                outputFolder)
        {
            m_Settings = aaSettings;
            m_BundleToAssetGroup = bundleToAssetGroup;
            m_BuilderInput = builderInput;
            ApplySettings(aaSettings);
        }

        public AddressableAssetsBundleBuildParameters(
            AddressableAssetSettings aaSettings,
            Dictionary<string, string> bundleToAssetGroup,
            BuildTarget target,
            BuildTargetGroup group,
            string outputFolder)
            : base(target, group, outputFolder)
        {
            m_Settings = aaSettings;
            m_BundleToAssetGroup = bundleToAssetGroup;
            ApplySettings(aaSettings);
        }

        private void ApplySettings(AddressableAssetSettings aaSettings)
        {
            if (aaSettings == null)
                return;
            ContiguousBundles = aaSettings.ContiguousBundles;
            NonRecursiveDependencies = aaSettings.NonRecursiveBuilding;
            if (aaSettings.m_StripUnityVersionFromBundleBuild)
                ContentBuildFlags |= ContentBuildFlags.StripUnityVersion;
            if (m_BuilderInput != null && m_BuilderInput.DevelopmentBuild)
                ContentBuildFlags |= ContentBuildFlags.DevelopmentBuild;
        }

        public override UnityEngine.BuildCompression GetCompressionForIdentifier(string identifier)
        {
            if (m_Settings != null && m_BundleToAssetGroup != null && !string.IsNullOrEmpty(identifier)
                && m_BundleToAssetGroup.TryGetValue(identifier, out var groupGuid)
                && !string.IsNullOrEmpty(groupGuid))
            {
                var group = m_Settings.FindGroup(g => g != null && string.Equals(g.Guid, groupGuid, StringComparison.Ordinal));
                var schema = group?.GetSchema<BundledAssetGroupSchema>();
                if (schema != null)
                    return schema.GetBuildCompressionForBundle(identifier);
            }
            return UnityEngine.BuildCompression.LZ4;
        }

        public override ScriptCompilationSettings GetScriptCompilationSettings()
        {
            var scs = base.GetScriptCompilationSettings();
            if (m_BuilderInput != null)
            {
                if (m_BuilderInput.DevelopmentBuild)
                    scs.options |= ScriptCompilationOptions.DevelopmentBuild;
                if (m_BuilderInput.ExtraScriptingDefines != null && m_BuilderInput.ExtraScriptingDefines.Length > 0)
                    scs.extraScriptingDefines = m_BuilderInput.ExtraScriptingDefines;
            }
            return scs;
        }
    }
}
