using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEditor.Build.Utilities;
using UnityEngine;
using UnityEngine.Build.Pipeline;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class ArchiveAndCompressBundles : IBuildTask
    {
        public int Version => 2;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In, true)]
        private IBundleBuildContent m_Content;

        [InjectContext(ContextUsage.In, true)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.In)]
        private IWriteData m_WriteData;

        [InjectContext(ContextUsage.InOut)]
        private IBuildResults m_Results;

        public ArchiveAndCompressBundles()
        {
        }

        public ReturnCode Run()
        {
            var bundleWriteData = m_WriteData as IBundleWriteData;
            var bundleResults = m_Results as IBundleBuildResults;

            if (bundleWriteData == null || bundleWriteData.FileToBundle == null || bundleWriteData.FileToBundle.Count == 0)
            {
                // ContentFileCompatible path: archive any written files by internal file name if no bundle map exists
                if (m_WriteData?.FileToObjects == null || m_WriteData.FileToObjects.Count == 0)
                    return ReturnCode.SuccessNotRun;

                foreach (var kvp in m_WriteData.FileToObjects)
                {
                    string fileName = kvp.Key;
                    if (!m_Results.WriteResults.TryGetValue(fileName, out var writeResult) || writeResult.resourceFiles == null)
                        continue;

                    string outPath = m_Parameters.GetOutputFilePathForIdentifier(fileName);
                    string dir = Path.GetDirectoryName(outPath);
                    if (!string.IsNullOrEmpty(dir))
                        Directory.CreateDirectory(dir);

                    var compression = m_Parameters.GetCompressionForIdentifier(fileName);
                    bool stripUnityVersion = (m_Parameters.ContentBuildFlags & ContentBuildFlags.StripUnityVersion) != 0;
                    var files = new ResourceFile[writeResult.resourceFiles.Count];
                    for (int i = 0; i < files.Length; i++)
                        files[i] = writeResult.resourceFiles[i];
                    ContentBuildInterface.ArchiveAndCompress(files, outPath, compression, stripUnityVersion);
                }

                return ReturnCode.Success;
            }

            var bundleToFiles = new Dictionary<string, List<ResourceFile>>();
            var objectToBundle = new Dictionary<ObjectIdentifier, string>();
            var implicitOwnerCandidates = new Dictionary<ObjectIdentifier, string>();
            var duplicatedImplicitObjects = new HashSet<ObjectIdentifier>();
            var bundleOwnObjects = new Dictionary<string, HashSet<ObjectIdentifier>>(StringComparer.Ordinal);

            // Prefer explicitly-owned bundle assets in objectToBundle so shared unbundled duplicates don't misattribute ownership
            if (m_Content?.BundleLayout != null && m_DependencyData != null)
            {
                foreach (var kvp in m_Content.BundleLayout)
                {
                    if (kvp.Value == null) continue;
                    for (int i = 0; i < kvp.Value.Count; i++)
                    {
                        if (m_DependencyData.AssetInfo.TryGetValue(kvp.Value[i], out var ai) && ai?.includedObjects != null)
                        {
                            for (int j = 0; j < ai.includedObjects.Count; j++)
                                objectToBundle[ai.includedObjects[j]] = kvp.Key;
                        }
                    }
                }
            }

            foreach (var kvp in bundleWriteData.FileToBundle)
            {
                string internalFile = kvp.Key;
                string bundleName = kvp.Value;

                if (!bundleToFiles.TryGetValue(bundleName, out var list))
                {
                    list = new List<ResourceFile>();
                    bundleToFiles[bundleName] = list;
                }

                if (!bundleOwnObjects.TryGetValue(bundleName, out var ownSet))
                {
                    ownSet = new HashSet<ObjectIdentifier>();
                    bundleOwnObjects[bundleName] = ownSet;
                }

                if ((m_Results.WriteResults.TryGetValue(internalFile, out var writeResult)
                    || m_Results.WriteResults.TryGetValue(string.Format(CommonStrings.AssetBundleNameFormat, internalFile), out writeResult))
                    && writeResult.resourceFiles != null)
                {
                    for (int i = 0; i < writeResult.resourceFiles.Count; i++)
                        list.Add(writeResult.resourceFiles[i]);
                }

                bool isRelocatedBundle = m_Content?.BundleLayout == null || !m_Content.BundleLayout.ContainsKey(bundleName);
                if (bundleWriteData.FileToObjects.TryGetValue(internalFile, out var objects) && objects != null)
                {
                    for (int i = 0; i < objects.Count; i++)
                    {
                        var obj = objects[i];
                        ownSet.Add(obj);
                        if (objectToBundle.ContainsKey(obj))
                            continue;
                        if (isRelocatedBundle)
                        {
                            objectToBundle[obj] = bundleName;
                        }
                        else if (!duplicatedImplicitObjects.Contains(obj))
                        {
                            if (implicitOwnerCandidates.TryGetValue(obj, out var prevBundle))
                            {
                                if (!string.Equals(prevBundle, bundleName, StringComparison.Ordinal))
                                {
                                    implicitOwnerCandidates.Remove(obj);
                                    duplicatedImplicitObjects.Add(obj);
                                }
                            }
                            else
                            {
                                implicitOwnerCandidates[obj] = bundleName;
                            }
                        }
                    }
                }
            }

            foreach (var kvp in implicitOwnerCandidates)
            {
                if (!objectToBundle.ContainsKey(kvp.Key))
                    objectToBundle[kvp.Key] = kvp.Value;
            }

            if (m_Content?.AdditionalFiles != null)
            {
                foreach (var kvp in m_Content.AdditionalFiles)
                {
                    if (!bundleToFiles.TryGetValue(kvp.Key, out var list))
                    {
                        list = new List<ResourceFile>();
                        bundleToFiles[kvp.Key] = list;
                    }
                    if (kvp.Value != null)
                        list.AddRange(kvp.Value);
                }
            }

            // Compute inter-bundle dependency graph from AssetInfo / SceneInfo referenced objects
            var bundleDeps = ComputeBundleDependencies(bundleToFiles.Keys, objectToBundle, bundleOwnObjects);

            foreach (var kvp in bundleToFiles)
            {
                string bundleName = kvp.Key;
                string outputPath = m_Parameters.GetOutputFilePathForIdentifier(bundleName);
                string dir = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                var compression = m_Parameters.GetCompressionForIdentifier(bundleName);
                bool stripUnityVersion = (m_Parameters.ContentBuildFlags & ContentBuildFlags.StripUnityVersion) != 0;
                uint crc = ContentBuildInterface.ArchiveAndCompress(kvp.Value.ToArray(), outputPath, compression, stripUnityVersion);

                Hash128 hash = File.Exists(outputPath)
                    ? HashingMethods.CalculateFile(outputPath).ToHash128()
                    : HashingMethods.Calculate(bundleName, crc).ToHash128();

                if (bundleResults != null)
                {
                    string[] deps = bundleDeps.TryGetValue(bundleName, out var depArray)
                        ? depArray
                        : Array.Empty<string>();

                    bundleResults.BundleInfos[bundleName] = new BundleDetails
                    {
                        FileName = outputPath,
                        Crc = crc,
                        Hash = hash,
                        Dependencies = deps
                    };
                }
            }

            return ReturnCode.Success;
        }

        private Dictionary<string, string[]> ComputeBundleDependencies(
            IEnumerable<string> bundleNames,
            Dictionary<ObjectIdentifier, string> objectToBundle,
            Dictionary<string, HashSet<ObjectIdentifier>> bundleOwnObjects)
        {
            var result = new Dictionary<string, string[]>();
            if (m_Content?.BundleLayout == null || m_DependencyData == null || objectToBundle.Count == 0)
                return result;

            var directDeps = new Dictionary<string, HashSet<string>>();
            foreach (var bundleName in bundleNames)
                directDeps[bundleName] = new HashSet<string>(StringComparer.Ordinal);

            foreach (var kvp in m_Content.BundleLayout)
            {
                string bundleName = kvp.Key;
                if (!directDeps.TryGetValue(bundleName, out var depSet))
                    continue;

                bundleOwnObjects.TryGetValue(bundleName, out var ownSet);
                var guids = kvp.Value;
                if (guids == null)
                    continue;

                for (int i = 0; i < guids.Count; i++)
                {
                    GUID guid = guids[i];
                    if (m_DependencyData.AssetInfo.TryGetValue(guid, out var assetInfo) && assetInfo?.referencedObjects != null)
                    {
                        var refs = assetInfo.referencedObjects;
                        for (int j = 0; j < refs.Count; j++)
                        {
                            if (ownSet != null && ownSet.Contains(refs[j]))
                                continue;
                            if (objectToBundle.TryGetValue(refs[j], out var depBundle)
                                && !string.Equals(depBundle, bundleName, StringComparison.Ordinal))
                            {
                                depSet.Add(depBundle);
                            }
                        }
                    }
                    else if (m_DependencyData.SceneInfo.ContainsKey(guid))
                    {
                        var refs = PlayerDependencyHelper.GetSceneReferencedObjects(m_DependencyData, guid);
                        if (refs == null)
                            continue;
                        for (int j = 0; j < refs.Count; j++)
                        {
                            if (ownSet != null && ownSet.Contains(refs[j]))
                                continue;
                            if (objectToBundle.TryGetValue(refs[j], out var depBundle)
                                && !string.Equals(depBundle, bundleName, StringComparison.Ordinal))
                            {
                                depSet.Add(depBundle);
                            }
                        }
                    }
                }
            }

            // Compute transitive closure so flattened BundleDetails.Dependencies matches CompatibilityAssetBundleManifest contract
            foreach (var kvp in directDeps)
            {
                string rootBundle = kvp.Key;
                if (kvp.Value.Count == 0)
                {
                    result[rootBundle] = Array.Empty<string>();
                    continue;
                }

                var visited = new HashSet<string>(StringComparer.Ordinal);
                var queue = new Queue<string>();
                foreach (var dep in kvp.Value)
                {
                    if (visited.Add(dep))
                        queue.Enqueue(dep);
                }

                while (queue.Count > 0)
                {
                    string cur = queue.Dequeue();
                    if (directDeps.TryGetValue(cur, out var nextSet))
                    {
                        foreach (var next in nextSet)
                        {
                            if (!string.Equals(next, rootBundle, StringComparison.Ordinal) && visited.Add(next))
                                queue.Enqueue(next);
                        }
                    }
                }

                var sorted = new string[visited.Count];
                visited.CopyTo(sorted);
                Array.Sort(sorted, StringComparer.Ordinal);
                result[rootBundle] = sorted;
            }

            return result;
        }
    }
}
