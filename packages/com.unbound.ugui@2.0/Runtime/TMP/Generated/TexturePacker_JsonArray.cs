// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro.SpriteAssetUtilities
{
    public partial class TexturePacker_JsonArray
    {
        public TexturePacker_JsonArray() { }
        [global::System.Serializable]
        public partial struct Frame
        {
            public string filename;
            public global::TMPro.SpriteAssetUtilities.TexturePacker_JsonArray.SpriteFrame frame;
            public global::UnityEngine.Vector2 pivot;
            public bool rotated;
            public global::TMPro.SpriteAssetUtilities.TexturePacker_JsonArray.SpriteSize sourceSize;
            public global::TMPro.SpriteAssetUtilities.TexturePacker_JsonArray.SpriteFrame spriteSourceSize;
            public bool trimmed;
        }
        [global::System.Serializable]
        public partial struct Meta
        {
            public string app;
            public string format;
            public string image;
            public float scale;
            public global::TMPro.SpriteAssetUtilities.TexturePacker_JsonArray.SpriteSize size;
            public string smartupdate;
            public string version;
        }
        [global::System.Serializable]
        public partial class SpriteDataObject
        {
            public global::System.Collections.Generic.List<global::TMPro.SpriteAssetUtilities.TexturePacker_JsonArray.Frame> frames;
            public global::TMPro.SpriteAssetUtilities.TexturePacker_JsonArray.Meta meta;
            public SpriteDataObject() { }
        }
        [global::System.Serializable]
        public partial struct SpriteFrame
        {
            public float h;
            public float w;
            public float x;
            public float y;
            public override string ToString() { return default(string); }
        }
        [global::System.Serializable]
        public partial struct SpriteSize
        {
            public float h;
            public float w;
            public override string ToString() { return default(string); }
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
