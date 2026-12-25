using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Player;

namespace UnityEditor.Build.Pipeline.Utilities
{
    internal static class ValidationMethods
    {
        public enum Status
        {
            Invalid = 0,
            Asset = 1,
            Scene = 2
        }

        public static Status ValidAsset(GUID asset)
        {
            if (asset.Empty())
                return Status.Invalid;

            string path = AssetDatabase.GUIDToAssetPath(asset.ToString());
            if (string.IsNullOrEmpty(path))
                return Status.Invalid;

            if (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                return Status.Scene;

            if (AssetDatabase.IsValidFolder(path))
                return Status.Invalid;

            return Status.Asset;
        }
    }

    internal static class PlayerDependencyHelper
    {
        public static HashSet<GUID> CollectExplicitBundleAssetGuids(IBuildContent content)
        {
            var guids = new HashSet<GUID>();
            if (content is IBundleBuildContent bundleContent && bundleContent.BundleLayout != null)
            {
                foreach (var kvp in bundleContent.BundleLayout)
                {
                    var list = kvp.Value;
                    if (list == null)
                        continue;
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (!list[i].Empty())
                            guids.Add(list[i]);
                    }
                }
            }
            return guids;
        }

        public static IReadOnlyList<ObjectIdentifier> GetSceneReferencedObjects(IDependencyData depData, GUID sceneGuid)
        {
            if (depData is BuildDependencyData bdd
                && bdd.ResolvedSceneReferences != null
                && bdd.ResolvedSceneReferences.TryGetValue(sceneGuid, out var resolved))
            {
                return resolved;
            }
            if (depData != null && depData.SceneInfo != null && depData.SceneInfo.TryGetValue(sceneGuid, out var info))
                return info.referencedObjects;
            return Array.Empty<ObjectIdentifier>();
        }

        public static bool IsValidPlayerObject(
            ObjectIdentifier obj,
            BuildTarget target,
            Dictionary<GUID, HashSet<long>> validLocalIdsByGuid,
            bool allowUnresolvedAsset)
        {
            if (obj.fileType == FileType.NonAssetType)
                return true;
            if (obj.guid.Empty())
                return false;

            if (!validLocalIdsByGuid.TryGetValue(obj.guid, out var validIds))
            {
                validIds = new HashSet<long>();
                var playerObjs = ContentBuildInterface.GetPlayerObjectIdentifiersInAsset(obj.guid, target);
                if (playerObjs != null)
                {
                    for (int i = 0; i < playerObjs.Length; i++)
                        validIds.Add(playerObjs[i].localIdentifierInFile);
                }
                validLocalIdsByGuid[obj.guid] = validIds;
            }

            if (validIds.Contains(obj.localIdentifierInFile))
                return true;

            // DefaultAsset fallback (localId 102900000 only): inspector did not enumerate typed
            // sub-objects (e.g. .exr/.hdr baked reflection probe cubemaps with localId 8900000,
            // binary LightingData.asset with 112000000, or managed plugin DLL MonoScripts).
            // Allow those references through while still rejecting editor-only PrefabAsset (100100000).
            if (validIds.Count == 1 && validIds.Contains(102900000L))
                return obj.localIdentifierInFile != 100100000L;

            if (ContentBuildInterface.GetTypeForObject(obj) == typeof(MonoScript))
                return true;

            if (validIds.Count == 0)
                return allowUnresolvedAsset;

            return false;
        }

