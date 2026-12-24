#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

namespace UnityEditor.U2D.Sprites
{
    internal class SpriteDataExt : SpriteRect
    {
        public float tessellationDetail;
        public long internalID;
        public int originalSerializedIndex = -1;

        // Optional sub-data buffers: remain null until explicitly staged by Set* (or preloaded before structural reorder)
        public List<SpriteBone> spriteBone;
        public List<Vector2[]> spriteOutline;
        public List<Vector2[]> spritePhysicsOutline;
        public Vertex2DMetaData[] vertices;
        public int[] indices;
        public Vector2Int[] edges;

        public SpriteDataExt()
        {
        }

        public SpriteDataExt(SpriteRect source)
        {
            CopyFromSpriteRect(source);
        }

        public void CopyFromSpriteRect(SpriteRect source)
        {
            if (source == null)
                return;
            name = source.name;
            originalName = source.originalName;
            rect = source.rect;
            alignment = source.alignment;
            pivot = source.pivot;
            border = source.border;
            customData = source.customData;
            CopySpriteIDFrom(source);
        }

        public SpriteRect CloneAsSpriteRect()
        {
            var copy = new SpriteRect
            {
                name = name,
                originalName = originalName,
                rect = rect,
                alignment = alignment,
                pivot = pivot,
                border = border,
                customData = customData
            };
            copy.CopySpriteIDFrom(this);
            return copy;
        }

        public static Vector2 GetPivotValue(SpriteAlignment alignment, Vector2 customOffset)
        {
            switch (alignment)
            {
                case SpriteAlignment.BottomLeft:
                    return new Vector2(0f, 0f);
                case SpriteAlignment.BottomCenter:
                    return new Vector2(0.5f, 0f);
                case SpriteAlignment.BottomRight:
                    return new Vector2(1f, 0f);
                case SpriteAlignment.LeftCenter:
                    return new Vector2(0f, 0.5f);
                case SpriteAlignment.Center:
                    return new Vector2(0.5f, 0.5f);
                case SpriteAlignment.RightCenter:
                    return new Vector2(1f, 0.5f);
                case SpriteAlignment.TopLeft:
                    return new Vector2(0f, 1f);
                case SpriteAlignment.TopCenter:
                    return new Vector2(0.5f, 1f);
                case SpriteAlignment.TopRight:
                    return new Vector2(1f, 1f);
                case SpriteAlignment.Custom:
                default:
                    return customOffset;
            }
        }
    }
}
#endif
