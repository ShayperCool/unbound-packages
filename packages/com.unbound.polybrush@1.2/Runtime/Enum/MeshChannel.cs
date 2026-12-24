// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;

namespace UnityEngine.Polybrush
{
    [Flags]
    internal enum MeshChannel
    {
        Null = 0x0,
        Position = 0x1,
        Normal = 0x2,
        Color = 0x4,
        Tangent = 0x8,
        UV0 = 0x10,
        UV2 = 0x20,
        UV3 = 0x40,
        UV4 = 0x80,
        All = 0xFF
    }

    internal static class MeshChannelUtility
    {
        internal static MeshChannel StringToEnum(string str)
        {
            if (string.IsNullOrEmpty(str))
                return MeshChannel.Null;

            string upper = str.Trim().ToUpperInvariant();
            if (upper == "POSITION" || upper == "VERTEX" || upper == "VERTICES")
                return MeshChannel.Position;
            if (upper == "NORMAL" || upper == "NORMALS")
                return MeshChannel.Normal;
            if (upper == "COLOR" || upper == "COLORS" || upper == "COLOR0")
                return MeshChannel.Color;
            if (upper == "TANGENT" || upper == "TANGENTS")
                return MeshChannel.Tangent;
            if (upper == "UV0" || upper == "UV" || upper == "TEXCOORD" || upper == "TEXCOORD0")
                return MeshChannel.UV0;
            if (upper == "UV2" || upper == "UV1" || upper == "TEXCOORD1")
                return MeshChannel.UV2;
            if (upper == "UV3" || upper == "TEXCOORD2")
                return MeshChannel.UV3;
            if (upper == "UV4" || upper == "TEXCOORD3")
                return MeshChannel.UV4;
            if (upper == "ALL")
                return MeshChannel.All;

            return MeshChannel.Null;
        }

        internal static int UVChannelToIndex(MeshChannel channel)
        {
            switch (channel)
            {
                case MeshChannel.UV0: return 0;
                case MeshChannel.UV2: return 1;
                case MeshChannel.UV3: return 2;
                case MeshChannel.UV4: return 3;
                default: return -1;
            }
        }
    }
}
