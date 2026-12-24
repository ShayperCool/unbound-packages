#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;

namespace UnityEditor.U2D.PSD
{
    [Serializable]
    internal class SpriteOutline
    {
        [SerializeField]
        public Vector2[] outline;
    }

    [Serializable]
    internal class SpriteMetaData : SpriteRect
    {
        public List<SpriteBone> spriteBone;
        public List<SpriteOutline> spriteOutline;
        public List<Vertex2DMetaData> vertices;
        public List<SpriteOutline> spritePhysicsOutline;
        public int[] indices;
        public Vector2Int[] edges;
        public float tessellationDetail;
        public Vector2Int uvTransform;
        public Vector2 spritePosition;

        public SpriteMetaData()
        {
        }

        public SpriteMetaData(SpriteRect sr)
        {
            if (sr == null)
                return;
            name = sr.name;
            pivot = sr.pivot;
            alignment = sr.alignment;
            border = sr.border;
            rect = sr.rect;
            customData = sr.customData;
            spriteID = sr.spriteID;
        }
    }
}
#endif
