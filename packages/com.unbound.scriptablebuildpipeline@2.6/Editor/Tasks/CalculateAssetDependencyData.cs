using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;

namespace UnityEditor.Build.Pipeline.Tasks
{
    [Serializable]
    internal class ObjectDependencyInfo
    {
        public ObjectIdentifier Object;
        public List<ObjectIdentifier> Dependencies;
    }

    public class CalculateAssetDependencyData : IBuildTask
    {
        public int Version => 8;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In)]
        private IBuildContent m_Content;

        [InjectContext(ContextUsage.InOut, true)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.InOut, true)]
        private IObjectDependencyData m_ObjectDependencyData;

        [InjectContext(ContextUsage.In, true)]
        private IBuildLogger m_Log;

        public CalculateAssetDependencyData()
        {
        }

        public ReturnCode Run()
        {
            if (m_DependencyData == null)
                m_DependencyData = new BuildDependencyData();

            if (m_ObjectDependencyData == null)
                m_ObjectDependencyData = new ObjectDependencyData();

            m_DependencyData.GlobalUsage |= ContentBuildInterface.GetGlobalUsageFromGraphicsSettings();

            if (m_Content.Assets == null || m_Content.Assets.Count == 0)
                return ReturnCode.SuccessNotRun;

            var bundleContent = m_Content as IBundleBuildContent;
            var target = m_Parameters.Target;
            var typeDb = m_Parameters.ScriptInfo;
            bool nonRecursive = m_Parameters.NonRecursiveDependencies;
            var explicitAssetGuids = PlayerDependencyHelper.CollectExplicitBundleAssetGuids(m_Content);
            var bdd = m_DependencyData as BuildDependencyData;
            var validLocalIdsByGuid = bdd?.ValidLocalIdsCache ?? new Dictionary<GUID, HashSet<long>>();
            var directDepCache = bdd?.DirectDependenciesCache ?? new Dictionary<ObjectIdentifier, ObjectIdentifier[]>();

            for (int i = 0; i < m_Content.Assets.Count; i++)
            {
                GUID asset = m_Content.Assets[i];
                if (m_DependencyData.AssetInfo.ContainsKey(asset))
                    continue;

                string path = AssetDatabase.GUIDToAssetPath(asset.ToString());
                var included = ContentBuildInterface.GetPlayerObjectIdentifiersInAsset(asset, target)
                    ?? Array.Empty<ObjectIdentifier>();
                if (!validLocalIdsByGuid.ContainsKey(asset))
                {
                    var ownIds = new HashSet<long>();
                    for (int k = 0; k < included.Length; k++)
                        ownIds.Add(included[k].localIdentifierInFile);
                    validLocalIdsByGuid[asset] = ownIds;
                }

                var referenced = PlayerDependencyHelper.CollectAssetDependencies(
                    included,
                    target,
                    typeDb,
                    nonRecursive,
                    explicitAssetGuids,
                    validLocalIdsByGuid,
                    directDepCache,
                    out var localImplicit);

                if (localImplicit != null && bdd != null)
                    bdd.LocalImplicitReferences[asset] = localImplicit;

                string address = path ?? string.Empty;
                if (bundleContent != null && bundleContent.Addresses.TryGetValue(asset, out var customAddr) && !string.IsNullOrEmpty(customAddr))
                    address = customAddr;

                var refList = new List<ObjectIdentifier>(referenced);
                var loadInfo = new AssetLoadInfo
                {
                    asset = asset,
                    address = address,
                    includedObjects = new List<ObjectIdentifier>(included),
                    referencedObjects = refList
                };

                var usageSet = new BuildUsageTagSet();
                if (included.Length > 0)
                {
                    ContentBuildInterface.CalculateBuildUsageTags(
                        included,
                        referenced,
                        m_DependencyData.GlobalUsage,
                        usageSet,
                        m_DependencyData.DependencyUsageCache);
                }

                m_DependencyData.AssetInfo[asset] = loadInfo;
                m_DependencyData.AssetUsage[asset] = usageSet;
                m_DependencyData.DependencyHash[asset] = HashingMethods.Calculate(asset, included, referenced).ToHash128();

                for (int j = 0; j < included.Length; j++)
                {
                    if (!m_ObjectDependencyData.ObjectDependencyMap.ContainsKey(included[j]))
                        m_ObjectDependencyData.ObjectDependencyMap[included[j]] = refList;
                }
            }

            return ReturnCode.Success;
        }
    }
}
