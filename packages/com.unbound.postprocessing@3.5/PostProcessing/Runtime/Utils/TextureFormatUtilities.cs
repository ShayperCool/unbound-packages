using System;
using System.Collections.Generic;

namespace UnityEngine.Rendering.PostProcessing
{
    public static class TextureFormatUtilities
    {
        static readonly Dictionary<int, RenderTextureFormat> s_FormatAliasMap = new Dictionary<int, RenderTextureFormat>
        {
            { (int)TextureFormat.Alpha8, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.ARGB4444, RenderTextureFormat.ARGB4444 },
            { (int)TextureFormat.RGB24, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.RGBA32, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.ARGB32, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.RGB565, RenderTextureFormat.RGB565 },
            { (int)TextureFormat.R16, RenderTextureFormat.RHalf },
            { (int)TextureFormat.DXT1, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.DXT5, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.RGBA4444, RenderTextureFormat.ARGB4444 },
            { (int)TextureFormat.BGRA32, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.RHalf, RenderTextureFormat.RHalf },
            { (int)TextureFormat.RGHalf, RenderTextureFormat.RGHalf },
            { (int)TextureFormat.RGBAHalf, RenderTextureFormat.ARGBHalf },
            { (int)TextureFormat.RFloat, RenderTextureFormat.RFloat },
            { (int)TextureFormat.RGFloat, RenderTextureFormat.RGFloat },
            { (int)TextureFormat.RGBAFloat, RenderTextureFormat.ARGBFloat },
            { (int)TextureFormat.RGB9e5Float, RenderTextureFormat.ARGBHalf },
            { (int)TextureFormat.BC4, RenderTextureFormat.R8 },
            { (int)TextureFormat.BC5, RenderTextureFormat.RGHalf },
            { (int)TextureFormat.BC6H, RenderTextureFormat.ARGBHalf },
            { (int)TextureFormat.BC7, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.DXT1Crunched, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.DXT5Crunched, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.PVRTC_RGB2, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.PVRTC_RGBA2, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.PVRTC_RGB4, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.PVRTC_RGBA4, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.ETC_RGB4, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.EAC_R, RenderTextureFormat.R8 },
            { (int)TextureFormat.EAC_R_SIGNED, RenderTextureFormat.R8 },
            { (int)TextureFormat.EAC_RG, RenderTextureFormat.RGHalf },
            { (int)TextureFormat.EAC_RG_SIGNED, RenderTextureFormat.RGHalf },
            { (int)TextureFormat.ETC2_RGB, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.ETC2_RGBA1, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.ETC2_RGBA8, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.ASTC_4x4, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.ASTC_5x5, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.ASTC_6x6, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.ASTC_8x8, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.ASTC_10x10, RenderTextureFormat.ARGB32 },
            { (int)TextureFormat.ASTC_12x12, RenderTextureFormat.ARGB32 },
        };

        public static RenderTextureFormat GetUncompressedRenderTextureFormat(Texture texture)
        {
            if (texture == null)
                throw new ArgumentNullException(nameof(texture));

            if (texture is RenderTexture rt)
                return rt.format;

            if (texture is Texture2D tex2d)
            {
                if (s_FormatAliasMap.TryGetValue((int)tex2d.format, out var outFormat))
                    return outFormat;
                throw new NotSupportedException($"Texture format '{tex2d.format}' is not supported.");
            }

            return RenderTextureFormat.Default;
        }
    }
}
