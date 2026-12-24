// Clean-room Unbound TMP_StyleSheet (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace TMPro
{
    [Serializable]
    public partial class TMP_StyleSheet : ScriptableObject
    {
        [SerializeField] private List<TMP_Style> m_StyleList = new List<TMP_Style>(1);
        private Dictionary<int, TMP_Style> m_StyleLookupDictionary;

        internal List<TMP_Style> styles => m_StyleList;

        private void Reset()
        {
            LoadStyleDictionaryInternal();
        }

        public TMP_Style GetStyle(int hashCode)
        {
            if (m_StyleLookupDictionary == null)
                LoadStyleDictionaryInternal();
            return m_StyleLookupDictionary.TryGetValue(hashCode, out var style) ? style : null;
        }

        public TMP_Style GetStyle(string name)
        {
            int hashCode = TMP_TextParsingUtilities.GetHashCode(name);
            return GetStyle(hashCode);
        }

        public void RefreshStyles()
        {
            LoadStyleDictionaryInternal();
        }

        private void LoadStyleDictionaryInternal()
        {
            if (m_StyleLookupDictionary == null)
                m_StyleLookupDictionary = new Dictionary<int, TMP_Style>();
            else
                m_StyleLookupDictionary.Clear();

            if (m_StyleList == null)
                m_StyleList = new List<TMP_Style>();

            for (int i = 0; i < m_StyleList.Count; i++)
            {
                var st = m_StyleList[i];
                if (st == null) continue;
                st.RefreshStyle();
                if (!m_StyleLookupDictionary.ContainsKey(st.hashCode))
                    m_StyleLookupDictionary.Add(st.hashCode, st);
            }

            int normalHash = TMP_TextParsingUtilities.GetHashCode("Normal");
            if (!m_StyleLookupDictionary.ContainsKey(normalHash))
                m_StyleLookupDictionary.Add(normalHash, TMP_Style.NormalStyle);
        }
    }
}
