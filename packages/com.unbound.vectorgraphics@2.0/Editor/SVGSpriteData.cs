// Clean-room Unbound VectorGraphics Editor Sprite Metadata (MIT License)
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Unity.VectorGraphics.Editor
{
    [Serializable]
    internal class OutlineData
    {
        public Vector2[] Vertices;
    }

    [Serializable]
    internal class SVGSpriteData
    {
        public float TessellationDetail;

        [NonSerialized]
        public SpriteRect SpriteRect;

        public List<OutlineData> PhysicsOutlines;
    }
}
