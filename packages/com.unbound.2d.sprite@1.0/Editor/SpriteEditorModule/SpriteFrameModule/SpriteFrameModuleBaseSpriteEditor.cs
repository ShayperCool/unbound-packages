#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal abstract partial class SpriteFrameModuleBase
    {
        protected bool HasSelectedSprite => spriteEditor != null && spriteEditor.selectedSpriteRect != null;

        protected SpriteImportMode spriteImportMode
        {
            get
            {
                var dp = spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>();
                return dp != null ? dp.spriteImportMode : SpriteImportMode.None;
            }
        }

        protected void GetTextureActualWidthAndHeight(out int width, out int height)
        {
            var texDp = spriteEditor?.GetDataProvider<ITextureDataProvider>();
            if (texDp != null)
            {
                texDp.GetTextureActualWidthAndHeight(out width, out height);
            }
            else
            {
                width = 0;
                height = 0;
            }
        }
    }
}
#endif
