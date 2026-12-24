// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial struct LigatureSubstitutionRecord
    {
        [global::UnityEngine.SerializeField]
        private uint[] m_ComponentGlyphIDs;
        [global::UnityEngine.SerializeField]
        private uint m_LigatureGlyphID;
        public uint[] componentGlyphIDs { get { return default(uint[]); } set { } }
        public uint ligatureGlyphID { get { return default(uint); } set { } }
        public static bool operator ==(global::TMPro.LigatureSubstitutionRecord lhs, global::TMPro.LigatureSubstitutionRecord rhs) { return default(bool); }
        public static bool operator !=(global::TMPro.LigatureSubstitutionRecord lhs, global::TMPro.LigatureSubstitutionRecord rhs) { return default(bool); }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
