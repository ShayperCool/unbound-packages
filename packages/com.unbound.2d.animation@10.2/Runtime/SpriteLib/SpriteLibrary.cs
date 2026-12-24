using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.U2D.Common;

namespace UnityEngine.U2D.Animation
{
    [DisallowMultipleComponent]
    [AddComponentMenu("2D Animation/Sprite Library")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.animation@10.2/manual/SL-component.html")]
    [Icon("Packages/com.unity.2d.animation/Editor/Assets/ComponentIcons/Animation.SpriteLibrary.asset")]
    [MovedFrom("UnityEngine.Experimental.U2D.Animation")]
    public class SpriteLibrary : MonoBehaviour, IPreviewable
    {
        internal struct ResolvedSpriteEntry
        {
            public Sprite sprite;
            public string category;
            public string label;
            public bool isOverride;
        }

        [SerializeField]
        private List<SpriteLibCategory> m_Library = new List<SpriteLibCategory>();

        [SerializeField]
        private SpriteLibraryAsset m_SpriteLibraryAsset;

        [NonSerialized]
        private Dictionary<int, ResolvedSpriteEntry> m_CombinedCache;

        [NonSerialized]
        private Dictionary<long, int> m_LegacyPairToCombined;

        [NonSerialized]
        private SpriteLibraryAsset m_CachedAsset;

        [NonSerialized]
        private long m_CachedAssetModHash = long.MinValue;

        [NonSerialized]
        private bool m_CacheDirty = true;

        [NonSerialized]
        private List<SpriteResolver> m_ResolverScratch;

        public SpriteLibraryAsset spriteLibraryAsset
        {
            get => m_SpriteLibraryAsset;
            set
            {
                if (!ReferenceEquals(m_SpriteLibraryAsset, value))
                {
                    m_SpriteLibraryAsset = value;
                    m_CacheDirty = true;
                    RefreshSpriteResolvers();
                }
            }
        }

        private void OnEnable()
        {
            m_CacheDirty = true;
            RefreshSpriteResolvers();
        }

        private void OnDisable()
        {
            InvalidateChildResolvers();
        }

        private void InvalidateChildResolvers()
        {
            if (m_ResolverScratch == null)
                m_ResolverScratch = new List<SpriteResolver>(4);

            m_ResolverScratch.Clear();
            GetComponentsInChildren(true, m_ResolverScratch);
            for (int i = 0; i < m_ResolverScratch.Count; i++)
            {
                var r = m_ResolverScratch[i];
                if (r != null)
                    r.InvalidateLibraryCache();
            }
            m_ResolverScratch.Clear();
        }

        public void OnPreviewUpdate()
        {
        }

        private void EnsureCache()
        {
            // Normalize destroyed UnityEngine.Object to true null so destroyed assets are never served or retained.
            SpriteLibraryAsset currentAsset = m_SpriteLibraryAsset != null ? m_SpriteLibraryAsset : null;
            long assetHash = currentAsset != null ? currentAsset.modificationHash : 0L;

            if (!m_CacheDirty &&
                ReferenceEquals(m_CachedAsset, currentAsset) &&
                m_CachedAssetModHash == assetHash &&
                m_CombinedCache != null)
            {
                return;
            }

            if (m_CombinedCache == null)
                m_CombinedCache = new Dictionary<int, ResolvedSpriteEntry>(16);
            else
                m_CombinedCache.Clear();

            if (m_LegacyPairToCombined == null)
                m_LegacyPairToCombined = new Dictionary<long, int>(16);
            else
                m_LegacyPairToCombined.Clear();

            // 1. Populate from base SpriteLibraryAsset
            if (currentAsset != null && currentAsset.categories != null)
            {
                var cats = currentAsset.categories;
                for (int c = 0; c < cats.Count; c++)
                {
                    var cat = cats[c];
                    if (cat == null || string.IsNullOrEmpty(cat.name) || cat.categoryList == null)
                        continue;

                    int catHash = cat.hash;
                    var entries = cat.categoryList;
                    for (int l = 0; l < entries.Count; l++)
                    {
                        var entry = entries[l];
                        if (entry == null || string.IsNullOrEmpty(entry.name))
                            continue;

                        int combined = SpriteLibraryUtility.GetCombinedHash(cat.name, entry.name);
                        m_CombinedCache[combined] = new ResolvedSpriteEntry
                        {
                            sprite = entry.sprite,
                            category = cat.name,
                            label = entry.name,
                            isOverride = false
                        };
                        m_LegacyPairToCombined[((long)catHash << 32) | (uint)entry.hash] = combined;
                    }
                }
            }

            // 2. Overlay runtime per-instance overrides (higher precedence)
            if (m_Library != null)
            {
                for (int c = 0; c < m_Library.Count; c++)
                {
                    var cat = m_Library[c];
                    if (cat == null || string.IsNullOrEmpty(cat.name) || cat.categoryList == null)
                        continue;

                    int catHash = cat.hash;
                    var entries = cat.categoryList;
                    for (int l = 0; l < entries.Count; l++)
                    {
                        var entry = entries[l];
                        if (entry == null || string.IsNullOrEmpty(entry.name))
                            continue;

                        int combined = SpriteLibraryUtility.GetCombinedHash(cat.name, entry.name);
                        m_CombinedCache[combined] = new ResolvedSpriteEntry
                        {
                            sprite = entry.sprite,
                            category = cat.name,
                            label = entry.name,
                            isOverride = true
                        };
                        m_LegacyPairToCombined[((long)catHash << 32) | (uint)entry.hash] = combined;
                    }
                }
            }

            m_CachedAsset = currentAsset;
            m_CachedAssetModHash = assetHash;
            m_CacheDirty = false;
        }

        public Sprite GetSprite(string category, string label)
        {
            if (string.IsNullOrEmpty(category) || string.IsNullOrEmpty(label))
                return null;

            EnsureCache();
            int hash = SpriteLibraryUtility.GetCombinedHash(category, label);
            return m_CombinedCache.TryGetValue(hash, out var entry) ? entry.sprite : null;
        }

        internal bool TryGetByCombinedHash(int combinedHash, out ResolvedSpriteEntry entry)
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

        public void AddOverride(SpriteLibraryAsset spriteLib, string category, string label)
        {
            if (spriteLib == null || string.IsNullOrEmpty(category) || string.IsNullOrEmpty(label))
                return;

            int combined = SpriteLibraryUtility.GetCombinedHash(category, label);
            if (spriteLib.TryGetEntry(combined, out var entry))
                AddOverride(entry.sprite, category, label);
        }

        public void AddOverride(SpriteLibraryAsset spriteLib, string category)
        {
            if (spriteLib == null || string.IsNullOrEmpty(category) || spriteLib.categories == null)
                return;

            var cats = spriteLib.categories;
            for (int c = 0; c < cats.Count; c++)
            {
                var cat = cats[c];
                if (cat != null && string.Equals(cat.name, category, StringComparison.Ordinal) && cat.categoryList != null)
                {
                    for (int l = 0; l < cat.categoryList.Count; l++)
                    {
                        var entry = cat.categoryList[l];
                        if (entry != null && !string.IsNullOrEmpty(entry.name))
                            AddOverrideInternal(entry.sprite, category, entry.name);
                    }
                    m_CacheDirty = true;
                    break;
                }
            }
        }

        public void AddOverride(Sprite sprite, string category, string label)
        {
            if (string.IsNullOrEmpty(category) || string.IsNullOrEmpty(label))
                return;

            AddOverrideInternal(sprite, category, label);
            m_CacheDirty = true;
        }

        private void AddOverrideInternal(Sprite sprite, string category, string label)
        {
            if (m_Library == null)
                m_Library = new List<SpriteLibCategory>();

            SpriteLibCategory targetCat = null;
            for (int i = 0; i < m_Library.Count; i++)
            {
                if (m_Library[i] != null && string.Equals(m_Library[i].name, category, StringComparison.Ordinal))
                {
                    targetCat = m_Library[i];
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
                m_Library.Add(targetCat);
            }

            if (targetCat.categoryList == null)
                targetCat.categoryList = new List<SpriteCategoryEntry>();

            for (int j = 0; j < targetCat.categoryList.Count; j++)
            {
                if (targetCat.categoryList[j] != null &&
                    string.Equals(targetCat.categoryList[j].name, label, StringComparison.Ordinal))
                {
                    targetCat.categoryList[j].sprite = sprite;
                    return;
                }
            }

            targetCat.categoryList.Add(new SpriteCategoryEntry
            {
                name = label,
                sprite = sprite
            });
        }

        public void RemoveOverride(string category)
        {
            if (string.IsNullOrEmpty(category) || m_Library == null)
                return;

            for (int i = m_Library.Count - 1; i >= 0; i--)
            {
                if (m_Library[i] != null && string.Equals(m_Library[i].name, category, StringComparison.Ordinal))
                {
                    m_Library.RemoveAt(i);
                    m_CacheDirty = true;
                }
            }
        }

        public void RemoveOverride(string category, string label)
        {
            if (string.IsNullOrEmpty(category) || string.IsNullOrEmpty(label) || m_Library == null)
                return;

            for (int i = m_Library.Count - 1; i >= 0; i--)
            {
                var cat = m_Library[i];
                if (cat != null && string.Equals(cat.name, category, StringComparison.Ordinal) && cat.categoryList != null)
                {
                    for (int j = cat.categoryList.Count - 1; j >= 0; j--)
                    {
                        if (cat.categoryList[j] != null &&
                            string.Equals(cat.categoryList[j].name, label, StringComparison.Ordinal))
                        {
                            cat.categoryList.RemoveAt(j);
                            m_CacheDirty = true;
                        }
                    }

                    if (cat.categoryList.Count == 0)
                        m_Library.RemoveAt(i);
                }
            }
        }

        public bool HasOverride(string category, string label)
        {
            if (string.IsNullOrEmpty(category) || string.IsNullOrEmpty(label))
                return false;

            EnsureCache();
            int hash = SpriteLibraryUtility.GetCombinedHash(category, label);
            return m_CombinedCache.TryGetValue(hash, out var entry) && entry.isOverride;
        }

        public void RefreshSpriteResolvers()
        {
            if (m_ResolverScratch == null)
                m_ResolverScratch = new List<SpriteResolver>(4);

            m_ResolverScratch.Clear();
            GetComponentsInChildren(true, m_ResolverScratch);
            for (int i = 0; i < m_ResolverScratch.Count; i++)
            {
                var r = m_ResolverScratch[i];
                if (r != null)
                {
                    r.InvalidateLibraryCache();
                    r.ResolveSpriteToSpriteRenderer();
                }
            }
            m_ResolverScratch.Clear();
        }
    }
}
