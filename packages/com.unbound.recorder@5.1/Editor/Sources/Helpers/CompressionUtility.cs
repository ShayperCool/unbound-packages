// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    public static class CompressionUtility
    {
        public enum EXRCompressionType
        {
            None = 0,
            RLE = 1,
            Zip = 2,
            PIZ = 3,
            Zips = 4,
            B44 = 5,
            B44a = 6,
            DWAA = 7,
            DWAB = 8
        }

        internal static Texture2D.EXRFlags ToTexture2DExrFlags(EXRCompressionType compression, bool output32BitFloat = false)
        {
            Texture2D.EXRFlags flags = output32BitFloat ? Texture2D.EXRFlags.OutputAsFloat : Texture2D.EXRFlags.None;
            switch (compression)
            {
                case EXRCompressionType.None:
                    return flags;
                case EXRCompressionType.RLE:
                    return flags | Texture2D.EXRFlags.CompressRLE;
                case EXRCompressionType.PIZ:
                    return flags | Texture2D.EXRFlags.CompressPIZ;
                case EXRCompressionType.Zip:
                case EXRCompressionType.Zips:
                case EXRCompressionType.B44:
                case EXRCompressionType.B44a:
                case EXRCompressionType.DWAA:
                case EXRCompressionType.DWAB:
                default:
                    return flags | Texture2D.EXRFlags.CompressZIP;
            }
        }
    }
}
