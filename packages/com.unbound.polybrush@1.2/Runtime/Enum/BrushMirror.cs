// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using UnityEngine;

namespace UnityEngine.Polybrush
{
    [Flags]
    internal enum BrushMirror
    {
        None = 0x0,
        X = 0x1,
        Y = 0x2,
        Z = 0x4
    }

    internal static class BrushMirrorUtility
    {
        internal static Vector3 ToVector3(this BrushMirror mirror)
        {
            return new Vector3(
                (mirror & BrushMirror.X) != 0 ? -1f : 1f,
                (mirror & BrushMirror.Y) != 0 ? -1f : 1f,
                (mirror & BrushMirror.Z) != 0 ? -1f : 1f);
        }
    }
}
