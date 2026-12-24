#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal static class SpriteEditorUtility
    {
        public static Vector2 GetPivotValue(SpriteAlignment alignment, Vector2 customOffset)
        {
            return SpriteDataExt.GetPivotValue(alignment, customOffset);
        }

        public static Rect RoundedRect(Rect rect)
        {
            return new Rect(
                Mathf.RoundToInt(rect.xMin),
                Mathf.RoundToInt(rect.yMin),
                Mathf.RoundToInt(rect.xMax) - Mathf.RoundToInt(rect.xMin),
                Mathf.RoundToInt(rect.yMax) - Mathf.RoundToInt(rect.yMin));
        }

        public static Rect ClampedRect(Rect rect, Rect clamp, bool maintainSize)
        {
            Rect r = new Rect(rect);
            if (maintainSize)
            {
                float x = Mathf.Clamp(r.x, clamp.xMin, Mathf.Max(clamp.xMin, clamp.xMax - r.width));
                float y = Mathf.Clamp(r.y, clamp.yMin, Mathf.Max(clamp.yMin, clamp.yMax - r.height));
                return new Rect(x, y, Mathf.Min(r.width, clamp.width), Mathf.Min(r.height, clamp.height));
            }
            float xMin = Mathf.Clamp(r.xMin, clamp.xMin, clamp.xMax);
            float yMin = Mathf.Clamp(r.yMin, clamp.yMin, clamp.yMax);
            float xMax = Mathf.Clamp(r.xMax, xMin, clamp.xMax);
            float yMax = Mathf.Clamp(r.yMax, yMin, clamp.yMax);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }
    }
}
#endif
