// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial class TMP_SpriteCharacter : global::TMPro.TMP_TextElement
    {
        [global::UnityEngine.SerializeField]
        private string m_Name;
        public string name { get { return default(string); } set { } }
        public TMP_SpriteCharacter() { }
        public TMP_SpriteCharacter(uint unicode, global::TMPro.TMP_SpriteAsset spriteAsset, global::TMPro.TMP_SpriteGlyph glyph) { }
        public TMP_SpriteCharacter(uint unicode, global::TMPro.TMP_SpriteGlyph glyph) { }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
