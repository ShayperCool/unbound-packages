using System.Collections.Generic;
using System.Reflection;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class CalculateSceneDependencyData : IBuildTask
    {
        private static readonly FieldInfo s_SceneInfoReferencedObjectsField =
            typeof(SceneDependencyInfo).GetField("m_ReferencedObjects", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        public int Version => 7;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In)]
        private IBuildContent m_Content;

        [InjectContext(ContextUsage.InOut, true)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.In, true)]
        private IBuildLogger m_Log;

        public CalculateSceneDependencyData()
        {
        }

        public ReturnCode Run()
        {
            if (m_DependencyData == null)
                m_DependencyData = new BuildDependencyData();

            if (m_Content.Scenes == null || m_Content.Scenes.Count == 0)
                return ReturnCode.SuccessNotRun;

            var buildSettings = m_Parameters.GetContentBuildSettings();
            var target = m_Parameters.Target;
            var typeDb = m_Parameters.ScriptInfo;
            var globalUsage = m_DependencyData.GlobalUsage | ContentBuildInterface.GetGlobalUsageFromGraphicsSettings();
            var explicitAssetGuids = PlayerDependencyHelper.CollectExplicitBundleAssetGuids(m_Content);
            bool nonRecursive = m_Parameters.NonRecursiveDependencies && explicitAssetGuids.Count > 0;
            var bdd = m_DependencyData as BuildDependencyData;
            // When BuildDependencyData is used (or SceneDependencyInfo.m_ReferencedObjects can be updated),
            // fetch direct scene references and expand via cached BFS so both recursive and non-recursive
            // builds share directDepCache and accurately track local implicit ownership.
            // For custom IDependencyData implementations where SceneDependencyInfo cannot be rewritten,
            // fall back to DefaultDependencies so 2-hop local unbundled refs are never dropped.
            bool canStoreResolvedRefs = bdd != null || s_SceneInfoReferencedObjectsField != null;
            var depMode = canStoreResolvedRefs
                ? DependencyType.ValidReferences
                : DependencyType.DefaultDependencies;
            var validLocalIdsByGuid = bdd?.ValidLocalIdsCache ?? new Dictionary<GUID, HashSet<long>>();
            var directDepCache = bdd?.DirectDependenciesCache ?? new Dictionary<ObjectIdentifier, ObjectIdentifier[]>();

            for (int i = 0; i < m_Content.Scenes.Count; i++)
            {
                GUID sceneGuid = m_Content.Scenes[i];
                string scenePath = AssetDatabase.GUIDToAssetPath(sceneGuid.ToString());
                if (string.IsNullOrEmpty(scenePath))
                    continue;

                var usageSet = new BuildUsageTagSet();
                var depInfo = ContentBuildInterface.CalculatePlayerDependenciesForScene(
                    scenePath,
                    buildSettings,
                    usageSet,
                    m_DependencyData.DependencyUsageCache,
                    depMode);

                globalUsage |= depInfo.globalUsage;

                if (canStoreResolvedRefs)
                {
                    var resolvedRefs = PlayerDependencyHelper.CollectSceneDependencies(
                        depInfo.referencedObjects,
                        sceneGuid,
                        target,
                        typeDb,
                        nonRecursive,
                        explicitAssetGuids,
                        validLocalIdsByGuid,
                        directDepCache,
                        out var localImplicit);

                    if (bdd != null)
                    {
                        bdd.ResolvedSceneReferences[sceneGuid] = resolvedRefs;
                        if (localImplicit != null)
                            bdd.LocalImplicitReferences[sceneGuid] = localImplicit;
                    }

                    if (s_SceneInfoReferencedObjectsField != null)
                    {
                        object boxed = depInfo;
                        s_SceneInfoReferencedObjectsField.SetValue(boxed, resolvedRefs);
                        depInfo = (SceneDependencyInfo)boxed;
                    }

                    if (resolvedRefs.Length > 0)
                    {
                        ContentBuildInterface.CalculateBuildUsageTags(
                            resolvedRefs,
                            resolvedRefs,
                            globalUsage,
                            usageSet,
                            m_DependencyData.DependencyUsageCache);
                    }
                }

                m_DependencyData.SceneInfo[sceneGuid] = depInfo;
                m_DependencyData.SceneUsage[sceneGuid] = usageSet;
            }

            m_DependencyData.GlobalUsage = globalUsage;
            return ReturnCode.Success;
        }
    }
}
