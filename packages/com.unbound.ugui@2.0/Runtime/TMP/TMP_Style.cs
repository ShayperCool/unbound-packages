// Clean-room Unbound TMP_Style (MIT License)
using System;
using UnityEngine;

namespace TMPro
{
    [Serializable]
    public partial class TMP_Style
    {
        internal static TMP_Style k_NormalStyle;

        public static TMP_Style NormalStyle => k_NormalStyle ?? (k_NormalStyle = new TMP_Style("Normal", string.Empty, string.Empty));

        [SerializeField] private string m_Name;
        [SerializeField] private int m_HashCode;
        [SerializeField] private string m_OpeningDefinition;
        [SerializeField] private string m_ClosingDefinition;
        [SerializeField] private uint[] m_OpeningTagArray;
        [SerializeField] private uint[] m_ClosingTagArray;

        internal uint[] m_OpeningTagUnicodeArray;
        internal uint[] m_ClosingTagUnicodeArray;

        public string name
        {
            get => m_Name;
            set
            {
                if (value != m_Name)
                {
                    m_Name = value;
                    m_HashCode = TMP_TextParsingUtilities.GetHashCode(m_Name);
                }
            }
        }

        public int hashCode
        {
            get => m_HashCode;
            set { if (value != m_HashCode) m_HashCode = value; }
        }

        public string styleOpeningDefinition => m_OpeningDefinition;
        public string styleClosingDefinition => m_ClosingDefinition;
        public uint[] styleOpeningTagArray => m_OpeningTagArray;
        public uint[] styleClosingTagArray => m_ClosingTagArray;

        internal TMP_Style(string styleName, string styleOpeningDefinition, string styleClosingDefinition)
        {
            m_Name = styleName;
            m_HashCode = TMP_TextParsingUtilities.GetHashCode(styleName);
            m_OpeningDefinition = styleOpeningDefinition;
            m_ClosingDefinition = styleClosingDefinition;
            RefreshStyle();
        }

        public void RefreshStyle()
        {
            m_HashCode = TMP_TextParsingUtilities.GetHashCode(m_Name);
            string open = m_OpeningDefinition ?? string.Empty;
            string close = m_ClosingDefinition ?? string.Empty;

            m_OpeningTagArray = new uint[open.Length];
            m_OpeningTagUnicodeArray = new uint[open.Length];
            for (int i = 0; i < open.Length; i++)
            {
                m_OpeningTagArray[i] = open[i];
                m_OpeningTagUnicodeArray[i] = open[i];
            }

            m_ClosingTagArray = new uint[close.Length];
            m_ClosingTagUnicodeArray = new uint[close.Length];
            for (int i = 0; i < close.Length; i++)
            {
                m_ClosingTagArray[i] = close[i];
                m_ClosingTagUnicodeArray[i] = close[i];
            }
        }
    }
}