        public static ObjectIdentifier[] CollectAssetDependencies(
            ObjectIdentifier[] rootObjects,
            BuildTarget target,
            TypeDB typeDb,
            bool nonRecursive,
            HashSet<GUID> explicitAssetGuids,
            Dictionary<GUID, HashSet<long>> validLocalIdsByGuid,
            Dictionary<ObjectIdentifier, ObjectIdentifier[]> directDepCache,
            out HashSet<ObjectIdentifier> localImplicitObjects)
        {
            localImplicitObjects = null;
            if (rootObjects == null || rootObjects.Length == 0)
                return Array.Empty<ObjectIdentifier>();

            bool hasExplicitBoundary = explicitAssetGuids != null && explicitAssetGuids.Count > 0;
            if (!hasExplicitBoundary)
            {
                var raw = ContentBuildInterface.GetPlayerDependenciesForObjects(
                    rootObjects,
                    target,
                    typeDb,
                    DependencyType.DefaultDependencies) ?? Array.Empty<ObjectIdentifier>();
                return FilterValidPlayerObjects(raw, target, validLocalIdsByGuid);
            }

            var roots = new HashSet<ObjectIdentifier>(rootObjects);
            var collected = new HashSet<ObjectIdentifier>();
            var implicitQueue = new Queue<ObjectIdentifier>();
            var boundaryExplicitQueue = !nonRecursive ? new Queue<ObjectIdentifier>() : null;
            var localImplicit = !nonRecursive ? new HashSet<ObjectIdentifier>() : null;
            var singleObjBuf = new ObjectIdentifier[1];

            var directFromRoots = ContentBuildInterface.GetPlayerDependenciesForObjects(
                rootObjects,
                target,
                typeDb,
                DependencyType.ValidReferences) ?? Array.Empty<ObjectIdentifier>();

            ProcessDirectDeps(
                directFromRoots,
                roots,
                collected,
                implicitQueue,
                boundaryExplicitQueue,
                localImplicit,
                recordLocalImplicit: !nonRecursive,
                target,
                explicitAssetGuids,
                validLocalIdsByGuid);

            // Phase 1: traverse through unbundled (implicit) assets, stopping at explicit bundle boundaries.
            while (implicitQueue.Count > 0)
            {
                var cur = implicitQueue.Dequeue();
                var direct = GetDirectDependenciesCached(cur, singleObjBuf, target, typeDb, directDepCache);
                ProcessDirectDeps(
                    direct,
                    roots,
                    collected,
                    implicitQueue,
                    boundaryExplicitQueue,
                    localImplicit,
                    recordLocalImplicit: !nonRecursive,
                    target,
                    explicitAssetGuids,
                    validLocalIdsByGuid);
            }

            // Phase 2 (recursive mode only): continue traversing past explicit bundle boundaries so
            // AssetLoadInfo.referencedObjects / usage tags stay recursive while localImplicitObjects
            // tracks only what this bundle actually owns without crossing into other explicit bundles.
            if (!nonRecursive && boundaryExplicitQueue != null)
            {
                while (boundaryExplicitQueue.Count > 0)
                {
                    var cur = boundaryExplicitQueue.Dequeue();
                    var direct = GetDirectDependenciesCached(cur, singleObjBuf, target, typeDb, directDepCache);
                    ProcessDirectDeps(
                        direct,
                        roots,
                        collected,
                        boundaryExplicitQueue,
                        boundaryExplicitQueue,
                        localImplicit: null,
                        recordLocalImplicit: false,
                        target,
                        explicitAssetGuids,
                        validLocalIdsByGuid);
                }
                localImplicitObjects = localImplicit;
            }

            if (collected.Count == 0)
                return Array.Empty<ObjectIdentifier>();

            var result = new ObjectIdentifier[collected.Count];
            collected.CopyTo(result);
            Array.Sort(result);
            return result;
        }

        public static ObjectIdentifier[] CollectSceneDependencies(
            IReadOnlyList<ObjectIdentifier> directSceneRefs,
            GUID sceneGuid,
            BuildTarget target,
            TypeDB typeDb,
            bool nonRecursive,
            HashSet<GUID> explicitAssetGuids,
            Dictionary<GUID, HashSet<long>> validLocalIdsByGuid,
            Dictionary<ObjectIdentifier, ObjectIdentifier[]> directDepCache,
            out HashSet<ObjectIdentifier> localImplicitObjects)
        {
            localImplicitObjects = null;
            if (directSceneRefs == null || directSceneRefs.Count == 0)
                return Array.Empty<ObjectIdentifier>();

            var roots = new HashSet<ObjectIdentifier>();
            var collected = new HashSet<ObjectIdentifier>();
            var implicitQueue = new Queue<ObjectIdentifier>();
            bool hasExplicitBoundary = explicitAssetGuids != null && explicitAssetGuids.Count > 0;
            var boundaryExplicitQueue = (!nonRecursive && hasExplicitBoundary) ? new Queue<ObjectIdentifier>() : null;
            var localImplicit = (!nonRecursive && hasExplicitBoundary) ? new HashSet<ObjectIdentifier>() : null;
            var singleObjBuf = new ObjectIdentifier[1];

            for (int i = 0; i < directSceneRefs.Count; i++)
            {
                var dep = directSceneRefs[i];
                if (dep.fileType != FileType.NonAssetType && dep.guid == sceneGuid)
                    continue;
                if (!IsValidPlayerObject(dep, target, validLocalIdsByGuid, allowUnresolvedAsset: false))
                    continue;
                if (collected.Add(dep))
                {
                    if (dep.fileType == FileType.NonAssetType)
                        continue;
                    bool isExplicitOther = hasExplicitBoundary && explicitAssetGuids.Contains(dep.guid);
                    if (!isExplicitOther)
                    {
                        localImplicit?.Add(dep);
                        implicitQueue.Enqueue(dep);
                    }
                    else if (!nonRecursive)
                    {
                        boundaryExplicitQueue?.Enqueue(dep);
                    }
                }
            }

            while (implicitQueue.Count > 0)
            {
                var cur = implicitQueue.Dequeue();
                var direct = GetDirectDependenciesCached(cur, singleObjBuf, target, typeDb, directDepCache);
                ProcessDirectDeps(
                    direct,
                    roots,
                    collected,
                    implicitQueue,
                    boundaryExplicitQueue,
                    localImplicit,
                    recordLocalImplicit: localImplicit != null,
                    target,
                    explicitAssetGuids,
                    validLocalIdsByGuid);
            }

            if (!nonRecursive && boundaryExplicitQueue != null)
            {
                while (boundaryExplicitQueue.Count > 0)
                {
                    var cur = boundaryExplicitQueue.Dequeue();
                    var direct = GetDirectDependenciesCached(cur, singleObjBuf, target, typeDb, directDepCache);
                    ProcessDirectDeps(
                        direct,
                        roots,
                        collected,
                        boundaryExplicitQueue,
                        boundaryExplicitQueue,
                        localImplicit: null,
                        recordLocalImplicit: false,
                        target,
                        explicitAssetGuids,
                        validLocalIdsByGuid);
                }
                localImplicitObjects = localImplicit;
            }

            if (collected.Count == 0)
                return Array.Empty<ObjectIdentifier>();

            var result = new ObjectIdentifier[collected.Count];
            collected.CopyTo(result);
            Array.Sort(result);
            return result;
        }

