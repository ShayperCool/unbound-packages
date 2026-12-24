using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Utilities;

namespace UnityEditor.Build.Pipeline.Interfaces
{
    public interface IBuildCache : IContextObject
    {
        CacheEntry GetCacheEntry(string path, int version = 1);
        CacheEntry GetCacheEntry(Type type, int version = 1);
        CacheEntry GetCacheEntry(ObjectIdentifier objectID, int version = 1);
        CacheEntry GetCacheEntry(GUID asset, int version = 1);
        string GetCachedArtifactsDirectory(CacheEntry entry);
        string GetCachedInfoFile(CacheEntry entry);
        bool HasAssetOrDependencyChanged(CachedInfo info);
        void LoadCachedData(IList<CacheEntry> entries, out IList<CachedInfo> cachedInfos);
        void SaveCachedData(IList<CachedInfo> infos);
    }
}
