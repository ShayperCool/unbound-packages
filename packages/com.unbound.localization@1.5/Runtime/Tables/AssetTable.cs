// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UnityEngine.Localization.Tables
{
    [Serializable]
    public partial class AssetTable : DetailedLocalizationTable<AssetTableEntry>, IPreloadRequired
    {
        private readonly struct LoadedAssetKey : IEquatable<LoadedAssetKey>
        {
            public readonly long KeyId;
            public readonly Type AssetType;

            public LoadedAssetKey(long keyId, Type assetType)
            {
                KeyId = keyId;
                AssetType = assetType;
            }

            public bool Equals(LoadedAssetKey other) => KeyId == other.KeyId && AssetType == other.AssetType;
            public override bool Equals(object obj) => obj is LoadedAssetKey other && Equals(other);
            public override int GetHashCode() => unchecked((KeyId.GetHashCode() * 397) ^ (AssetType != null ? AssetType.GetHashCode() : 0));
        }

        [NonSerialized]
        private Dictionary<LoadedAssetKey, AsyncOperationHandle> m_LoadedAssets;

        public virtual AsyncOperationHandle PreloadOperation =>
            Addressables.ResourceManager.CreateCompletedOperation<object>(null, null);

        public AssetTable() { }

        public override AssetTableEntry CreateTableEntry() => new AssetTableEntry();

        public AsyncOperationHandle<TObject> GetAssetAsync<TObject>(TableEntryReference entryReference)
            where TObject : Object
        {
            var entry = GetEntryFromReference(entryReference);
            if (entry == null)
                return Addressables.ResourceManager.CreateCompletedOperation<TObject>(null, $"Entry {entryReference} not found in AssetTable {TableCollectionName}.");

            if (entry.AssetOverride is TObject overridden)
                return Addressables.ResourceManager.CreateCompletedOperation(overridden, null);

            var cacheKey = new LoadedAssetKey(entry.KeyId, typeof(TObject));
            if (m_LoadedAssets != null && m_LoadedAssets.TryGetValue(cacheKey, out var existing))
            {
                if (existing.IsValid())
                {
                    if (!existing.IsDone)
                        return existing.Convert<TObject>();
                    if (existing.Status == AsyncOperationStatus.Succeeded && existing.Result is TObject cached)
                        return Addressables.ResourceManager.CreateCompletedOperation(cached, null);
                    Addressables.Release(existing);
                }
                m_LoadedAssets.Remove(cacheKey);
            }

            if (string.IsNullOrEmpty(entry.Address))
                return Addressables.ResourceManager.CreateCompletedOperation<TObject>(null, null);

            var handle = Addressables.LoadAssetAsync<TObject>(entry.Address);
            if (m_LoadedAssets == null)
                m_LoadedAssets = new Dictionary<LoadedAssetKey, AsyncOperationHandle>();
            m_LoadedAssets[cacheKey] = handle;
            return handle;
        }

        public void ReleaseAsset(AssetTableEntry entry)
        {
            if (entry == null || m_LoadedAssets == null || m_LoadedAssets.Count == 0)
                return;
            List<LoadedAssetKey> toRemove = null;
            foreach (var kv in m_LoadedAssets)
            {
                if (kv.Key.KeyId == entry.KeyId)
                {
                    if (toRemove == null)
                        toRemove = new List<LoadedAssetKey>();
                    toRemove.Add(kv.Key);
                }
            }
            if (toRemove != null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                {
                    var key = toRemove[i];
                    if (m_LoadedAssets.TryGetValue(key, out var handle))
                    {
                        m_LoadedAssets.Remove(key);
                        if (handle.IsValid())
                            Addressables.Release(handle);
                    }
                }
            }
        }

        public void ReleaseAsset(TableEntryReference entry)
        {
            var found = GetEntryFromReference(entry);
            if (found != null)
                ReleaseAsset(found);
        }

        public void ReleaseAssets()
        {
            if (m_LoadedAssets == null || m_LoadedAssets.Count == 0)
                return;
            foreach (var kv in m_LoadedAssets)
            {
                if (kv.Value.IsValid())
                    Addressables.Release(kv.Value);
            }
            m_LoadedAssets.Clear();
        }
    }
}
