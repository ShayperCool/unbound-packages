using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal.Internal
{
    internal sealed class DeferredLights
    {
        internal MixedLightingSetup MixedLightingSetup { get; set; }
        internal bool UseShadowMask => MixedLightingSetup != MixedLightingSetup.None;
        internal bool UseFramebufferFetch { get; set; }
        internal bool UseRenderingLayers { get; set; }
        internal bool AccurateGbufferNormals { get; set; }

        internal int GBufferSliceCount =>
            4 + (UseFramebufferFetch ? 1 : 0) + (UseShadowMask ? 1 : 0) + (UseRenderingLayers ? 1 : 0);

        internal DeferredLights(bool accurateGbufferNormals = false)
        {
            AccurateGbufferNormals = accurateGbufferNormals;
        }

        internal bool IsRuntimeSupportedThisFrame()
        {
            return IsRuntimeSupported(
                GBufferSliceCount,
                SystemInfo.supportedRenderTargetCount,
                SystemInfo.graphicsDeviceType,
                SystemInfo.graphicsShaderLevel);
        }

        internal static bool IsRuntimeSupported(
            int gbufferSliceCount,
            int supportedRenderTargetCount,
            GraphicsDeviceType graphicsDeviceType,
            int graphicsShaderLevel)
        {
            if (gbufferSliceCount > supportedRenderTargetCount)
                return false;
            if (graphicsDeviceType == GraphicsDeviceType.OpenGLCore || graphicsDeviceType == GraphicsDeviceType.OpenGLES3)
                return false;
            if (graphicsDeviceType == GraphicsDeviceType.Direct3D11 && graphicsShaderLevel <= 40)
                return false;
            return true;
        }

        internal static GraphicsFormat GetGBufferFormat(int index, bool isHdr, bool accurateGbufferNormals,
            GraphicsFormat cameraFormat = GraphicsFormat.None)
        {
            switch (index)
            {
                case 0:
                    return QualitySettings.activeColorSpace == ColorSpace.Linear
                        ? GraphicsFormat.R8G8B8A8_SRGB
                        : GraphicsFormat.R8G8B8A8_UNorm;
                case 1:
                    // GBuffer1 stores specular/metallic + material occlusion: strictly linear (NEVER sRGB!)
                    return GraphicsFormat.R8G8B8A8_UNorm;
                case 2:
                    if (accurateGbufferNormals)
                        return GraphicsFormat.R8G8B8A8_UNorm;
                    if (SystemInfo.IsFormatSupported(GraphicsFormat.R8G8B8A8_SNorm, GraphicsFormatUsage.Render))
                        return GraphicsFormat.R8G8B8A8_SNorm;
                    return SystemInfo.IsFormatSupported(GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormatUsage.Render)
                        ? GraphicsFormat.R16G16B16A16_SFloat : GraphicsFormat.R32G32B32A32_SFloat;
                case 3:
                    // The first store of indirect light uses the same precision as
                    // subsequent additive draws, including packed 32-bit HDR.
                    if (cameraFormat != GraphicsFormat.None)
                        return cameraFormat;
                    return isHdr
                        ? GraphicsFormat.R16G16B16A16_SFloat
                        : (QualitySettings.activeColorSpace == ColorSpace.Linear
                            ? GraphicsFormat.R8G8B8A8_SRGB
                            : GraphicsFormat.R8G8B8A8_UNorm);
                default:
                    return GraphicsFormat.R8G8B8A8_UNorm;
            }
        }
    }
}
