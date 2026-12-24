using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class GenerateBundlePacking : IBuildTask
    {
        public int Version => 1;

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

            // Collect all objects explicitly assigned to any bundle so unbundled implicit
            // dependencies can be packed locally while cross-bundle dependencies remain external.
            var explicitlyPacked = new HashSet<ObjectIdentifier>();
            foreach (var kvp in m_Content.BundleLayout)
            {
                var guids = kvp.Value;
                if (guids == null) continue;
                for (int i = 0; i < guids.Count; i++)
                {
                    if (m_DependencyData.AssetInfo.TryGetValue(guids[i], out var info) && info?.includedObjects != null)
                    {
                        for (int j = 0; j < info.includedObjects.Count; j++)
                            explicitlyPacked.Add(info.includedObjects[j]);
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

                        if (m_DependencyData.SceneInfo.TryGetValue(sceneGuid, out var sceneInfo) && sceneInfo.referencedObjects != null)
                        {
                            for (int j = 0; j < sceneInfo.referencedObjects.Count; j++)
                            {
                                var refObj = sceneInfo.referencedObjects[j];
                                if (refObj.fileType == FileType.NonAssetType)
                                    continue;
                                if (!explicitlyPacked.Contains(refObj) && objectSet.Add(refObj))
                                    objects.Add(refObj);
                            }
                        }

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

                    if (m_DependencyData.AssetInfo.TryGetValue(asset, out var assetInfo) && assetInfo != null)
                    {
                        if (assetInfo.includedObjects != null)
                        {
                            for (int j = 0; j < assetInfo.includedObjects.Count; j++)
                            {
                                var obj = assetInfo.includedObjects[j];
                                if (bundleObjectSet.Add(obj))
                                    bundleObjects.Add(obj);
                            }
                        }
                        if (assetInfo.referencedObjects != null)
                        {
                            for (int j = 0; j < assetInfo.referencedObjects.Count; j++)
                            {
                                var refObj = assetInfo.referencedObjects[j];
                                if (refObj.fileType == FileType.NonAssetType)
                                    continue;
                                if (!explicitlyPacked.Contains(refObj) && bundleObjectSet.Add(refObj))
                                    bundleObjects.Add(refObj);
                            }
                        }
                        if (m_DependencyData.AssetUsage.TryGetValue(asset, out var assetUsage) && assetUsage != null)
                            bundleUsageSet.UnionWith(assetUsage);
                    }
                    else if (m_DependencyData.SceneInfo.TryGetValue(asset, out var sceneInfo))
                    {
                        if (sceneInfo.referencedObjects != null)
                        {
                            for (int j = 0; j < sceneInfo.referencedObjects.Count; j++)
                            {
                                var refObj = sceneInfo.referencedObjects[j];
                                if (refObj.fileType == FileType.NonAssetType)
                                    continue;
                                if (!explicitlyPacked.Contains(refObj) && bundleObjectSet.Add(refObj))
                                    bundleObjects.Add(refObj);
                            }
                        }
                        if (m_DependencyData.SceneUsage.TryGetValue(asset, out var sceneUsage) && sceneUsage != null)
                            bundleUsageSet.UnionWith(sceneUsage);
                    }
                }
            }

            return ReturnCode.Success;
        }
    }
}
