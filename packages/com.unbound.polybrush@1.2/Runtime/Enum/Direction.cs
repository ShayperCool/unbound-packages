// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEngine.Polybrush
{
    internal enum PolyDirection
    {
        BrushNormal = 0,
        VertexNormal = 1,
        Up = 2,
        Right = 3,
        Forward = 4
    }

    internal static class DirectionUtil
    {
        internal static Vector3 ToVector3(this PolyDirection dir)
        {
            switch (dir)
            {
                case PolyDirection.Up:
                    return Vector3.up;
                case PolyDirection.Right:
                    return Vector3.right;
                case PolyDirection.Forward:
                    return Vector3.forward;
                default:
                    return Vector3.zero;
            }
        }
    }
}
