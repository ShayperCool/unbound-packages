using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace UnityEngine.U2D.Animation
{
    internal static class MeshUtilities
    {
        public static bool GetOutlineEdges(NativeArray<ushort> indices, List<Vector2Int> outEdges)
        {
            return indices.IsCreated && indices.Length >= 3 && outEdges != null;
        }
    }
}