        private static ObjectIdentifier[] GetDirectDependenciesCached(
            ObjectIdentifier cur,
            ObjectIdentifier[] singleObjBuf,
            BuildTarget target,
            TypeDB typeDb,
            Dictionary<ObjectIdentifier, ObjectIdentifier[]> directDepCache)
        {
            if (!directDepCache.TryGetValue(cur, out var direct))
            {
                singleObjBuf[0] = cur;
                direct = ContentBuildInterface.GetPlayerDependenciesForObjects(
                    singleObjBuf,
                    target,
                    typeDb,
                    DependencyType.ValidReferences) ?? Array.Empty<ObjectIdentifier>();
                directDepCache[cur] = direct;
            }
            return direct;
        }

        private static void ProcessDirectDeps(
            ObjectIdentifier[] deps,
            HashSet<ObjectIdentifier> roots,
            HashSet<ObjectIdentifier> collected,
            Queue<ObjectIdentifier> implicitQueue,
            Queue<ObjectIdentifier> boundaryExplicitQueue,
            HashSet<ObjectIdentifier> localImplicit,
            bool recordLocalImplicit,
            BuildTarget target,
            HashSet<GUID> explicitAssetGuids,
            Dictionary<GUID, HashSet<long>> validLocalIdsByGuid)
        {
            bool hasExplicitBoundary = explicitAssetGuids != null && explicitAssetGuids.Count > 0;
            for (int i = 0; i < deps.Length; i++)
            {
                var dep = deps[i];
                if (roots.Contains(dep))
                    continue;
                if (!IsValidPlayerObject(dep, target, validLocalIdsByGuid, allowUnresolvedAsset: false))
                    continue;
                if (collected.Add(dep))
                {
                    if (dep.fileType == FileType.NonAssetType)
                        continue;
                    bool isExplicit = hasExplicitBoundary && explicitAssetGuids.Contains(dep.guid);
                    if (!isExplicit)
                    {
                        if (recordLocalImplicit && localImplicit != null)
                            localImplicit.Add(dep);
                        implicitQueue.Enqueue(dep);
                    }
                    else if (boundaryExplicitQueue != null)
                    {
                        boundaryExplicitQueue.Enqueue(dep);
                    }
                }
            }
        }

        private static ObjectIdentifier[] FilterValidPlayerObjects(
            ObjectIdentifier[] raw,
            BuildTarget target,
            Dictionary<GUID, HashSet<long>> validLocalIdsByGuid)
        {
            if (raw == null || raw.Length == 0)
                return Array.Empty<ObjectIdentifier>();

            var filtered = new List<ObjectIdentifier>(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                if (IsValidPlayerObject(raw[i], target, validLocalIdsByGuid, allowUnresolvedAsset: false))
                    filtered.Add(raw[i]);
            }
            return filtered.Count == raw.Length ? raw : filtered.ToArray();
        }
    }
}
