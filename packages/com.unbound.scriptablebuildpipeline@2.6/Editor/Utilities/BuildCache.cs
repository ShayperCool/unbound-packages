using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities.USerialize;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Utilities
{
    public class BuildCache : IBuildCache, IDisposable
    {
        internal const string k_CachePath = "Library/BuildCache";

        private readonly string m_CacheServerHost;
        private readonly int m_CacheServerPort;
        private bool m_Disposed;

        public BuildCache()
            : this(string.Empty, 8126)
        {
        }

        public BuildCache(string host, int port = 8126)
        {
            m_CacheServerHost = host ?? string.Empty;
            m_CacheServerPort = port;
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            GC.SuppressFinalize(this);
        }

        public CacheEntry GetCacheEntry(string path, int version = 1)
        {
            string normalized = (path ?? string.Empty).Replace('\\', '/');
            Hash128 hash;
            if (!string.IsNullOrEmpty(normalized) && File.Exists(normalized))
            {
                RawHash fileHash = HashingMethods.CalculateFile(normalized);
                hash = HashingMethods.Calculate(normalized, fileHash, version).ToHash128();
            }
            else
            {
                hash = HashingMethods.Calculate(normalized, version).ToHash128();
            }

            return new CacheEntry(CacheEntry.EntryType.File, default, normalized, null, version, hash);
        }

        public CacheEntry GetCacheEntry(Type type, int version = 1)
        {
            string typeName = type != null ? (type.AssemblyQualifiedName ?? type.FullName ?? type.Name) : string.Empty;
            Hash128 typeHash = default;
            if (type != null)
            {
                try
                {
                    typeHash = ContentBuildInterface.CalculatePlayerSerializationHashForType(type, null);
                }
                catch
                {
                    typeHash = default;
                }
            }

            Hash128 hash = typeHash.isValid
                ? HashingMethods.Calculate(typeName, typeHash, version).ToHash128()
                : HashingMethods.Calculate(typeName, version).ToHash128();

            return new CacheEntry(CacheEntry.EntryType.ScriptType, default, null, typeName, version, hash);
        }

        public CacheEntry GetCacheEntry(ObjectIdentifier objectID, int version = 1)
        {
            if (!objectID.guid.Empty())
                return GetCacheEntry(objectID.guid, version);

            if (!string.IsNullOrEmpty(objectID.filePath))
                return GetCacheEntry(objectID.filePath, version);

            Hash128 hash = HashingMethods.Calculate(objectID, version).ToHash128();
            return new CacheEntry(CacheEntry.EntryType.Data, default, null, null, version, hash);
        }

        public CacheEntry GetCacheEntry(GUID asset, int version = 1)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(asset.ToString());
            Hash128 depHash = !string.IsNullOrEmpty(assetPath)
                ? AssetDatabase.GetAssetDependencyHash(assetPath)
                : default;

            Hash128 hash = depHash.isValid
                ? HashingMethods.Calculate(asset, depHash, version).ToHash128()
                : HashingMethods.Calculate(asset, version).ToHash128();

            return new CacheEntry(CacheEntry.EntryType.Asset, asset, assetPath, null, version, hash);
        }

        public string GetCachedArtifactsDirectory(CacheEntry entry)
        {
            string id = GetEntryIdentifier(entry);
            string prefix = id.Length >= 2 ? id.Substring(0, 2) : "00";
            string hashStr = entry.Hash.ToString();
            return $"{k_CachePath}/{prefix}/{id}/{hashStr}";
        }

        public string GetCachedInfoFile(CacheEntry entry)
        {
            string id = GetEntryIdentifier(entry);
            string dir = GetCachedArtifactsDirectory(entry);
            return $"{dir}/{id}.info";
        }

        public bool HasAssetOrDependencyChanged(CachedInfo info)
        {
            if (info == null || !info.Asset.IsValid())
                return true;

            if (HasEntryChanged(info.Asset))
                return true;

            if (info.Dependencies != null)
            {
                for (int i = 0; i < info.Dependencies.Length; i++)
                {
                    if (HasEntryChanged(info.Dependencies[i]))
                        return true;
                }
            }

            return false;
        }

        public void LoadCachedData(IList<CacheEntry> entries, out IList<CachedInfo> cachedInfos)
        {
            if (entries == null)
            {
                cachedInfos = Array.Empty<CachedInfo>();
                return;
            }

            var results = new CachedInfo[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                CacheEntry entry = entries[i];
                if (!entry.IsValid())
                    continue;

                string infoFile = GetCachedInfoFile(entry);
                if (!File.Exists(infoFile))
                    continue;

                try
                {
                    using (var fs = new FileStream(infoFile, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        results[i] = USerialize.USerialize.Deserialize<CachedInfo>(fs);
                    }
                }
                catch (Exception ex)
                {
                    BuildLogger.LogCacheWarning("Failed to load cached info '{0}': {1}", infoFile, ex.Message);
                    results[i] = null;
                }
            }

            cachedInfos = results;
        }

        public void SaveCachedData(IList<CachedInfo> infos)
        {
            if (infos == null)
                return;

            for (int i = 0; i < infos.Count; i++)
            {
                CachedInfo info = infos[i];
                if (info == null || !info.Asset.IsValid())
                    continue;

                string infoFile = GetCachedInfoFile(info.Asset);
                try
                {
                    string dir = Path.GetDirectoryName(infoFile);
                    if (!string.IsNullOrEmpty(dir))
                        Directory.CreateDirectory(dir);

                    using (var fs = new FileStream(infoFile, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        USerialize.USerialize.Serialize(fs, info);
                    }
                }
                catch (Exception ex)
                {
                    BuildLogger.LogCacheWarning("Failed to save cached info '{0}': {1}", infoFile, ex.Message);
                }
            }
        }

        public static void PurgeCache(bool prompt)
        {
            if (prompt && !EditorUtility.DisplayDialog(
                "Purge Build Cache",
                "Are you sure you want to delete the Scriptable Build Pipeline cache?",
                "Yes",
                "No"))
            {
                return;
            }

            if (Directory.Exists(k_CachePath))
            {
                try
                {
                    Directory.Delete(k_CachePath, true);
                }
                catch (Exception ex)
                {
                    BuildLogger.LogWarning($"Failed to purge build cache: {ex.Message}");
                }
            }
        }

        public static void PruneCache()
        {
            long maxBytes = (long)Math.Max(1, ScriptableBuildPipeline.maximumCacheSize) * 1024L * 1024L * 1024L;
            PruneCache_Background(maxBytes);
        }

        public static void PruneCache_Background(long maximumCacheSize)
        {
            if (maximumCacheSize <= 0 || !Directory.Exists(k_CachePath))
                return;

            try
            {
                var files = new List<FileInfo>();
                long totalSize = 0;
                foreach (string filePath in Directory.EnumerateFiles(k_CachePath, "*", SearchOption.AllDirectories))
                {
                    var fi = new FileInfo(filePath);
                    files.Add(fi);
                    totalSize += fi.Length;
                }

                if (totalSize <= maximumCacheSize)
                    return;

                files.Sort((a, b) => a.LastAccessTimeUtc.CompareTo(b.LastAccessTimeUtc));
                for (int i = 0; i < files.Count && totalSize > maximumCacheSize; i++)
                {
                    try
                    {
                        long len = files[i].Length;
                        files[i].Delete();
                        totalSize -= len;
                    }
                    catch
                    {
                        // Ignore files locked by concurrent readers
                    }
                }
            }
            catch (Exception ex)
            {
                BuildLogger.LogCacheWarning("Failed to prune build cache: {0}", ex.Message);
            }
        }

        private bool HasEntryChanged(CacheEntry entry)
        {
            if (!entry.IsValid())
                return true;

            switch (entry.Type)
            {
                case CacheEntry.EntryType.Asset:
                    return GetCacheEntry(entry.Guid, entry.Version) != entry;
                case CacheEntry.EntryType.File:
                    return GetCacheEntry(entry.File, entry.Version) != entry;
                case CacheEntry.EntryType.ScriptType:
                    Type type = USerialize.DeSerializer.ResolveType(entry.ScriptType);
                    if (type == null)
                        return true;
                    return GetCacheEntry(type, entry.Version) != entry;
                case CacheEntry.EntryType.Data:
                    return false;
                default:
                    return true;
            }
        }

        private static string GetEntryIdentifier(CacheEntry entry)
        {
            switch (entry.Type)
            {
                case CacheEntry.EntryType.Asset:
                    return !entry.Guid.Empty() ? entry.Guid.ToString() : entry.Hash.ToString();
                case CacheEntry.EntryType.File:
                    return HashingMethods.Calculate(entry.File ?? string.Empty).ToString();
                case CacheEntry.EntryType.ScriptType:
                    return HashingMethods.Calculate(entry.ScriptType ?? string.Empty).ToString();
                default:
                    return entry.Hash.ToString();
            }
        }
    }
}
