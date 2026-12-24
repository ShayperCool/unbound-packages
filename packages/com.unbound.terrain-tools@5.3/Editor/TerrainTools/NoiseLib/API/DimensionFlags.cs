using System;

namespace UnityEditor.TerrainTools
{
    [Flags]
    internal enum NoiseDimensionFlags
    {
        None = 0,
        _1D = 1,
        _2D = 2,
        _3D = 4,
        All = 7,
    }
}
