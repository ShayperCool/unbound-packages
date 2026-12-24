// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial struct MultipleSubstitutionRecord
    {
        [global::UnityEngine.SerializeField]
        private uint m_TargetGlyphID;
        [global::UnityEngine.SerializeField]
        private uint[] m_SubstituteGlyphIDs;
        public uint[] substituteGlyphIDs { get { return default(uint[]); } set { } }
        public uint targetGlyphID { get { return default(uint); } set { } }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
