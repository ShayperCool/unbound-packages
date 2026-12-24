// Clean-room Unbound Universal RP (17.0) ShadowUtils implementation.
// Matches SPEC_PROTOCOLS_ADDENDUM.md §2.4 (directional/spot/point bias, slice transform, RT allocation).
using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    public static partial class ShadowUtils
    {
        private static readonly int s_ShadowBiasId = Shader.PropertyToID("_ShadowBias");
        private static readonly int s_LightDirectionId = Shader.PropertyToID("_LightDirection");
        private static readonly int s_LightPositionId = Shader.PropertyToID("_LightPosition");

        private static GraphicsFormat GetShadowDepthFormat(int bits)
        {
            return bits >= 24 ? GraphicsFormat.D24_UNorm_S8_UInt : GraphicsFormat.D16_UNorm;
        }

        private static RenderTextureDescriptor CreateShadowDescriptor(int width, int height, int bits)
        {
            int w = Mathf.Max(1, width);
            int h = Mathf.Max(1, height);
            var desc = new RenderTextureDescriptor(w, h, GraphicsFormat.None, GetShadowDepthFormat(bits))
            {
                shadowSamplingMode = ShadowSamplingMode.CompareDepths,
                useMipMap = false,
                autoGenerateMips = false,
                msaaSamples = 1,
            };
            return desc;
        }

        public static RTHandle AllocShadowRT(int width, int height, int bits, int anisoLevel, float mipMapBias, string name)
        {
            var desc = CreateShadowDescriptor(width, height, bits);
            return RTHandles.Alloc(
                desc.width,
                desc.height,
                slices: 1,
                depthBufferBits: bits >= 24 ? DepthBits.Depth24 : DepthBits.Depth16,
                colorFormat: GraphicsFormat.None,
                filterMode: FilterMode.Bilinear,
                wrapMode: TextureWrapMode.Clamp,
                dimension: TextureDimension.Tex2D,
                enableRandomWrite: false,
                useMipMap: false,
                autoGenerateMips: false,
                isShadowMap: true,
                anisoLevel: anisoLevel,
                mipMapBias: mipMapBias,
                msaaSamples: MSAASamples.None,
                bindTextureMS: false,
                useDynamicScale: false,
                name: name ?? "_Shadowmap");
        }

        public static bool ShadowRTNeedsReAlloc(RTHandle handle, int width, int height, int bits, int anisoLevel, float mipMapBias, string name)
        {
            if (handle == null || handle.rt == null)
                return true;
            var rt = handle.rt;
            return rt.width != Mathf.Max(1, width)
                || rt.height != Mathf.Max(1, height)
                || rt.depth < bits
                || rt.anisoLevel != anisoLevel
                || !Mathf.Approximately(rt.mipMapBias, mipMapBias);
        }

        public static bool ShadowRTReAllocateIfNeeded(ref RTHandle handle, int width, int height, int bits, int anisoLevel = 1, float mipMapBias = 0f, string name = "")
        {
            if (!ShadowRTNeedsReAlloc(handle, width, height, bits, anisoLevel, mipMapBias, name))
                return false;
            handle?.Release();
            handle = AllocShadowRT(width, height, bits, anisoLevel, mipMapBias, name);
            return true;
        }

        public static RenderTexture GetTemporaryShadowTexture(int width, int height, int bits)
        {
            var desc = CreateShadowDescriptor(width, height, bits);
            var rt = RenderTexture.GetTemporary(desc);
            rt.filterMode = FilterMode.Bilinear;
            rt.wrapMode = TextureWrapMode.Clamp;
            return rt;
        }

        public static int GetMaxTileResolutionInAtlas(int atlasWidth, int atlasHeight, int tileCount)
        {
            int resolution = Mathf.Min(atlasWidth, atlasHeight);
            if (tileCount <= 0 || resolution <= 0)
                return 0;
            int currentTileCount = (atlasWidth / resolution) * (atlasHeight / resolution);
            while (currentTileCount < tileCount && resolution > 1)
            {
                resolution >>= 1;
                currentTileCount = (atlasWidth / resolution) * (atlasHeight / resolution);
            }
            return resolution;
        }

        public static void ApplySliceTransform(ref ShadowSliceData shadowSliceData, int atlasWidth, int atlasHeight)
        {
            if (atlasWidth <= 0 || atlasHeight <= 0)
                return;

            Matrix4x4 sliceTransform = Matrix4x4.identity;
            float oneOverAtlasWidth = 1.0f / atlasWidth;
            float oneOverAtlasHeight = 1.0f / atlasHeight;
            sliceTransform.m00 = shadowSliceData.resolution * oneOverAtlasWidth;
            sliceTransform.m11 = shadowSliceData.resolution * oneOverAtlasHeight;
            sliceTransform.m03 = shadowSliceData.offsetX * oneOverAtlasWidth;
            sliceTransform.m13 = shadowSliceData.offsetY * oneOverAtlasHeight;
            shadowSliceData.shadowTransform = sliceTransform * shadowSliceData.shadowTransform;
        }

        internal static Matrix4x4 GetShadowTransform(Matrix4x4 proj, Matrix4x4 view)
        {
            if (SystemInfo.usesReversedZBuffer)
            {
                proj.m20 = -proj.m20;
                proj.m21 = -proj.m21;
                proj.m22 = -proj.m22;
                proj.m23 = -proj.m23;
            }

            Matrix4x4 worldToShadow = proj * view;
            var textureScaleAndBias = Matrix4x4.identity;
            textureScaleAndBias.m00 = 0.5f;
            textureScaleAndBias.m11 = 0.5f;
            textureScaleAndBias.m22 = 0.5f;
            textureScaleAndBias.m03 = 0.5f;
            textureScaleAndBias.m23 = 0.5f;
            textureScaleAndBias.m13 = 0.5f;
            return textureScaleAndBias * worldToShadow;
        }

        // Face guard angles in degrees. Inferred from URP 17.0 hard/soft
        // _ShadowBias readbacks for one point light across 256..4096 atlases:
        // 2 * atan(abs(bias) * tileSize / (range * kernelRadius)) - 90°.
        internal static float PointShadowFovBias(int tileSize, bool soft)
        {
            switch (tileSize)
            {
                case 64: return soft ? 12.70f : 8.63f;
                case 128: return soft ? 5.90f : 4.13f;
                case 256: return soft ? 2.88f : 2.03f;
                case 512: return soft ? 1.39f : 1.00f;
                case 1024: return soft ? 0.67f : 0.50f;
                // Retain the one-texel guard outside the measured sizes.
                default: return 2f * Mathf.Atan(1f / Mathf.Max(1, tileSize)) * Mathf.Rad2Deg;
            }
        }

        internal static Vector4 ComputeShadowBias(
            ref VisibleLight shadowLight,
            float userDepthBias,
            float userNormalBias,
            float softShadowScale,
            Matrix4x4 lightProjectionMatrix,
            float shadowResolution,
            float pointFovBias = 0f)
        {
            float res = Mathf.Max(1.0f, shadowResolution);
            float frustumSize;
            if (shadowLight.lightType == LightType.Directional)
            {
                frustumSize = 2.0f / Mathf.Max(0.0001f, Mathf.Abs(lightProjectionMatrix.m00));
            }
            else if (shadowLight.lightType == LightType.Spot)
            {
                // The cone footprint spans tan(halfAngle) * range at mid-range.
                frustumSize = shadowLight.range * Mathf.Tan(shadowLight.spotAngle * 0.5f * Mathf.Deg2Rad);
            }
            else if (shadowLight.lightType == LightType.Point)
            {
                float guard = pointFovBias > 0f ? pointFovBias
                    : PointShadowFovBias((int)res, softShadowScale > 1f);
                frustumSize = shadowLight.range * Mathf.Tan((90f + guard) * 0.5f * Mathf.Deg2Rad);
            }
            else
            {
                frustumSize = 0.0f;
            }

            float texelSize = frustumSize / res;
            float depthBias = -userDepthBias * texelSize;
            // Point light shadow casters MUST have normalBias = 0 (SPEC_PROTOCOLS_ADDENDUM.md §2.4).
            float normalBias = shadowLight.lightType == LightType.Point
                ? 0.0f
                : -userNormalBias * texelSize;

            if (softShadowScale > 1.0f)
            {
                depthBias *= softShadowScale;
                normalBias *= softShadowScale;
            }

            return new Vector4(depthBias, normalBias, (float)shadowLight.lightType, 0.0f);
        }

        private static float GetSoftShadowScale(bool supportsSoftShadows, Light light)
        {
            if (!supportsSoftShadows || light == null || light.shadows != LightShadows.Soft)
                return 1.0f;

            light.TryGetComponent<UniversalAdditionalLightData>(out var extra);
            return CasterKernelRadius(light.type, extra, UniversalRenderPipeline.asset);
        }

        internal static float CasterKernelRadius(LightType type, UniversalAdditionalLightData extra, UniversalRenderPipelineAsset asset)
        {
            var quality = extra != null ? extra.softShadowQuality : SoftShadowQuality.UsePipelineSettings;
            // A light explicitly inheriting the pipeline filter still casts with
            // the medium kernel. Only resolve the asset for bare directional lights.
            if (extra == null && type == LightType.Directional && asset != null)
                quality = asset.softShadowQuality;
            return quality == SoftShadowQuality.High ? 3.5f : quality == SoftShadowQuality.Low ? 1.5f : 2.5f;
        }

        public static Vector4 GetShadowBias(
            ref VisibleLight shadowLight,
            int shadowLightIndex,
            ref ShadowData shadowData,
            Matrix4x4 lightProjectionMatrix,
            float shadowResolution)
        {
            if (shadowLightIndex < 0 || shadowData.bias == null || shadowLightIndex >= shadowData.bias.Count)
                return Vector4.zero;

            Vector4 rawBias = shadowData.bias[shadowLightIndex];
            float softScale = GetSoftShadowScale(shadowData.supportsSoftShadows, shadowLight.light);
            return ComputeShadowBias(ref shadowLight, rawBias.x, rawBias.y, softScale, lightProjectionMatrix, shadowResolution);
        }

        public static Vector4 GetShadowBias(
            ref VisibleLight shadowLight,
            int shadowLightIndex,
            UniversalShadowData shadowData,
            Matrix4x4 lightProjectionMatrix,
            float shadowResolution)
        {
            if (shadowData == null || shadowLightIndex < 0 || shadowData.bias == null || shadowLightIndex >= shadowData.bias.Count)
                return Vector4.zero;

            Vector4 rawBias = shadowData.bias[shadowLightIndex];
            float softScale = GetSoftShadowScale(shadowData.supportsSoftShadows, shadowLight.light);
            return ComputeShadowBias(ref shadowLight, rawBias.x, rawBias.y, softScale, lightProjectionMatrix, shadowResolution);
        }

        public static void SetupShadowCasterConstantBuffer(CommandBuffer cmd, ref VisibleLight shadowLight, Vector4 shadowBias)
        {
            if (cmd == null)
                return;
            cmd.SetGlobalVector(s_ShadowBiasId, shadowBias);
            Vector3 lightDir = -shadowLight.localToWorldMatrix.GetColumn(2);
            cmd.SetGlobalVector(s_LightDirectionId, new Vector4(lightDir.x, lightDir.y, lightDir.z, 0.0f));
            Vector3 lightPos = shadowLight.localToWorldMatrix.GetColumn(3);
            cmd.SetGlobalVector(s_LightPositionId, new Vector4(lightPos.x, lightPos.y, lightPos.z, 1.0f));
        }

        public static void RenderShadowSlice(
            CommandBuffer cmd,
            ref ScriptableRenderContext context,
            ref ShadowSliceData shadowSliceData,
            ref ShadowDrawingSettings settings,
            Matrix4x4 proj,
            Matrix4x4 view)
        {
            if (cmd == null)
                return;
            cmd.SetGlobalDepthBias(1.0f, 2.5f);
            cmd.SetViewport(new Rect(shadowSliceData.offsetX, shadowSliceData.offsetY, shadowSliceData.resolution, shadowSliceData.resolution));
            cmd.SetViewProjectionMatrices(view, proj);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
            context.DrawShadows(ref settings);
            cmd.DisableScissorRect();
            cmd.SetGlobalDepthBias(0.0f, 0.0f);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
        }

        public static void RenderShadowSlice(
            CommandBuffer cmd,
            ref ScriptableRenderContext context,
            ref ShadowSliceData shadowSliceData,
            ref ShadowDrawingSettings settings)
        {
            RenderShadowSlice(cmd, ref context, ref shadowSliceData, ref settings, shadowSliceData.projectionMatrix, shadowSliceData.viewMatrix);
        }

        public static bool ExtractDirectionalLightMatrix(
            ref CullingResults cullResults,
            ref ShadowData shadowData,
            int shadowLightIndex,
            int cascadeIndex,
            int shadowmapWidth,
            int shadowmapHeight,
            int shadowResolution,
            float shadowNearPlane,
            out Vector4 cascadeSplitDistance,
            out ShadowSliceData shadowSliceData,
            out Matrix4x4 viewMatrix,
            out Matrix4x4 projMatrix)
        {
            bool success = cullResults.ComputeDirectionalShadowMatricesAndCullingPrimitives(
                shadowLightIndex, cascadeIndex, shadowData.mainLightShadowCascadesCount,
                shadowData.mainLightShadowCascadesSplit, shadowResolution, shadowNearPlane,
                out viewMatrix, out projMatrix, out ShadowSplitData splitData);

            shadowSliceData = default;
            shadowSliceData.viewMatrix = viewMatrix;
            shadowSliceData.projectionMatrix = projMatrix;
            shadowSliceData.splitData = splitData;
            shadowSliceData.offsetX = (cascadeIndex % 2) * shadowResolution;
            shadowSliceData.offsetY = (cascadeIndex / 2) * shadowResolution;
            shadowSliceData.resolution = shadowResolution;
            shadowSliceData.shadowTransform = GetShadowTransform(projMatrix, viewMatrix);
            cascadeSplitDistance = splitData.cullingSphere;
            if (shadowData.mainLightShadowCascadesCount > 1)
                ApplySliceTransform(ref shadowSliceData, shadowmapWidth, shadowmapHeight);
            return success;
        }

        public static bool ExtractDirectionalLightMatrix(
            ref CullingResults cullResults,
            ref ShadowData shadowData,
            int shadowLightIndex,
            int cascadeIndex,
            int shadowmapWidth,
            int shadowmapHeight,
            int shadowResolution,
            float shadowNearPlane,
            out Vector4 cascadeSplitDistance,
            out ShadowSliceData shadowSliceData)
        {
            return ExtractDirectionalLightMatrix(
                ref cullResults, ref shadowData, shadowLightIndex, cascadeIndex,
                shadowmapWidth, shadowmapHeight, shadowResolution, shadowNearPlane,
                out cascadeSplitDistance, out shadowSliceData, out _, out _);
        }

        public static bool ExtractDirectionalLightMatrix(
            ref CullingResults cullResults,
            UniversalShadowData shadowData,
            int shadowLightIndex,
            int cascadeIndex,
            int shadowmapWidth,
            int shadowmapHeight,
            int shadowResolution,
            float shadowNearPlane,
            out Vector4 cascadeSplitDistance,
            out ShadowSliceData shadowSliceData)
        {
            int cascadeCount = shadowData != null ? Mathf.Max(1, shadowData.mainLightShadowCascadesCount) : 1;
            Vector3 splitRatios = shadowData != null ? shadowData.mainLightShadowCascadesSplit : Vector3.one;
            bool success = cullResults.ComputeDirectionalShadowMatricesAndCullingPrimitives(
                shadowLightIndex, cascadeIndex, cascadeCount, splitRatios, shadowResolution, shadowNearPlane,
                out Matrix4x4 viewMatrix, out Matrix4x4 projMatrix, out ShadowSplitData splitData);

            shadowSliceData = default;
            shadowSliceData.viewMatrix = viewMatrix;
            shadowSliceData.projectionMatrix = projMatrix;
            shadowSliceData.splitData = splitData;
            shadowSliceData.offsetX = (cascadeIndex % 2) * shadowResolution;
            shadowSliceData.offsetY = (cascadeIndex / 2) * shadowResolution;
            shadowSliceData.resolution = shadowResolution;
            shadowSliceData.shadowTransform = GetShadowTransform(projMatrix, viewMatrix);
            cascadeSplitDistance = splitData.cullingSphere;
            if (cascadeCount > 1)
                ApplySliceTransform(ref shadowSliceData, shadowmapWidth, shadowmapHeight);
            return success;
        }

        public static bool ExtractSpotLightMatrix(
            ref CullingResults cullResults,
            ref ShadowData shadowData,
            int shadowLightIndex,
            out Matrix4x4 shadowMatrix,
            out Matrix4x4 viewMatrix,
            out Matrix4x4 projMatrix,
            out ShadowSplitData splitData)
        {
            bool success = cullResults.ComputeSpotShadowMatricesAndCullingPrimitives(
                shadowLightIndex, out viewMatrix, out projMatrix, out splitData);
            shadowMatrix = GetShadowTransform(projMatrix, viewMatrix);
            return success;
        }

        public static bool ExtractSpotLightMatrix(
            ref CullingResults cullResults,
            UniversalShadowData shadowData,
            int shadowLightIndex,
            out Matrix4x4 shadowMatrix,
            out Matrix4x4 viewMatrix,
            out Matrix4x4 projMatrix,
            out ShadowSplitData splitData)
        {
            bool success = cullResults.ComputeSpotShadowMatricesAndCullingPrimitives(
                shadowLightIndex, out viewMatrix, out projMatrix, out splitData);
            shadowMatrix = GetShadowTransform(projMatrix, viewMatrix);
            return success;
        }

        public static bool ExtractPointLightMatrix(
            ref CullingResults cullResults,
            ref ShadowData shadowData,
            int shadowLightIndex,
            CubemapFace cubemapFace,
            float fovBias,
            out Matrix4x4 shadowMatrix,
            out Matrix4x4 viewMatrix,
            out Matrix4x4 projMatrix,
            out ShadowSplitData splitData)
        {
            bool success = cullResults.ComputePointShadowMatricesAndCullingPrimitives(
                shadowLightIndex, cubemapFace, fovBias, out viewMatrix, out projMatrix, out splitData);
            shadowMatrix = GetShadowTransform(projMatrix, viewMatrix);
            return success;
        }

        public static bool ExtractPointLightMatrix(
            ref CullingResults cullResults,
            UniversalShadowData shadowData,
            int shadowLightIndex,
            CubemapFace cubemapFace,
            float fovBias,
            out Matrix4x4 shadowMatrix,
            out Matrix4x4 viewMatrix,
            out Matrix4x4 projMatrix,
            out ShadowSplitData splitData)
        {
            bool success = cullResults.ComputePointShadowMatricesAndCullingPrimitives(
                shadowLightIndex, cubemapFace, fovBias, out viewMatrix, out projMatrix, out splitData);
            shadowMatrix = GetShadowTransform(projMatrix, viewMatrix);
            return success;
        }
    }
}
