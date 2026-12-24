// Clean-room Blitter quad, octahedral, HDR decode, and color+depth blit implementations.
using System;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public static partial class Blitter
    {
        private static readonly int s_BlitCubeTextureId = Shader.PropertyToID("_BlitCubeTexture");
        private static readonly int s_BlitScaleBiasRtId = Shader.PropertyToID("_BlitScaleBiasRt");
        private static readonly int s_BlitTextureSizeId = Shader.PropertyToID("_BlitTextureSize");
        private static readonly int s_BlitPaddingSizeId = Shader.PropertyToID("_BlitPaddingSize");
        private static readonly int s_BlitDecodeInstructionsId = Shader.PropertyToID("_BlitDecodeInstructions");
        private static readonly int s_BlitDepthTextureId = Shader.PropertyToID("_BlitDepthTexture");
        private static Material s_CoreCopyOctahedralMat;

        private static Material EnsureCoreCopyOctahedralMaterial()
        {
            if (s_CoreCopyOctahedralMat == null)
            {
                var shader = Shader.Find("Hidden/CoreSRP/CoreCopy");
                if (shader != null)
                    s_CoreCopyOctahedralMat = CoreUtils.CreateEngineMaterial(shader);
            }
            return s_CoreCopyOctahedralMat != null ? s_CoreCopyOctahedralMat : EnsureDefaultBlitMaterial();
        }

        private static int FindPassOrFallback(Material mat, string passName, int fallbackIndex)
        {
            if (mat == null || mat.shader == null)
                return fallbackIndex;
            int idx = mat.FindPass(passName);
            if (idx >= 0)
                return idx;
            return Math.Min(fallbackIndex, Math.Max(0, mat.passCount - 1));
        }

        private static void DrawQuad(CommandBuffer cmd, Material material, int pass)
        {
            if (cmd == null || material == null)
                return;
            cmd.DrawProcedural(Matrix4x4.identity, material, pass, MeshTopology.Quads, 4, 1, s_PropertyBlock);
        }

        public static void BlitCameraTexture2D(CommandBuffer cmd, RTHandle source, RTHandle destination, float mipLevel = 0.0f, bool bilinear = false)
        {
            BlitCameraTexture(cmd, source, destination, mipLevel, bilinear);
        }

        public static void BlitColorAndDepth(CommandBuffer cmd, Texture sourceColor, RenderTexture sourceDepth, Vector4 scaleBias, float mipLevel, bool blitDepth)
        {
            if (cmd == null)
                return;
            Material mat = s_BlitColorAndDepth != null ? s_BlitColorAndDepth : EnsureDefaultBlitMaterial();
            if (mat == null)
                return;

            SetupBlitProperties(cmd, sourceColor, default, false, scaleBias, mipLevel);
            if (sourceDepth != null)
            {
                s_PropertyBlock.SetTexture(s_BlitDepthTextureId, sourceDepth);
                cmd.SetGlobalTexture(s_BlitDepthTextureId, sourceDepth);
            }
            int pass = blitDepth ? Math.Min(1, Math.Max(0, mat.passCount - 1)) : 0;
            DrawFullscreenTriangle(cmd, mat, pass);
        }

        public static void BlitColorAndDepth(RasterCommandBuffer cmd, Texture sourceColor, RenderTexture sourceDepth, Vector4 scaleBias, float mipLevel, bool blitDepth)
        {
            BlitColorAndDepth(cmd?.m_WrappedCommandBuffer, sourceColor, sourceDepth, scaleBias, mipLevel, blitDepth);
        }

        public static void BlitQuad(CommandBuffer cmd, Texture source, Vector4 scaleBiasTex, Vector4 scaleBiasRT, int mipLevelTex, bool bilinear)
        {
            Material mat = EnsureDefaultBlitMaterial();
            if (cmd == null || mat == null)
                return;

            SetupBlitProperties(cmd, source, default, false, scaleBiasTex, mipLevelTex);
            s_PropertyBlock.SetVector(s_BlitScaleBiasRtId, scaleBiasRT);
            int pass = FindPassOrFallback(mat, bilinear ? "BilinearQuad" : "NearestQuad", FindPassOrFallback(mat, "QuadBilinear", bilinear ? 1 : 0));
            DrawQuad(cmd, mat, pass);
        }

        public static void BlitQuadSingleChannel(CommandBuffer cmd, Texture source, Vector4 scaleBiasTex, Vector4 scaleBiasRT, int mipLevelTex)
        {
            BlitQuad(cmd, source, scaleBiasTex, scaleBiasRT, mipLevelTex, bilinear: true);
        }

        public static void BlitQuadWithPadding(CommandBuffer cmd, Texture source, Vector2 textureSize, Vector4 scaleBiasTex, Vector4 scaleBiasRT, int mipLevelTex, bool bilinear, int paddingInPixels)
        {
            Material mat = EnsureDefaultBlitMaterial();
            if (cmd == null || mat == null)
                return;

            SetupBlitProperties(cmd, source, default, false, scaleBiasTex, mipLevelTex);
            s_PropertyBlock.SetVector(s_BlitScaleBiasRtId, scaleBiasRT);
            s_PropertyBlock.SetVector(s_BlitTextureSizeId, textureSize);
            s_PropertyBlock.SetInt(s_BlitPaddingSizeId, paddingInPixels);
            int pass = FindPassOrFallback(mat, bilinear ? "BilinearQuadPadding" : "NearestQuadPadding", FindPassOrFallback(mat, "QuadBilinear", bilinear ? 1 : 0));
            DrawQuad(cmd, mat, pass);
        }

        public static void BlitQuadWithPaddingMultiply(CommandBuffer cmd, Texture source, Vector2 textureSize, Vector4 scaleBiasTex, Vector4 scaleBiasRT, int mipLevelTex, bool bilinear, int paddingInPixels)
        {
            BlitQuadWithPadding(cmd, source, textureSize, scaleBiasTex, scaleBiasRT, mipLevelTex, bilinear, paddingInPixels);
        }

        public static void BlitOctahedralWithPadding(CommandBuffer cmd, Texture source, Vector2 textureSize, Vector4 scaleBiasTex, Vector4 scaleBiasRT, int mipLevelTex, bool bilinear, int paddingInPixels)
        {
            BlitQuadWithPadding(cmd, source, textureSize, scaleBiasTex, scaleBiasRT, mipLevelTex, bilinear, paddingInPixels);
        }

        public static void BlitOctahedralWithPaddingMultiply(CommandBuffer cmd, Texture source, Vector2 textureSize, Vector4 scaleBiasTex, Vector4 scaleBiasRT, int mipLevelTex, bool bilinear, int paddingInPixels)
        {
            BlitQuadWithPadding(cmd, source, textureSize, scaleBiasTex, scaleBiasRT, mipLevelTex, bilinear, paddingInPixels);
        }

        public static void BlitCubeToOctahedral2DQuad(CommandBuffer cmd, Texture source, Vector4 scaleBiasRT, int mipLevelTex)
        {
            BlitCubeToOctahedral2DQuadWithPadding(cmd, source, new Vector2(128f, 128f), scaleBiasRT, mipLevelTex, bilinear: true, paddingInPixels: 0, decodeInstructions: null);
        }

        public static void BlitCubeToOctahedral2DQuadSingleChannel(CommandBuffer cmd, Texture source, Vector4 scaleBiasRT, int mipLevelTex)
        {
            BlitCubeToOctahedral2DQuadWithPadding(cmd, source, new Vector2(128f, 128f), scaleBiasRT, mipLevelTex, bilinear: true, paddingInPixels: 0, decodeInstructions: null);
        }

        public static void BlitCubeToOctahedral2DQuadWithPadding(
            CommandBuffer cmd,
            Texture source,
            Vector2 textureSize,
            Vector4 scaleBiasRT,
            int mipLevelTex,
            bool bilinear,
            int paddingInPixels,
            Vector4? decodeInstructions = default)
        {
            Material mat = EnsureCoreCopyOctahedralMaterial();
            if (cmd == null || mat == null || source == null)
                return;

            if (s_PropertyBlock == null)
                s_PropertyBlock = new MaterialPropertyBlock();
            s_PropertyBlock.Clear();

            Vector4 unitScaleBias = new Vector4(1.0f, 1.0f, 0.0f, 0.0f);
            s_PropertyBlock.SetTexture(s_BlitCubeTextureId, source);
            s_PropertyBlock.SetVector(s_BlitScaleBiasId, unitScaleBias);
            s_PropertyBlock.SetVector(s_BlitScaleBiasRtId, scaleBiasRT);
            s_PropertyBlock.SetFloat(s_BlitMipLevelId, mipLevelTex);
            s_PropertyBlock.SetVector(s_BlitTextureSizeId, textureSize);
            s_PropertyBlock.SetInt(s_BlitPaddingSizeId, paddingInPixels);

            bool decodeHdr = decodeInstructions.HasValue;
            Vector4 decodeVec = decodeHdr ? decodeInstructions.Value : Vector4.zero;
            s_PropertyBlock.SetVector(s_BlitDecodeInstructionsId, decodeVec);

            if (decodeHdr)
                cmd.EnableShaderKeyword("BLIT_DECODE_HDR");
            else
                cmd.DisableShaderKeyword("BLIT_DECODE_HDR");

            int pass = FindPassOrFallback(
                mat,
                bilinear ? "BilinearCubeToOctahedralPadding" : "NearestCubeToOctahedralPadding",
                FindPassOrFallback(mat, "BilinearCubeToOctahedralPadding", 0));

            DrawQuad(cmd, mat, pass);

            if (decodeHdr)
            {
                cmd.DisableShaderKeyword("BLIT_DECODE_HDR");
            }
        }
    }
}
