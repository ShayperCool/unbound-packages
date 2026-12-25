using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class GenerateBundlePacking : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In, true)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In)]
        private IBundleBuildContent m_Content;

        [InjectContext(ContextUsage.In)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.In)]
        private IDeterministicIdentifiers m_PackingMethod;

        [InjectContext(ContextUsage.InOut, true)]
        private IBundleWriteData m_WriteData;

        public GenerateBundlePacking()
        {
        }

        public ReturnCode Run()
        {
            if (m_WriteData == null)
                m_WriteData = new BundleWriteData();

            if (m_Content.BundleLayout == null || m_Content.BundleLayout.Count == 0)
                return ReturnCode.SuccessNotRun;

            var target = m_Parameters != null ? m_Parameters.Target : EditorUserBuildSettings.activeBuildTarget;
            var bdd = m_DependencyData as BuildDependencyData;
            var validLocalIdsByGuid = bdd?.ValidLocalIdsCache ?? new Dictionary<GUID, HashSet<long>>();
            var localImplicitByAsset = (bdd != null && bdd.LocalImplicitReferences.Count > 0)
                ? bdd.LocalImplicitReferences
                : null;
            var deferredFallbackRefs = localImplicitByAsset != null
                ? new List<(string internalFile, ObjectIdentifier refObj)>()
                : null;
            var packedByAnyBundle = localImplicitByAsset != null
                ? new HashSet<ObjectIdentifier>()
                : null;

            // Collect all assets and objects explicitly assigned to any bundle so unbundled implicit
            // dependencies can be packed locally while cross-bundle dependencies remain external.
            // Any non-player / stripped localId belonging to an explicitly bundled asset GUID must
            // never be re-packed as an implicit dependency of another bundle.
            var explicitAssetGuids = new HashSet<GUID>();
            var explicitlyPacked = new HashSet<ObjectIdentifier>();
            foreach (var kvp in m_Content.BundleLayout)
            {
                var guids = kvp.Value;
                if (guids == null) continue;
                for (int i = 0; i < guids.Count; i++)
                {
                    if (!guids[i].Empty())
                        explicitAssetGuids.Add(guids[i]);
                    if (m_DependencyData.AssetInfo.TryGetValue(guids[i], out var info) && info?.includedObjects != null)
                    {
                        for (int j = 0; j < info.includedObjects.Count; j++)
                        {
                            explicitlyPacked.Add(info.includedObjects[j]);
                            packedByAnyBundle?.Add(info.includedObjects[j]);
                        }
                    }
                }
            }

            foreach (var kvp in m_Content.BundleLayout)
            {
                string bundleName = kvp.Key;
                List<GUID> assets = kvp.Value;
                if (assets == null || assets.Count == 0)
                    continue;

                // Separate scene bundles (each scene gets a .sharedAssets serialized file)
                var scenes = new List<GUID>();
                var regularAssets = new List<GUID>();
                for (int i = 0; i < assets.Count; i++)
                {
                    GUID asset = assets[i];
                    if (m_DependencyData.SceneInfo.ContainsKey(asset) && !m_DependencyData.AssetInfo.ContainsKey(asset))
                        scenes.Add(asset);
                    else
                        regularAssets.Add(asset);
                }

                if (scenes.Count > 0 && regularAssets.Count == 0)
                {
                    for (int s = 0; s < scenes.Count; s++)
                    {
                        GUID sceneGuid = scenes[s];
                        string baseFile = scenes.Count == 1
                            ? m_PackingMethod.GenerateInternalFileName(bundleName)
                            : m_PackingMethod.GenerateInternalFileName(bundleName + ":" + sceneGuid.ToString());
                        string internalFile = baseFile + ".sharedAssets";
                        m_WriteData.FileToBundle[internalFile] = bundleName;

                        if (!m_WriteData.FileToObjects.TryGetValue(internalFile, out var objects))
                        {
                            objects = new List<ObjectIdentifier>();
                            m_WriteData.FileToObjects[internalFile] = objects;
                        }
                        var objectSet = new HashSet<ObjectIdentifier>(objects);

                        if (!m_WriteData.FileToUsageSet.TryGetValue(internalFile, out var usageSet))
                        {
                            usageSet = new BuildUsageTagSet();
                            m_WriteData.FileToUsageSet[internalFile] = usageSet;
                        }

                        if (!m_WriteData.AssetToFiles.TryGetValue(sceneGuid, out var files))
                        {
                            files = new List<string>();
                            m_WriteData.AssetToFiles[sceneGuid] = files;
                        }
                        if (!files.Contains(internalFile))
                            files.Add(internalFile);

                        var sceneRefs = PlayerDependencyHelper.GetSceneReferencedObjects(m_DependencyData, sceneGuid);
                        HashSet<ObjectIdentifier> localImplicit = null;
                        localImplicitByAsset?.TryGetValue(sceneGuid, out localImplicit);
                        PackImplicitReferences(
                            internalFile,
                            sceneRefs,
                            localImplicit,
                            explicitAssetGuids,
                            explicitlyPacked,
                            target,
                            validLocalIdsByGuid,
                            objectSet,
                            objects,
                            packedByAnyBundle,
                            deferredFallbackRefs);

                        if (m_DependencyData.SceneUsage.TryGetValue(sceneGuid, out var sceneUsage) && sceneUsage != null)
                            usageSet.UnionWith(sceneUsage);
                    }
                    continue;
                }

                string assetInternalFile = m_PackingMethod.GenerateInternalFileName(bundleName);
                m_WriteData.FileToBundle[assetInternalFile] = bundleName;

                if (!m_WriteData.FileToObjects.TryGetValue(assetInternalFile, out var bundleObjects))
                {
                    bundleObjects = new List<ObjectIdentifier>();
                    m_WriteData.FileToObjects[assetInternalFile] = bundleObjects;
                }

                var bundleObjectSet = new HashSet<ObjectIdentifier>(bundleObjects);
                if (!m_WriteData.FileToUsageSet.TryGetValue(assetInternalFile, out var bundleUsageSet))
                {
                    bundleUsageSet = new BuildUsageTagSet();
                    m_WriteData.FileToUsageSet[assetInternalFile] = bundleUsageSet;
                }

                for (int i = 0; i < assets.Count; i++)
                {
                    GUID asset = assets[i];
                    if (!m_WriteData.AssetToFiles.TryGetValue(asset, out var files))
                    {
                        files = new List<string>();
                        m_WriteData.AssetToFiles[asset] = files;
                    }
                    if (!files.Contains(assetInternalFile))
                        files.Add(assetInternalFile);

                    HashSet<ObjectIdentifier> localImplicit = null;
                    localImplicitByAsset?.TryGetValue(asset, out localImplicit);

                    if (m_DependencyData.AssetInfo.TryGetValue(asset, out var assetInfo) && assetInfo != null)
                    {
                        if (assetInfo.includedObjects != null)
                        {
                            for (int j = 0; j < assetInfo.includedObjects.Count; j++)
                            {
                                var obj = assetInfo.includedObjects[j];
                                if (bundleObjectSet.Add(obj))
                                    bundleObjects.Add(obj);
                                packedByAnyBundle?.Add(obj);
                            }
                        }
                        PackImplicitReferences(
                            assetInternalFile,
                            assetInfo.referencedObjects,
                            localImplicit,
                            explicitAssetGuids,
                            explicitlyPacked,
                            target,
                            validLocalIdsByGuid,
                            bundleObjectSet,
                            bundleObjects,
                            packedByAnyBundle,
                            deferredFallbackRefs);
                        if (m_DependencyData.AssetUsage.TryGetValue(asset, out var assetUsage) && assetUsage != null)
                            bundleUsageSet.UnionWith(assetUsage);
                    }
                    else if (m_DependencyData.SceneInfo.ContainsKey(asset))
                    {
                        var sceneRefs = PlayerDependencyHelper.GetSceneReferencedObjects(m_DependencyData, asset);
                        PackImplicitReferences(
                            assetInternalFile,
                            sceneRefs,
                            localImplicit,
                            explicitAssetGuids,
                            explicitlyPacked,
                            target,
                            validLocalIdsByGuid,
                            bundleObjectSet,
                            bundleObjects,
                            packedByAnyBundle,
                            deferredFallbackRefs);
                        if (m_DependencyData.SceneUsage.TryGetValue(asset, out var sceneUsage) && sceneUsage != null)
                            bundleUsageSet.UnionWith(sceneUsage);
                    }
                }
            }

            // Pass 2 (recursive mode safety fallback): if any referenced implicit object was not
            // packed locally by any bundle in Pass 1, pack it into the referencing bundle so no
            // reference can ever be left dangling.
            if (deferredFallbackRefs != null && deferredFallbackRefs.Count > 0)
            {
                var fileObjectSets = new Dictionary<string, HashSet<ObjectIdentifier>>();
                for (int i = 0; i < deferredFallbackRefs.Count; i++)
                {
                    var (internalFile, refObj) = deferredFallbackRefs[i];
                    if (packedByAnyBundle.Contains(refObj))
                        continue;
                    if (!m_WriteData.FileToObjects.TryGetValue(internalFile, out var objects))
                        continue;
                    if (!fileObjectSets.TryGetValue(internalFile, out var set))
                    {
                        set = new HashSet<ObjectIdentifier>(objects);
                        fileObjectSets[internalFile] = set;
                    }
                    if (set.Add(refObj))
                        objects.Add(refObj);
                }
            }

            return ReturnCode.Success;
        }

        private static void PackImplicitReferences(
            string internalFile,
            IReadOnlyList<ObjectIdentifier> refs,
            HashSet<ObjectIdentifier> localImplicit,
            HashSet<GUID> explicitAssetGuids,
            HashSet<ObjectIdentifier> explicitlyPacked,
            BuildTarget target,
            Dictionary<GUID, HashSet<long>> validLocalIdsByGuid,
            HashSet<ObjectIdentifier> bundleObjectSet,
            List<ObjectIdentifier> bundleObjects,
            HashSet<ObjectIdentifier> packedByAnyBundle,
            List<(string internalFile, ObjectIdentifier refObj)> deferredFallbackRefs)
        {
            if (refs == null)
                return;

            for (int j = 0; j < refs.Count; j++)
            {
                var refObj = refs[j];
                if (!ShouldPackImplicitReference(refObj, explicitAssetGuids, explicitlyPacked, target, validLocalIdsByGuid))
                    continue;
                if (localImplicit != null && !localImplicit.Contains(refObj))
                {
                    // Reached only by traversing through an explicit asset in another bundle:
                    // that owning bundle packs it in Pass 1. Defer to Pass 2 only as safety fallback.
                    deferredFallbackRefs?.Add((internalFile, refObj));
                    continue;
                }
                if (bundleObjectSet.Add(refObj))
                    bundleObjects.Add(refObj);
                packedByAnyBundle?.Add(refObj);
            }
        }

        private static bool ShouldPackImplicitReference(
            ObjectIdentifier refObj,
            HashSet<GUID> explicitAssetGuids,
            HashSet<ObjectIdentifier> explicitlyPacked,
            BuildTarget target,
            Dictionary<GUID, HashSet<long>> validLocalIdsByGuid)
        {
            if (refObj.fileType == FileType.NonAssetType)
                return false;
            if (explicitlyPacked.Contains(refObj))
                return false;
            if (!refObj.guid.Empty() && explicitAssetGuids.Contains(refObj.guid))
                return false;
            return PlayerDependencyHelper.IsValidPlayerObject(refObj, target, validLocalIdsByGuid, allowUnresolvedAsset: true);
        }
    }
}
