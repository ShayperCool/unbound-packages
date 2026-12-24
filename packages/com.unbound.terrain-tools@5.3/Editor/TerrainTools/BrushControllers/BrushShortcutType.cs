using System;

namespace UnityEditor.TerrainTools
{
    [Flags]
    public enum BrushShortcutType
    {
        Rotation = 1,
        Size = 2,
        Strength = 4,
        RotationSizeStrength = 7,
    }
}
