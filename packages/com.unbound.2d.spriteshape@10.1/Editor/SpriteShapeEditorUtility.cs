using UnityEngine;
using UnityEngine.U2D;

namespace UnityEditor.U2D.SpriteShape
{
    internal static class SpriteShapeEditorUtility
    {
        internal static void SetShapeFromProfile(SpriteShapeController controller, UnityEngine.U2D.SpriteShape profile)
        {
            if (controller == null)
                return;
            controller.spriteShape = profile;
            controller.RefreshSpriteShape();
        }
    }
}
