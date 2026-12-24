// Clean-room HDROutputUtils implementation for color gamut encoding, colorspace mapping, and shader keyword configuration.
using System;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public static partial class HDROutputUtils
    {
        private static readonly int s_HDRColorSpaceId = Shader.PropertyToID("_HDRColorspace");
        private static readonly int s_HDREncodingId = Shader.PropertyToID("_HDREncoding");

        [Flags]
        public enum Operation
        {
            None = 0,
            ColorConversion = 1,
            ColorEncoding = 2,
        }

        public static partial class ShaderKeywords
        {
            public const string HDR_COLORSPACE_CONVERSION = "HDR_COLORSPACE_CONVERSION";
            public const string HDR_COLORSPACE_CONVERSION_AND_ENCODING = "HDR_COLORSPACE_CONVERSION_AND_ENCODING";
            public const string HDR_ENCODING = "HDR_ENCODING";
            public const string HDR_INPUT = "HDR_INPUT";
        }

        public partial struct HDRDisplayInformation
        {
            public int maxFullFrameToneMapLuminance;
            public int maxToneMapLuminance;
            public int minToneMapLuminance;
            public float paperWhiteNits;

            public HDRDisplayInformation(int maxFullFrameToneMapLuminance, int maxToneMapLuminance, int minToneMapLuminance, float hdrPaperWhiteNits)
            {
                this.maxFullFrameToneMapLuminance = maxFullFrameToneMapLuminance;
                this.maxToneMapLuminance = maxToneMapLuminance;
                this.minToneMapLuminance = minToneMapLuminance;
                this.paperWhiteNits = hdrPaperWhiteNits;
            }
        }

        public static bool GetColorSpaceForGamut(ColorGamut gamut, out int colorspace)
        {
            switch (gamut)
            {
                case ColorGamut.Rec709:
                case ColorGamut.sRGB:
                    colorspace = (int)HDRColorspace.Rec709;
                    return true;
                case ColorGamut.Rec2020:
                case ColorGamut.HDR10:
                case ColorGamut.DolbyHDR:
                    colorspace = (int)HDRColorspace.Rec2020;
                    return true;
                case ColorGamut.DisplayP3:
                    colorspace = (int)HDRColorspace.P3D65;
                    return true;
                default:
                    colorspace = (int)HDRColorspace.Rec709;
                    return false;
            }
        }

        public static bool GetColorEncodingForGamut(ColorGamut gamut, out int encoding)
        {
            switch (gamut)
            {
                case ColorGamut.sRGB:
                case ColorGamut.DisplayP3:
                    encoding = (int)HDREncoding.sRGB;
                    return true;
                case ColorGamut.Rec709:
                case ColorGamut.Rec2020:
                    encoding = (int)HDREncoding.Linear;
                    return true;
                case ColorGamut.HDR10:
                case ColorGamut.DolbyHDR:
                    encoding = (int)HDREncoding.PQ;
                    return true;
                default:
                    encoding = (int)HDREncoding.Linear;
                    return false;
            }
        }

        public static void ConfigureHDROutput(Material material, ColorGamut gamut, Operation operations)
        {
            if (material == null)
                return;
            ConfigureHDROutput(material, operations);
            if (GetColorSpaceForGamut(gamut, out int cs))
                material.SetInteger(s_HDRColorSpaceId, cs);
            if (GetColorEncodingForGamut(gamut, out int enc))
                material.SetInteger(s_HDREncodingId, enc);
        }

        public static void ConfigureHDROutput(Material material, Operation operations)
        {
            if (material == null)
                return;
            bool conv = (operations & Operation.ColorConversion) != 0;
            bool enc = (operations & Operation.ColorEncoding) != 0;
            CoreUtils.SetKeyword(material, ShaderKeywords.HDR_COLORSPACE_CONVERSION, conv && !enc);
            CoreUtils.SetKeyword(material, ShaderKeywords.HDR_ENCODING, !conv && enc);
            CoreUtils.SetKeyword(material, ShaderKeywords.HDR_COLORSPACE_CONVERSION_AND_ENCODING, conv && enc);
            CoreUtils.SetKeyword(material, ShaderKeywords.HDR_INPUT, operations != Operation.None);
        }

        public static void ConfigureHDROutput(MaterialPropertyBlock properties, ColorGamut gamut)
        {
            if (properties == null)
                return;
            if (GetColorSpaceForGamut(gamut, out int cs))
                properties.SetInteger(s_HDRColorSpaceId, cs);
            if (GetColorEncodingForGamut(gamut, out int enc))
                properties.SetInteger(s_HDREncodingId, enc);
        }

        public static void ConfigureHDROutput(ComputeShader computeShader, ColorGamut gamut, Operation operations)
        {
            if (computeShader == null)
                return;
            bool conv = (operations & Operation.ColorConversion) != 0;
            bool enc = (operations & Operation.ColorEncoding) != 0;
            CoreUtils.SetKeyword(computeShader, ShaderKeywords.HDR_COLORSPACE_CONVERSION, conv && !enc);
            CoreUtils.SetKeyword(computeShader, ShaderKeywords.HDR_ENCODING, !conv && enc);
            CoreUtils.SetKeyword(computeShader, ShaderKeywords.HDR_COLORSPACE_CONVERSION_AND_ENCODING, conv && enc);
            CoreUtils.SetKeyword(computeShader, ShaderKeywords.HDR_INPUT, operations != Operation.None);
            if (GetColorSpaceForGamut(gamut, out int cs))
                computeShader.SetInt(s_HDRColorSpaceId, cs);
            if (GetColorEncodingForGamut(gamut, out int encVal))
                computeShader.SetInt(s_HDREncodingId, encVal);
        }

        public static bool IsShaderVariantValid(ShaderKeywordSet shaderKeywordSet, bool isHDREnabled)
        {
            bool hasHdr = shaderKeywordSet.IsEnabled(new ShaderKeyword(ShaderKeywords.HDR_INPUT))
                || shaderKeywordSet.IsEnabled(new ShaderKeyword(ShaderKeywords.HDR_COLORSPACE_CONVERSION))
                || shaderKeywordSet.IsEnabled(new ShaderKeyword(ShaderKeywords.HDR_ENCODING))
                || shaderKeywordSet.IsEnabled(new ShaderKeyword(ShaderKeywords.HDR_COLORSPACE_CONVERSION_AND_ENCODING));
            return isHDREnabled || !hasHdr;
        }
    }
}
