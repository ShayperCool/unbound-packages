// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEngine.Polybrush
{
    internal enum PlacementDirection
    {
        SurfaceNormal = 0,
        Up = 1,
        Down = 2,
        Left = 3,
        Right = 4,
        Forward = 5,
        Backward = 6
    }

    internal static class PlacementDirectionUtility
    {
        internal static Vector3 ToVector3(this PlacementDirection dir, Vector3 surfaceNormal)
        {
            switch (dir)
            {
                case PlacementDirection.Up: return Vector3.up;
                case PlacementDirection.Down: return Vector3.down;
                case PlacementDirection.Left: return Vector3.left;
                case PlacementDirection.Right: return Vector3.right;
                case PlacementDirection.Forward: return Vector3.forward;
                case PlacementDirection.Backward: return Vector3.back;
                default: return surfaceNormal.sqrMagnitude > 1e-8f ? surfaceNormal.normalized : Vector3.up;
            }
        }
    }
}
