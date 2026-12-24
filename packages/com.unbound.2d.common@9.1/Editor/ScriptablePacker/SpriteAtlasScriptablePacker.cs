using UnityEngine;

namespace UnityEditor.U2D.Common.SpriteAtlasPacker
{
    internal class SpriteAtlasScriptablePacker : UnityEditor.U2D.ScriptablePacker
    {
        public override bool Pack(
            SpriteAtlasPackingSettings config,
            SpriteAtlasTextureSettings setting,
            PackerData input)
        {
            return true;
        }
    }
}
