using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.WriteTypes;
using UnityEditor.Build.Utilities;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class GenerateBundleCommands : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In)]
        private IBundleBuildContent m_Content;

        [InjectContext(ContextUsage.In)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.In)]
        private IDeterministicIdentifiers m_PackingMethod;

        [InjectContext(ContextUsage.InOut)]
        private IBundleWriteData m_WriteData;

        public GenerateBundleCommands()
        {
        }

        public ReturnCode Run()
        {
            if (m_WriteData.FileToBundle == null || m_WriteData.FileToBundle.Count == 0)
                return ReturnCode.SuccessNotRun;

            var bundleToAssets = new Dictionary<string, List<GUID>>();
            if (m_Content.BundleLayout != null)
            {
                foreach (var kvp in m_Content.BundleLayout)
                    bundleToAssets[kvp.Key] = kvp.Value;
            }

            foreach (var kvp in m_WriteData.FileToBundle)
            {
                string internalFile = kvp.Key;
                string bundleName = kvp.Value;

                m_WriteData.FileToObjects.TryGetValue(internalFile, out var objects);
                m_WriteData.FileToUsageSet.TryGetValue(internalFile, out var usageSet);
                usageSet ??= new BuildUsageTagSet();

                var command = new WriteCommand
                {
                    fileName = internalFile,
                    internalName = string.Format(CommonStrings.AssetBundleNameFormat, internalFile),
                    serializeObjects = new List<SerializationInfo>()
                };

                if (objects != null)
                {
                    var seenSerialized = new HashSet<ObjectIdentifier>();
                    for (int i = 0; i < objects.Count; i++)
                    {
                        var obj = objects[i];
                        var serializeObj = TryResolveCanonicalMonoScript(obj, out var canonical) ? canonical : obj;
                        if (!seenSerialized.Add(serializeObj))
                            continue;
                        command.serializeObjects.Add(new SerializationInfo
                        {
                            serializationObject = serializeObj,
                            serializationIndex = m_PackingMethod.SerializationIndexFromObjectIdentifier(serializeObj)
                        });
                    }
                }

                var bundleAssets = new List<AssetLoadInfo>();
                var sceneInfos = new List<SceneLoadInfo>();
                string firstScenePath = null;

                if (bundleToAssets.TryGetValue(bundleName, out var guids) && guids != null)
                {
                    for (int i = 0; i < guids.Count; i++)
                    {
                        GUID guid = guids[i];
                        if (m_WriteData.AssetToFiles != null
                            && m_WriteData.AssetToFiles.TryGetValue(guid, out var assetFiles)
                            && assetFiles != null
                            && assetFiles.Count > 0
                            && !assetFiles.Contains(internalFile))
                        {
                            continue;
                        }

                        if (m_DependencyData.AssetInfo.TryGetValue(guid, out var assetInfo) && assetInfo != null)
                        {
                            bundleAssets.Add(assetInfo);
                        }
                        else if (m_DependencyData.SceneInfo.TryGetValue(guid, out var sceneInfo))
                        {
                            string address = m_Content.Addresses.TryGetValue(guid, out var addr) ? addr : sceneInfo.scene;
                            firstScenePath ??= sceneInfo.scene;
                            string sceneInternal = internalFile.EndsWith(".sharedAssets", StringComparison.OrdinalIgnoreCase)
                                ? internalFile.Substring(0, internalFile.Length - ".sharedAssets".Length)
                                : internalFile;
                            sceneInfos.Add(new SceneLoadInfo
                            {
                                asset = guid,
                                address = address,
                                internalName = sceneInternal
                            });
                        }
                    }
                }

                if (sceneInfos.Count > 0 && bundleAssets.Count == 0)
                {
                    var op = new SceneBundleWriteOperation
                    {
                        Command = command,
                        UsageSet = usageSet,
                        Scene = firstScenePath,
                        ProcessedScene = firstScenePath,
                        PreloadInfo = new PreloadInfo { preloadObjects = new List<ObjectIdentifier>() },
                        Info = new SceneBundleInfo
                        {
                            bundleName = bundleName,
                            bundleScenes = sceneInfos
                        }
                    };
                    m_WriteData.WriteOperations.Add(op);
                }
                else
                {
                    var op = new AssetBundleWriteOperation
                    {
                        Command = command,
                        UsageSet = usageSet,
                        Info = new AssetBundleInfo
                        {
                            bundleName = bundleName,
                            bundleAssets = bundleAssets
                        }
                    };
                    m_WriteData.WriteOperations.Add(op);
                }
            }

            return ReturnCode.Success;
        }

        internal static bool TryResolveCanonicalMonoScript(ObjectIdentifier obj, out ObjectIdentifier canonical)
        {
            canonical = default;
            if (obj.localIdentifierInFile != 11500000 || obj.guid.Empty())
                return false;

            string guidStr = obj.guid.ToString();
            string assetPath = AssetDatabase.GUIDToAssetPath(guidStr);
            if (string.IsNullOrEmpty(assetPath))
                return false;

            string primaryGuidStr = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(primaryGuidStr) ||
                string.Equals(primaryGuidStr, guidStr, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var loaded = ObjectIdentifier.ToObject(obj) ?? AssetDatabase.LoadMainAssetAtPath(assetPath);
            if (loaded != null &&
                ObjectIdentifier.TryGetObjectIdentifier(loaded, out canonical) &&
                canonical.guid != obj.guid)
            {
                return true;
            }

            canonical = default;
            return false;
        }
    }
}
