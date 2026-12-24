// Clean-room Unbound UGUI TMP_FontFeatureTable implementation (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace TMPro
{
    [Serializable]
    public partial class TMP_FontFeatureTable
    {
        [SerializeField]
        internal List<MultipleSubstitutionRecord> m_MultipleSubstitutionRecords;

        [SerializeField]
        internal List<LigatureSubstitutionRecord> m_LigatureSubstitutionRecords;

        [SerializeField]
        internal List<GlyphPairAdjustmentRecord> m_GlyphPairAdjustmentRecords;

        [SerializeField]
        internal List<MarkToBaseAdjustmentRecord> m_MarkToBaseAdjustmentRecords;

        [SerializeField]
        internal List<MarkToMarkAdjustmentRecord> m_MarkToMarkAdjustmentRecords;

        [NonSerialized]
        private Dictionary<ulong, GlyphPairAdjustmentRecord> m_GlyphPairAdjustmentRecordLookup;

        [NonSerialized]
        private List<GlyphPairAdjustmentRecord> m_CachedLookupSource;

        [NonSerialized]
        private int m_CachedLookupCount = -1;

        [NonSerialized]
        private bool m_LookupDirty = true;

        private static readonly Comparison<GlyphPairAdjustmentRecord> s_GlyphPairComparer = CompareGlyphPairRecords;
        private static readonly Comparison<MarkToBaseAdjustmentRecord> s_MarkToBaseComparer = CompareMarkToBaseRecords;
        private static readonly Comparison<MarkToMarkAdjustmentRecord> s_MarkToMarkComparer = CompareMarkToMarkRecords;

        public List<MultipleSubstitutionRecord> multipleSubstitutionRecords
        {
            get => m_MultipleSubstitutionRecords;
            set => m_MultipleSubstitutionRecords = value;
        }

        public List<LigatureSubstitutionRecord> ligatureRecords
        {
            get => m_LigatureSubstitutionRecords;
            set => m_LigatureSubstitutionRecords = value;
        }

        public List<GlyphPairAdjustmentRecord> glyphPairAdjustmentRecords
        {
            get => m_GlyphPairAdjustmentRecords;
            set
            {
                m_GlyphPairAdjustmentRecords = value;
                m_LookupDirty = true;
            }
        }

        public List<MarkToBaseAdjustmentRecord> MarkToBaseAdjustmentRecords
        {
            get => m_MarkToBaseAdjustmentRecords;
            set => m_MarkToBaseAdjustmentRecords = value;
        }

        public List<MarkToMarkAdjustmentRecord> MarkToMarkAdjustmentRecords
        {
            get => m_MarkToMarkAdjustmentRecords;
            set => m_MarkToMarkAdjustmentRecords = value;
        }

        public TMP_FontFeatureTable()
        {
            m_MultipleSubstitutionRecords = new List<MultipleSubstitutionRecord>();
            m_LigatureSubstitutionRecords = new List<LigatureSubstitutionRecord>();
            m_GlyphPairAdjustmentRecords = new List<GlyphPairAdjustmentRecord>();
            m_MarkToBaseAdjustmentRecords = new List<MarkToBaseAdjustmentRecord>();
            m_MarkToMarkAdjustmentRecords = new List<MarkToMarkAdjustmentRecord>();
            m_LookupDirty = true;
        }

        public void SortGlyphPairAdjustmentRecords()
        {
            if (m_GlyphPairAdjustmentRecords != null && m_GlyphPairAdjustmentRecords.Count > 1)
                m_GlyphPairAdjustmentRecords.Sort(s_GlyphPairComparer);
            m_LookupDirty = true;
        }

        public void SortMarkToBaseAdjustmentRecords()
        {
            if (m_MarkToBaseAdjustmentRecords != null && m_MarkToBaseAdjustmentRecords.Count > 1)
                m_MarkToBaseAdjustmentRecords.Sort(s_MarkToBaseComparer);
        }

        public void SortMarkToMarkAdjustmentRecords()
        {
            if (m_MarkToMarkAdjustmentRecords != null && m_MarkToMarkAdjustmentRecords.Count > 1)
                m_MarkToMarkAdjustmentRecords.Sort(s_MarkToMarkComparer);
        }

        internal static ulong MakePairKey(uint firstGlyphIndex, uint secondGlyphIndex)
        {
            return ((ulong)firstGlyphIndex << 32) | secondGlyphIndex;
        }

        internal void InvalidateGlyphPairLookup()
        {
            m_LookupDirty = true;
        }

        internal void ClearLookup()
        {
            m_GlyphPairAdjustmentRecordLookup?.Clear();
            m_CachedLookupSource = null;
            m_CachedLookupCount = -1;
            m_LookupDirty = true;
        }

        internal void RebuildGlyphPairLookup()
        {
            var records = m_GlyphPairAdjustmentRecords;
            if (records == null || records.Count == 0)
            {
                m_GlyphPairAdjustmentRecordLookup?.Clear();
                m_CachedLookupSource = records;
                m_CachedLookupCount = records != null ? 0 : -1;
                m_LookupDirty = false;
                return;
            }

            if (m_GlyphPairAdjustmentRecordLookup == null)
                m_GlyphPairAdjustmentRecordLookup = new Dictionary<ulong, GlyphPairAdjustmentRecord>(records.Count);
            else
                m_GlyphPairAdjustmentRecordLookup.Clear();

            for (int i = 0; i < records.Count; i++)
            {
                var rec = records[i];
                ulong key = MakePairKey(rec.firstAdjustmentRecord.glyphIndex, rec.secondAdjustmentRecord.glyphIndex);
                if (!m_GlyphPairAdjustmentRecordLookup.ContainsKey(key))
                    m_GlyphPairAdjustmentRecordLookup.Add(key, rec);
            }

            m_CachedLookupSource = records;
            m_CachedLookupCount = records.Count;
            m_LookupDirty = false;
        }

        internal bool TryGetGlyphPairAdjustmentRecord(uint firstGlyphIndex, uint secondGlyphIndex, out GlyphPairAdjustmentRecord record)
        {
            var records = m_GlyphPairAdjustmentRecords;
            if (records == null || records.Count == 0)
            {
                record = default;
                return false;
            }

            if (m_LookupDirty || !ReferenceEquals(m_CachedLookupSource, records) || m_CachedLookupCount != records.Count || m_GlyphPairAdjustmentRecordLookup == null)
                RebuildGlyphPairLookup();

            return m_GlyphPairAdjustmentRecordLookup.TryGetValue(MakePairKey(firstGlyphIndex, secondGlyphIndex), out record);
        }

        internal bool TryAddGlyphPairAdjustmentRecord(GlyphPairAdjustmentRecord record)
        {
            if (m_GlyphPairAdjustmentRecords == null)
                m_GlyphPairAdjustmentRecords = new List<GlyphPairAdjustmentRecord>();

            if (m_LookupDirty || !ReferenceEquals(m_CachedLookupSource, m_GlyphPairAdjustmentRecords) || m_CachedLookupCount != m_GlyphPairAdjustmentRecords.Count || m_GlyphPairAdjustmentRecordLookup == null)
                RebuildGlyphPairLookup();

            if (m_GlyphPairAdjustmentRecordLookup == null)
                m_GlyphPairAdjustmentRecordLookup = new Dictionary<ulong, GlyphPairAdjustmentRecord>();

            ulong key = MakePairKey(record.firstAdjustmentRecord.glyphIndex, record.secondAdjustmentRecord.glyphIndex);
            if (m_GlyphPairAdjustmentRecordLookup.ContainsKey(key))
                return false;

            m_GlyphPairAdjustmentRecords.Add(record);
            m_GlyphPairAdjustmentRecordLookup.Add(key, record);
            m_CachedLookupSource = m_GlyphPairAdjustmentRecords;
            m_CachedLookupCount = m_GlyphPairAdjustmentRecords.Count;
            m_LookupDirty = false;
            return true;
        }

        private static int CompareGlyphPairRecords(GlyphPairAdjustmentRecord a, GlyphPairAdjustmentRecord b)
        {
            int cmp = a.firstAdjustmentRecord.glyphIndex.CompareTo(b.firstAdjustmentRecord.glyphIndex);
            if (cmp != 0) return cmp;
            return a.secondAdjustmentRecord.glyphIndex.CompareTo(b.secondAdjustmentRecord.glyphIndex);
        }

        private static int CompareMarkToBaseRecords(MarkToBaseAdjustmentRecord a, MarkToBaseAdjustmentRecord b)
        {
            int cmp = a.baseGlyphID.CompareTo(b.baseGlyphID);
            if (cmp != 0) return cmp;
            return a.markGlyphID.CompareTo(b.markGlyphID);
        }

        private static int CompareMarkToMarkRecords(MarkToMarkAdjustmentRecord a, MarkToMarkAdjustmentRecord b)
        {
            int cmp = a.baseMarkGlyphID.CompareTo(b.baseMarkGlyphID);
            if (cmp != 0) return cmp;
            return a.combiningMarkGlyphID.CompareTo(b.combiningMarkGlyphID);
        }
    }
}
