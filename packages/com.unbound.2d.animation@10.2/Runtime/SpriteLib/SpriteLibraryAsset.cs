using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace UnityEngine.U2D.Animation
{
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.animation@10.2/manual/AssetUpgrader.html#upgrading-sprite-libraries")]
    [Icon("Packages/com.unity.2d.animation/Editor/Assets/ComponentIcons/Animation.SpriteLibrary.png")]
    [MovedFrom("UnityEngine.Experimental.U2D.Animation")]
    public class SpriteLibraryAsset : ScriptableObject
    {
        internal struct CachedEntry
        {
            public Sprite sprite;
            public string category;
            public string label;
        }

        [SerializeField]
        private List<SpriteLibCategory> m_Labels = new List<SpriteLibCategory>();

        [SerializeField]
        private long m_ModificationHash;

        [SerializeField]
        private int m_Version;

        [NonSerialized]
        private Dictionary<int, CachedEntry> m_CombinedCache;

        [NonSerialized]
        private Dictionary<long, int> m_LegacyPairToCombined;

        [NonSerialized]
        private bool m_CacheBuilt;

        internal List<SpriteLibCategory> categories
        {
            get => m_Labels;
            set
            {
                m_Labels = value ?? new List<SpriteLibCategory>();
                MarkModified();
            }
        }

        internal long modificationHash
        {
            get => m_ModificationHash;
            set => m_ModificationHash = value;
        }

        internal int version
        {
            get => m_Version;
            set => m_Version = value;
        }

        internal static SpriteLibraryAsset CreateAsset(
            IEnumerable<SpriteLibCategory> categories,
            string assetName = null,
            long modificationHash = 0,
            int version = 1)
        {
            var asset = CreateInstance<SpriteLibraryAsset>();
            if (!string.IsNullOrEmpty(assetName))
                asset.name = assetName;
            asset.m_Labels = categories != null
                ? new List<SpriteLibCategory>(categories)
                : new List<SpriteLibCategory>();
            asset.UpdateHashes();
            asset.m_ModificationHash = modificationHash;
            asset.m_Version = version;
            asset.m_CacheBuilt = false;
            return asset;
        }

        internal static SpriteLibraryAsset CreateAsset(
            string assetName,
            IEnumerable<SpriteLibCategory> categories,
            long modificationHash = 0,
            int version = 1)
        {
            return CreateAsset(categories, assetName, modificationHash, version);
        }

        internal void UpdateHashes()
        {
            if (m_Labels == null)
                return;
            for (int i = 0; i < m_Labels.Count; i++)
                m_Labels[i]?.UpdateHash();
            m_CacheBuilt = false;
        }

        private void OnEnable()
        {
            m_CacheBuilt = false;
        }

        internal void MarkModified()
        {
            m_ModificationHash++;
            m_CacheBuilt = false;
        }

        private void EnsureCache()
        {
            if (m_CacheBuilt && m_CombinedCache != null)
                return;

            if (m_CombinedCache == null)
                m_CombinedCache = new Dictionary<int, CachedEntry>(16);
            else
                m_CombinedCache.Clear();

            if (m_LegacyPairToCombined == null)
                m_LegacyPairToCombined = new Dictionary<long, int>(16);
            else
                m_LegacyPairToCombined.Clear();

            if (m_Labels != null)
            {
                for (int c = 0; c < m_Labels.Count; c++)
                {
                    var cat = m_Labels[c];
                    if (cat == null || string.IsNullOrEmpty(cat.name))
                        continue;

                    int catHash = cat.hash;
                    var list = cat.categoryList;
                    if (list == null)
                        continue;

                    for (int l = 0; l < list.Count; l++)
                    {
                        var entry = list[l];
                        if (entry == null || string.IsNullOrEmpty(entry.name))
                            continue;

                        int combined = SpriteLibraryUtility.GetCombinedHash(cat.name, entry.name);
                        m_CombinedCache[combined] = new CachedEntry
                        {
                            sprite = entry.sprite,
                            category = cat.name,
                            label = entry.name
                        };
                        long pairKey = ((long)catHash << 32) | (uint)entry.hash;
                        m_LegacyPairToCombined[pairKey] = combined;
                    }
                }
            }

            m_CacheBuilt = true;
        }

        public Sprite GetSprite(string category, string label)
        {
            if (string.IsNullOrEmpty(category) || string.IsNullOrEmpty(label))
                return null;

            EnsureCache();
            int hash = SpriteLibraryUtility.GetCombinedHash(category, label);
            return m_CombinedCache.TryGetValue(hash, out var entry) ? entry.sprite : null;
        }

        internal bool TryGetEntry(int combinedHash, out CachedEntry entry)
        {
            EnsureCache();
            return m_CombinedCache.TryGetValue(combinedHash, out entry);
        }

        internal bool TryResolveLegacyHashes(int categoryHash, int labelHash, out int combinedHash)
        {
            EnsureCache();
            long key = ((long)categoryHash << 32) | (uint)labelHash;
            return m_LegacyPairToCombined.TryGetValue(key, out combinedHash);
        }

        public IEnumerable<string> GetCategoryNames()
        {
            if (m_Labels == null || m_Labels.Count == 0)
                return Array.Empty<string>();

            var result = new string[m_Labels.Count];
            for (int i = 0; i < m_Labels.Count; i++)
                result[i] = m_Labels[i]?.name ?? string.Empty;
            return result;
        }

        [Obsolete("GetCategorylabelNames has been deprecated. Please use GetCategoryLabelNames (UnityUpgradable) -> GetCategoryLabelNames(*)")]
        public IEnumerable<string> GetCategorylabelNames(string category)
        {
            return GetCategoryLabelNames(category);
        }

        public IEnumerable<string> GetCategoryLabelNames(string category)
        {
            if (string.IsNullOrEmpty(category) || m_Labels == null)
                return Array.Empty<string>();

            for (int i = 0; i < m_Labels.Count; i++)
            {
                var cat = m_Labels[i];
                if (cat != null && string.Equals(cat.name, category, StringComparison.Ordinal))
                {
                    var list = cat.categoryList;
                    if (list == null || list.Count == 0)
                        return Array.Empty<string>();

                    var result = new string[list.Count];
                    for (int j = 0; j < list.Count; j++)
                        result[j] = list[j]?.name ?? string.Empty;
                    return result;
                }
            }

            return Array.Empty<string>();
        }

        public void AddCategoryLabel(Sprite sprite, string category, string label)
        {
            if (string.IsNullOrEmpty(category) || string.IsNullOrEmpty(label))
                return;

            if (m_Labels == null)
                m_Labels = new List<SpriteLibCategory>();

            SpriteLibCategory targetCat = null;
            for (int i = 0; i < m_Labels.Count; i++)
            {
                if (m_Labels[i] != null && string.Equals(m_Labels[i].name, category, StringComparison.Ordinal))
                {
                    targetCat = m_Labels[i];
                    break;
                }
            }

            if (targetCat == null)
            {
                targetCat = new SpriteLibCategory
                {
                    name = category,
                    categoryList = new List<SpriteCategoryEntry>()
                };
                m_Labels.Add(targetCat);
            }

            if (targetCat.categoryList == null)
                targetCat.categoryList = new List<SpriteCategoryEntry>();

            SpriteCategoryEntry targetEntry = null;
            for (int j = 0; j < targetCat.categoryList.Count; j++)
            {
                if (targetCat.categoryList[j] != null &&
                    string.Equals(targetCat.categoryList[j].name, label, StringComparison.Ordinal))
                {
                    targetEntry = targetCat.categoryList[j];
                    break;
                }
            }

            if (targetEntry == null)
            {
                targetEntry = new SpriteCategoryEntry
                {
                    name = label,
                    sprite = sprite
                };
                targetCat.categoryList.Add(targetEntry);
            }
            else
            {
                targetEntry.sprite = sprite;
            }

            MarkModified();
        }

        public void RemoveCategoryLabel(string category, string label, bool deleteCategory)
        {
            if (string.IsNullOrEmpty(category) || m_Labels == null)
                return;

            int catIdx = -1;
            for (int i = 0; i < m_Labels.Count; i++)
            {
                if (m_Labels[i] != null && string.Equals(m_Labels[i].name, category, StringComparison.Ordinal))
                {
                    catIdx = i;
                    break;
                }
            }

            if (catIdx < 0)
                return;

            var cat = m_Labels[catIdx];
            bool changed = false;
            if (!string.IsNullOrEmpty(label) && cat.categoryList != null)
            {
                for (int j = cat.categoryList.Count - 1; j >= 0; j--)
                {
                    if (cat.categoryList[j] != null &&
                        string.Equals(cat.categoryList[j].name, label, StringComparison.Ordinal))
                    {
                        cat.categoryList.RemoveAt(j);
                        changed = true;
                        break;
                    }
                }
            }

            if (deleteCategory && (cat.categoryList == null || cat.categoryList.Count == 0))
            {
                m_Labels.RemoveAt(catIdx);
                changed = true;
            }

            if (changed)
                MarkModified();
        }
    }
}
