// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial class TMP_SpriteGlyph : global::UnityEngine.TextCore.Glyph
    {
        public global::UnityEngine.Sprite sprite;
        public TMP_SpriteGlyph() { }
        public TMP_SpriteGlyph(uint index, global::UnityEngine.TextCore.GlyphMetrics metrics, global::UnityEngine.TextCore.GlyphRect glyphRect, float scale, int atlasIndex)
            : base(index, metrics, glyphRect, scale, atlasIndex) { }
        public TMP_SpriteGlyph(uint index, global::UnityEngine.TextCore.GlyphMetrics metrics, global::UnityEngine.TextCore.GlyphRect glyphRect, float scale, int atlasIndex, global::UnityEngine.Sprite sprite)
            : base(index, metrics, glyphRect, scale, atlasIndex)
        {
            this.sprite = sprite;
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
