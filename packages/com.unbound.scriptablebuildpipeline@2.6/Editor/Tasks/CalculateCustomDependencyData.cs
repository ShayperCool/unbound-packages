using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class CalculateCustomDependencyData : IBuildTask
    {
        public int Version => 2;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In)]
        private IBuildContent m_Content;

        [InjectContext(ContextUsage.InOut, true)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.InOut, true)]
        private IBundleBuildContent m_BundleContent;

        public CalculateCustomDependencyData()
        {
        }

        public ReturnCode Run()
        {
            if (m_DependencyData == null)
                m_DependencyData = new BuildDependencyData();

            if (m_Content.CustomAssets == null || m_Content.CustomAssets.Count == 0)
                return ReturnCode.SuccessNotRun;

            for (int i = 0; i < m_Content.CustomAssets.Count; i++)
            {
                var custom = m_Content.CustomAssets[i];
                custom.Processor?.Invoke(custom.Asset, this);
            }

            return ReturnCode.Success;
        }

        public void GetObjectIdentifiersAndTypesForSerializedFile(
            string path,
            out ObjectIdentifier[] objectIdentifiers,
            out Type[] types)
        {
            GetObjectIdentifiersAndTypesForSerializedFile(path, out objectIdentifiers, out types, default);
        }

        public void GetObjectIdentifiersAndTypesForSerializedFile(
            string path,
            out ObjectIdentifier[] objectIdentifiers,
            out Type[] types,
            BuildUsageTagGlobal additionalGlobalUsage)
        {
            BuildTarget target = m_Parameters != null ? m_Parameters.Target : EditorUserBuildSettings.activeBuildTarget;
            objectIdentifiers = ContentBuildInterface.GetPlayerObjectIdentifiersInSerializedFile(path, target)
                ?? Array.Empty<ObjectIdentifier>();
            types = ContentBuildInterface.GetTypeForObjects(objectIdentifiers)
                ?? Array.Empty<Type>();

            if (m_DependencyData != null)
                m_DependencyData.GlobalUsage |= additionalGlobalUsage;
        }

        public void CreateAssetEntryForObjectIdentifiers(
            ObjectIdentifier[] includedObjects,
            string path,
            string bundleName,
            string address,
            Type mainAssetType)
        {
            if (m_DependencyData == null)
                m_DependencyData = new BuildDependencyData();

            GUID assetGuid = HashingMethods.Calculate(path ?? string.Empty, bundleName ?? string.Empty, address ?? string.Empty).ToGUID();
            var included = includedObjects != null ? new List<ObjectIdentifier>(includedObjects) : new List<ObjectIdentifier>();

            BuildTarget target = m_Parameters != null ? m_Parameters.Target : EditorUserBuildSettings.activeBuildTarget;
            var typeDb = m_Parameters != null ? m_Parameters.ScriptInfo : null;
            var deps = includedObjects != null && includedObjects.Length > 0
                ? ContentBuildInterface.GetPlayerDependenciesForObjects(includedObjects, target, typeDb)
                : Array.Empty<ObjectIdentifier>();

            var assetInfo = new AssetLoadInfo
            {
                asset = assetGuid,
                address = address ?? path ?? string.Empty,
                includedObjects = included,
                referencedObjects = deps != null ? new List<ObjectIdentifier>(deps) : new List<ObjectIdentifier>()
            };

            m_DependencyData.AssetInfo[assetGuid] = assetInfo;
            var usageSet = new BuildUsageTagSet();
            if (includedObjects != null && includedObjects.Length > 0 && deps != null)
            {
                ContentBuildInterface.CalculateBuildUsageTags(
                    includedObjects,
                    deps,
                    m_DependencyData.GlobalUsage,
                    usageSet,
                    m_DependencyData.DependencyUsageCache);
            }
            m_DependencyData.AssetUsage[assetGuid] = usageSet;

            if (m_BundleContent != null && !string.IsNullOrEmpty(bundleName))
            {
                if (!m_BundleContent.BundleLayout.TryGetValue(bundleName, out var list))
                {
                    list = new List<GUID>();
                    m_BundleContent.BundleLayout[bundleName] = list;
                }
                if (!list.Contains(assetGuid))
                    list.Add(assetGuid);
                if (!string.IsNullOrEmpty(address))
                    m_BundleContent.Addresses[assetGuid] = address;
            }
        }
    }
}
