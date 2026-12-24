// Clean-room Unbound VectorGraphics Internal Engine Bridge (MIT License)
using System.Collections.Generic;
using UnityEngine;

namespace Unity.VectorGraphics
{
    internal static partial class InternalBridge
    {
        internal static Sprite CreateSprite(Rect rect, Vector2 pivot, float pixelsToUnits, Texture2D texture)
        {
            return Sprite.Create(rect, pivot, pixelsToUnits, texture);
        }

        internal static void OverridePhysicsShape(Sprite sprite, IList<Vector2[]> physicsShapes)
        {
            if (sprite != null && physicsShapes != null)
            {
                sprite.OverridePhysicsShape(physicsShapes);
            }
        }
    }
}
