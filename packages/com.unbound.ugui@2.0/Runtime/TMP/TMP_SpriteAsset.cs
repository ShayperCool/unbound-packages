// Clean-room Unbound TMP_SpriteAsset (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace TMPro
{
    [Serializable]
    public partial class TMP_SpriteAsset : TMP_Asset
    {
        public Texture spriteSheet;

        [SerializeField]
        private List<TMP_SpriteCharacter> m_SpriteCharacterTable = new List<TMP_SpriteCharacter>();

        [FormerlySerializedAs("m_SpriteGlyphTable")]
        [SerializeField]
        private List<TMP_SpriteGlyph> m_GlyphTable = new List<TMP_SpriteGlyph>();

        public List<TMP_Sprite> spriteInfoList;

        [SerializeField]
        public List<TMP_SpriteAsset> fallbackSpriteAssets;

        private Dictionary<uint, TMP_SpriteCharacter> m_SpriteCharacterLookup;
        private Dictionary<int, int> m_NameLookup;
        private Dictionary<uint, int> m_GlyphIndexLookup;
        private bool m_IsSpriteAssetLookupTablesDirty = true;

        public List<TMP_SpriteCharacter> spriteCharacterTable => m_SpriteCharacterTable;
        public Dictionary<uint, TMP_SpriteCharacter> spriteCharacterLookupTable
        {
            get
            {
                if (m_SpriteCharacterLookup == null)
                    UpdateLookupTables();
                return m_SpriteCharacterLookup;
            }
        }
        public List<TMP_SpriteGlyph> spriteGlyphTable => m_GlyphTable;

        private void Awake()
        {
            if (hashCode == 0 && !string.IsNullOrEmpty(name))
                hashCode = TMP_TextUtilities.GetSimpleHashCode(name);
            if (m_Material != null && materialHashCode == 0)
                materialHashCode = TMP_TextUtilities.GetSimpleHashCode(m_Material.name);
        }

        public void UpdateLookupTables()
        {
            if (hashCode == 0 && !string.IsNullOrEmpty(name))
                hashCode = TMP_TextUtilities.GetSimpleHashCode(name);

            if ((m_SpriteCharacterTable == null || m_SpriteCharacterTable.Count == 0) &&
                spriteInfoList != null && spriteInfoList.Count > 0)
            {
                if (m_SpriteCharacterTable == null) m_SpriteCharacterTable = new List<TMP_SpriteCharacter>(spriteInfoList.Count);
                if (m_GlyphTable == null) m_GlyphTable = new List<TMP_SpriteGlyph>(spriteInfoList.Count);
                for (int i = 0; i < spriteInfoList.Count; i++)
                {
                    var legacy = spriteInfoList[i];
                    if (legacy == null) continue;
                    var glyph = new TMP_SpriteGlyph(
                        (uint)i,
                        new UnityEngine.TextCore.GlyphMetrics(legacy.width, legacy.height, legacy.xOffset, legacy.yOffset, legacy.xAdvance),
                        new UnityEngine.TextCore.GlyphRect((int)legacy.x, (int)legacy.y, (int)legacy.width, (int)legacy.height),
                        legacy.scale > 0f ? legacy.scale : 1f,
                        0,
                        legacy.sprite);
                    m_GlyphTable.Add(glyph);
                    uint legacyUnicode = legacy.unicode > 0 ? (uint)legacy.unicode : 0u;
                    var spChar = new TMP_SpriteCharacter(legacyUnicode, this, glyph)
                    {
                        name = legacy.name,
                        scale = 1f
                    };
                    m_SpriteCharacterTable.Add(spChar);
                }
            }

            if (m_GlyphIndexLookup == null) m_GlyphIndexLookup = new Dictionary<uint, int>();
            else m_GlyphIndexLookup.Clear();

            if (m_GlyphTable != null)
            {
                for (int i = 0; i < m_GlyphTable.Count; i++)
                    if (m_GlyphTable[i] != null)
                        m_GlyphIndexLookup[m_GlyphTable[i].index] = i;
            }

            if (m_NameLookup == null) m_NameLookup = new Dictionary<int, int>();
            else m_NameLookup.Clear();

            if (m_SpriteCharacterLookup == null) m_SpriteCharacterLookup = new Dictionary<uint, TMP_SpriteCharacter>();
            else m_SpriteCharacterLookup.Clear();

            if (m_SpriteCharacterTable != null)
            {
                for (int i = 0; i < m_SpriteCharacterTable.Count; i++)
                {
                    var ch = m_SpriteCharacterTable[i];
                    if (ch == null) continue;
                    ch.textAsset = this;
                    int h = TMP_TextUtilities.GetSimpleHashCode(ch.name);
                    if (!m_NameLookup.ContainsKey(h)) m_NameLookup[h] = i;
                    if (ch.unicode != 0u && !m_SpriteCharacterLookup.ContainsKey(ch.unicode))
                        m_SpriteCharacterLookup[ch.unicode] = ch;
                    if (m_GlyphIndexLookup.TryGetValue(ch.glyphIndex, out int gIdx))
                        ch.glyph = m_GlyphTable[gIdx];
                }
            }
            m_IsSpriteAssetLookupTablesDirty = false;
        }

        internal TMP_SpriteCharacter GetSpriteCharacterByIndex(int spriteIndex)
        {
            if (m_NameLookup == null || m_IsSpriteAssetLookupTablesDirty)
                UpdateLookupTables();
            if (m_SpriteCharacterTable != null && (uint)spriteIndex < (uint)m_SpriteCharacterTable.Count)
            {
                var ch = m_SpriteCharacterTable[spriteIndex];
                if (ch != null)
                {
                    if (ch.glyph == null && m_GlyphIndexLookup != null && m_GlyphIndexLookup.TryGetValue(ch.glyphIndex, out int gIdx))
                        ch.glyph = m_GlyphTable[gIdx];
                    ch.textAsset = this;
                    return ch;
                }
            }
            return null;
        }

        public int GetSpriteIndexFromHashcode(int hashCode)
        {
            if (m_NameLookup == null || m_IsSpriteAssetLookupTablesDirty)
                UpdateLookupTables();
            return m_NameLookup.TryGetValue(hashCode, out int idx) ? idx : -1;
        }

        public int GetSpriteIndexFromUnicode(uint unicode)
        {
            if (m_SpriteCharacterTable == null) return -1;
            for (int i = 0; i < m_SpriteCharacterTable.Count; i++)
                if (m_SpriteCharacterTable[i] != null && m_SpriteCharacterTable[i].unicode == unicode)
                    return i;
            return -1;
        }

        public int GetSpriteIndexFromName(string name)
        {
            return GetSpriteIndexFromHashcode(TMP_TextUtilities.GetSimpleHashCode(name));
        }

        private static readonly HashSet<int> s_VisitedSpriteAssets = new HashSet<int>();

        public static TMP_SpriteAsset SearchForSpriteByUnicode(TMP_SpriteAsset spriteAsset, uint unicode, bool includeFallbacks, out int spriteIndex)
        {
            s_VisitedSpriteAssets.Clear();
            return SearchForSpriteByUnicodeInternal(spriteAsset, unicode, includeFallbacks, out spriteIndex);
        }

        private static TMP_SpriteAsset SearchForSpriteByUnicodeInternal(TMP_SpriteAsset spriteAsset, uint unicode, bool includeFallbacks, out int spriteIndex)
        {
            spriteIndex = -1;
            if (spriteAsset == null || !s_VisitedSpriteAssets.Add(spriteAsset.instanceID)) return null;
            spriteIndex = spriteAsset.GetSpriteIndexFromUnicode(unicode);
            if (spriteIndex != -1) return spriteAsset;
            if (includeFallbacks && spriteAsset.fallbackSpriteAssets != null)
            {
                for (int i = 0; i < spriteAsset.fallbackSpriteAssets.Count; i++)
                {
                    var found = SearchForSpriteByUnicodeInternal(spriteAsset.fallbackSpriteAssets[i], unicode, true, out spriteIndex);
                    if (found != null) return found;
                }
            }
            return null;
        }

        public static TMP_SpriteAsset SearchForSpriteByHashCode(TMP_SpriteAsset spriteAsset, int hashCode, bool includeFallbacks, out int spriteIndex)
        {
            s_VisitedSpriteAssets.Clear();
            return SearchForSpriteByHashCodeInternal(spriteAsset, hashCode, includeFallbacks, out spriteIndex);
        }

        private static TMP_SpriteAsset SearchForSpriteByHashCodeInternal(TMP_SpriteAsset spriteAsset, int hashCode, bool includeFallbacks, out int spriteIndex)
        {
            spriteIndex = -1;
            if (spriteAsset == null || !s_VisitedSpriteAssets.Add(spriteAsset.instanceID)) return null;
            spriteIndex = spriteAsset.GetSpriteIndexFromHashcode(hashCode);
            if (spriteIndex != -1) return spriteAsset;
            if (includeFallbacks && spriteAsset.fallbackSpriteAssets != null)
            {
                for (int i = 0; i < spriteAsset.fallbackSpriteAssets.Count; i++)
                {
                    var found = SearchForSpriteByHashCodeInternal(spriteAsset.fallbackSpriteAssets[i], hashCode, true, out spriteIndex);
                    if (found != null) return found;
                }
            }
            return null;
        }

        public void SortGlyphTable()
        {
            if (m_GlyphTable != null)
                m_GlyphTable.Sort((a, b) => a.index.CompareTo(b.index));
        }
    }
}
