// Clean-room Blitter, CoreUtils, ConstantBuffer, and RTHandles implementations.
using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEngine.Rendering
{
    public static partial class Blitter
    {
        private static Material s_Blit;
        private static Material s_BlitColorAndDepth;
        private static MaterialPropertyBlock s_PropertyBlock = new MaterialPropertyBlock();

        private static readonly int s_BlitTextureId = Shader.PropertyToID("_BlitTexture");
        private static readonly int s_BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
        private static readonly int s_BlitMipLevelId = Shader.PropertyToID("_BlitMipLevel");
        private static readonly int s_BlitTexArraySliceId = Shader.PropertyToID("_BlitTexArraySlice");

        public static void Initialize(Shader blitPS, Shader blitColorAndDepthPS)
        {
            Cleanup();
            if (blitPS != null)
                s_Blit = CoreUtils.CreateEngineMaterial(blitPS);
            if (blitColorAndDepthPS != null)
                s_BlitColorAndDepth = CoreUtils.CreateEngineMaterial(blitColorAndDepthPS);
            if (s_PropertyBlock == null)
                s_PropertyBlock = new MaterialPropertyBlock();
        }

        public static void Cleanup()
        {
            CoreUtils.Destroy(s_Blit);
            s_Blit = null;
            CoreUtils.Destroy(s_BlitColorAndDepth);
            s_BlitColorAndDepth = null;
            CoreUtils.Destroy(s_CoreCopyOctahedralMat);
            s_CoreCopyOctahedralMat = null;
        }

        public static Material GetBlitMaterial(TextureDimension dimension, bool singleSlice = false) => s_Blit;

        internal static Material EnsureDefaultBlitMaterial()
        {
            if (s_Blit == null)
            {
                var shader = Shader.Find("Hidden/CoreSRP/CoreCopy");
                if (shader != null)
                    s_Blit = CoreUtils.CreateEngineMaterial(shader);
            }
            return s_Blit;
        }

        private static Vector4 ComputeSourceScaleBias(RTHandle source)
        {
            if (source != null && source.useScaling)
            {
                var scale = source.rtHandleProperties.rtHandleScale;
                return new Vector4(scale.x, scale.y, 0f, 0f);
            }
            return new Vector4(1f, 1f, 0f, 0f);
        }

        private static void DrawFullscreenTriangle(CommandBuffer cmd, Material material, int pass)
        {
            if (cmd == null || material == null)
                return;
            cmd.DrawProcedural(Matrix4x4.identity, material, pass, MeshTopology.Triangles, 3, 1, s_PropertyBlock);
        }

        private static void SetupBlitProperties(CommandBuffer cmd, Texture tex, RenderTargetIdentifier id, bool hasId, Vector4 scaleBias, float mipLevel, int sourceDepthSlice = -1)
        {
            if (s_PropertyBlock == null)
                s_PropertyBlock = new MaterialPropertyBlock();
            s_PropertyBlock.Clear();
            s_PropertyBlock.SetVector(s_BlitScaleBiasId, scaleBias);
            s_PropertyBlock.SetFloat(s_BlitMipLevelId, mipLevel);
            if (sourceDepthSlice >= 0)
                s_PropertyBlock.SetInt(s_BlitTexArraySliceId, sourceDepthSlice);
            if (tex != null)
            {
                s_PropertyBlock.SetTexture(s_BlitTextureId, tex);
            }
            else if (hasId && cmd != null)
            {
                cmd.SetGlobalTexture(s_BlitTextureId, id);
            }
        }

        public static void BlitTexture(CommandBuffer cmd, RTHandle source, Vector4 scaleBias, float mipLevel, bool bilinear)
        {
            var mat = EnsureDefaultBlitMaterial();
            if (cmd == null || mat == null) return;
            Texture tex = source != null ? (Texture)source : null;
            SetupBlitProperties(cmd, tex, source != null ? source.nameID : default, source != null, scaleBias, mipLevel);
            DrawFullscreenTriangle(cmd, mat, bilinear ? 1 : 0);
        }

        public static void BlitTexture(CommandBuffer cmd, RTHandle source, Vector4 scaleBias, float sourceMipLevel, int sourceDepthSlice, bool bilinear)
        {
            var mat = EnsureDefaultBlitMaterial();
            if (cmd == null || mat == null) return;
            Texture tex = source != null ? (Texture)source : null;
            SetupBlitProperties(cmd, tex, source != null ? source.nameID : default, source != null, scaleBias, sourceMipLevel, sourceDepthSlice);
            DrawFullscreenTriangle(cmd, mat, bilinear ? 1 : 0);
        }

        public static void BlitTexture(CommandBuffer cmd, RTHandle source, Vector4 scaleBias, Material material, int pass)
        {
            if (cmd == null || material == null) return;
            Texture tex = source != null ? (Texture)source : null;
            SetupBlitProperties(cmd, tex, source != null ? source.nameID : default, source != null, scaleBias, 0f);
            DrawFullscreenTriangle(cmd, material, pass);
        }

        public static void BlitTexture(CommandBuffer cmd, RTHandle source, Vector4 scaleBias, Material material, int pass, float sourceMipLevel, int sourceDepthSlice)
        {
            if (cmd == null || material == null) return;
            Texture tex = source != null ? (Texture)source : null;
            SetupBlitProperties(cmd, tex, source != null ? source.nameID : default, source != null, scaleBias, sourceMipLevel, sourceDepthSlice);
            DrawFullscreenTriangle(cmd, material, pass);
        }

        public static void BlitTexture(CommandBuffer cmd, RenderTargetIdentifier source, Vector4 scaleBias, Material material, int pass)
        {
            if (cmd == null || material == null) return;
            SetupBlitProperties(cmd, null, source, true, scaleBias, 0f);
            DrawFullscreenTriangle(cmd, material, pass);
        }

        public static void BlitTexture(CommandBuffer cmd, Vector4 scaleBias, Material material, int pass)
        {
            if (cmd == null || material == null) return;
            SetupBlitProperties(cmd, null, default, false, scaleBias, 0f);
            DrawFullscreenTriangle(cmd, material, pass);
        }

        public static void BlitTexture(CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination, Material material, int pass)
        {
            if (cmd == null || material == null) return;
            cmd.SetRenderTarget(destination);
            BlitTexture(cmd, source, new Vector4(1f, 1f, 0f, 0f), material, pass);
        }

        public static void BlitTexture(CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination, RenderBufferLoadAction loadAction, RenderBufferStoreAction storeAction, Material material, int pass)
        {
            if (cmd == null || material == null) return;
            cmd.SetRenderTarget(destination, loadAction, storeAction);
            BlitTexture(cmd, source, new Vector4(1f, 1f, 0f, 0f), material, pass);
        }

        public static void BlitTexture(RasterCommandBuffer cmd, RTHandle source, Vector4 scaleBias, float mipLevel, bool bilinear)
            => BlitTexture(cmd?.m_WrappedCommandBuffer, source, scaleBias, mipLevel, bilinear);

        public static void BlitTexture(RasterCommandBuffer cmd, RTHandle source, Vector4 scaleBias, Material material, int pass)
            => BlitTexture(cmd?.m_WrappedCommandBuffer, source, scaleBias, material, pass);

        public static void BlitTexture(RasterCommandBuffer cmd, RenderTargetIdentifier source, Vector4 scaleBias, Material material, int pass)
            => BlitTexture(cmd?.m_WrappedCommandBuffer, source, scaleBias, material, pass);

        public static void BlitTexture(RasterCommandBuffer cmd, Vector4 scaleBias, Material material, int pass)
            => BlitTexture(cmd?.m_WrappedCommandBuffer, scaleBias, material, pass);

        public static void BlitTexture2D(CommandBuffer cmd, RTHandle source, Vector4 scaleBias, float mipLevel, bool bilinear)
            => BlitTexture(cmd, source, scaleBias, mipLevel, bilinear);

        public static void BlitTexture2D(RasterCommandBuffer cmd, RTHandle source, Vector4 scaleBias, float mipLevel, bool bilinear)
            => BlitTexture(cmd?.m_WrappedCommandBuffer, source, scaleBias, mipLevel, bilinear);

        public static void BlitCameraTexture(CommandBuffer cmd, RTHandle source, RTHandle destination, float mipLevel = 0f, bool bilinear = false)
        {
            if (cmd == null || destination == null) return;
            CoreUtils.SetRenderTarget(cmd, destination);
            BlitTexture(cmd, source, ComputeSourceScaleBias(source), mipLevel, bilinear);
        }

        public static void BlitCameraTexture(CommandBuffer cmd, RTHandle source, RTHandle destination, Vector4 scaleBias, float mipLevel = 0f, bool bilinear = false)
        {
            if (cmd == null || destination == null) return;
            CoreUtils.SetRenderTarget(cmd, destination);
            BlitTexture(cmd, source, scaleBias, mipLevel, bilinear);
        }

        public static void BlitCameraTexture(CommandBuffer cmd, RTHandle source, RTHandle destination, Rect destViewport, float mipLevel = 0f, bool bilinear = false)
        {
            if (cmd == null || destination == null) return;
            CoreUtils.SetRenderTarget(cmd, destination);
            cmd.SetViewport(destViewport);
            BlitTexture(cmd, source, ComputeSourceScaleBias(source), mipLevel, bilinear);
        }

        public static void BlitCameraTexture(CommandBuffer cmd, RTHandle source, RTHandle destination, Material material, int pass)
        {
            if (cmd == null || destination == null) return;
            CoreUtils.SetRenderTarget(cmd, destination);
            BlitTexture(cmd, source, ComputeSourceScaleBias(source), material, pass);
        }

        public static void BlitCameraTexture(CommandBuffer cmd, RTHandle source, RTHandle destination, RenderBufferLoadAction loadAction, RenderBufferStoreAction storeAction, Material material, int pass)
        {
            if (cmd == null || destination == null) return;
            CoreUtils.SetRenderTarget(cmd, destination, loadAction, storeAction, ClearFlag.None, Color.clear);
            BlitTexture(cmd, source, ComputeSourceScaleBias(source), material, pass);
        }
    }

    public static partial class CoreUtils
    {
        public static readonly Vector3[] lookAtList =
        {
            new Vector3(1.0f, 0.0f, 0.0f),
            new Vector3(-1.0f, 0.0f, 0.0f),
            new Vector3(0.0f, 1.0f, 0.0f),
            new Vector3(0.0f, -1.0f, 0.0f),
            new Vector3(0.0f, 0.0f, 1.0f),
            new Vector3(0.0f, 0.0f, -1.0f),
        };

        public static readonly Vector3[] upVectorList =
        {
            new Vector3(0.0f, 1.0f, 0.0f),
            new Vector3(0.0f, 1.0f, 0.0f),
            new Vector3(0.0f, 0.0f, -1.0f),
            new Vector3(0.0f, 0.0f, 1.0f),
            new Vector3(0.0f, 1.0f, 0.0f),
            new Vector3(0.0f, 1.0f, 0.0f),
        };

        private static Cubemap m_BlackCubeTexture;
        private static Cubemap m_WhiteCubeTexture;
        private static Cubemap m_MagentaCubeTexture;
        private static CubemapArray m_MagentaCubeTextureArray;
        private static Texture3D m_BlackVolumeTexture;
        private static Texture3D m_WhiteVolumeTexture;
        private static GraphicsBuffer m_EmptyBuffer;
        private static RenderTexture m_EmptyUAV;

        private static Cubemap CreateSolidCubemap(Color color, string name)
        {
            var cube = new Cubemap(1, TextureFormat.RGBA32, false) { name = name, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new[] { color };
            for (int f = 0; f < 6; f++)
                cube.SetPixels(pixels, (CubemapFace)f);
            cube.Apply();
            return cube;
        }

        public static Cubemap blackCubeTexture => m_BlackCubeTexture != null ? m_BlackCubeTexture : (m_BlackCubeTexture = CreateSolidCubemap(Color.black, "Black Cubemap"));
        public static Cubemap whiteCubeTexture => m_WhiteCubeTexture != null ? m_WhiteCubeTexture : (m_WhiteCubeTexture = CreateSolidCubemap(Color.white, "White Cubemap"));
        public static Cubemap magentaCubeTexture => m_MagentaCubeTexture != null ? m_MagentaCubeTexture : (m_MagentaCubeTexture = CreateSolidCubemap(Color.magenta, "Magenta Cubemap"));

        public static CubemapArray magentaCubeTextureArray
        {
            get
            {
                if (m_MagentaCubeTextureArray == null)
                {
                    m_MagentaCubeTextureArray = new CubemapArray(1, 1, TextureFormat.RGBA32, false) { name = "Magenta Cubemap Array", hideFlags = HideFlags.HideAndDontSave };
                    var pixels = new[] { Color.magenta };
                    for (int f = 0; f < 6; f++)
                        m_MagentaCubeTextureArray.SetPixels(pixels, (CubemapFace)f, 0);
                    m_MagentaCubeTextureArray.Apply();
                }
                return m_MagentaCubeTextureArray;
            }
        }

        public static Texture3D blackVolumeTexture
        {
            get
            {
                if (m_BlackVolumeTexture == null)
                {
                    m_BlackVolumeTexture = new Texture3D(1, 1, 1, TextureFormat.RGBA32, false) { name = "Black Volume", hideFlags = HideFlags.HideAndDontSave };
                    m_BlackVolumeTexture.SetPixels(new[] { Color.black });
                    m_BlackVolumeTexture.Apply();
                }
                return m_BlackVolumeTexture;
            }
        }

        internal static Texture3D whiteVolumeTexture
        {
            get
            {
                if (m_WhiteVolumeTexture == null)
                {
                    m_WhiteVolumeTexture = new Texture3D(1, 1, 1, TextureFormat.RGBA32, false) { name = "White Volume", hideFlags = HideFlags.HideAndDontSave };
                    m_WhiteVolumeTexture.SetPixels(new[] { Color.white });
                    m_WhiteVolumeTexture.Apply();
                }
                return m_WhiteVolumeTexture;
            }
        }

        public static GraphicsBuffer emptyBuffer
        {
            get
            {
                if (!SystemInfo.supportsComputeShaders)
                    return null;
                if (m_EmptyBuffer == null || !m_EmptyBuffer.IsValid())
                    m_EmptyBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 1, 4) { name = "EmptyBuffer" };
                return m_EmptyBuffer;
            }
        }

        public static RenderTexture emptyUAV
        {
            get
            {
                if (!SystemInfo.supportsComputeShaders)
                    return null;
                if (m_EmptyUAV == null)
                {
                    m_EmptyUAV = new RenderTexture(1, 1, 0, GraphicsFormat.R8G8B8A8_UNorm)
                    {
                        enableRandomWrite = true,
                        name = "EmptyUAV",
                        hideFlags = HideFlags.HideAndDontSave,
                    };
                    m_EmptyUAV.Create();
                }
                return m_EmptyUAV;
            }
        }

        public static int DivRoundUp(int value, int divisor) => (value + divisor - 1) / divisor;

        public static int PreviousPowerOfTwo(int size)
        {
            if (size <= 0)
                return 0;
            size |= size >> 1;
            size |= size >> 2;
            size |= size >> 4;
            size |= size >> 8;
            size |= size >> 16;
            return size - (size >> 1);
        }

        public static int GetMipCount(int size) => size > 0 ? Mathf.FloorToInt(Mathf.Log(size, 2f)) + 1 : 0;
        public static int GetMipCount(float size) => size > 0f ? Mathf.FloorToInt(Mathf.Log(size, 2f)) + 1 : 0;

        public static void Swap<T>(ref T a, ref T b)
        {
            T tmp = a;
            a = b;
            b = tmp;
        }

        public static bool HasFlag<T>(T mask, T flag) where T : IConvertible
        {
            ulong m = mask.ToUInt64(null);
            ulong f = flag.ToUInt64(null);
            return (m & f) == f;
        }

        public static DepthBits GetDefaultDepthBufferBits() => DepthBits.Depth24;
        public static GraphicsFormat GetDefaultDepthOnlyFormat() => GraphicsFormat.D32_SFloat;
        public static GraphicsFormat GetDefaultDepthStencilFormat() => GraphicsFormat.D24_UNorm_S8_UInt;

        public static Material CreateEngineMaterial(string shaderPath)
        {
            var shader = Shader.Find(shaderPath);
            if (shader == null)
            {
                Debug.LogError("Cannot create required material because shader " + shaderPath + " could not be found");
                return null;
            }
            return CreateEngineMaterial(shader);
        }

        public static Material CreateEngineMaterial(Shader shader)
        {
            if (shader == null)
            {
                Debug.LogError("Cannot create required material because shader is null");
                return null;
            }
            return new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        public static void Destroy(UnityEngine.Object obj)
        {
            if (obj == null)
                return;
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(obj);
            else
                UnityEngine.Object.DestroyImmediate(obj);
        }

        public static void SafeRelease(ComputeBuffer buffer) => buffer?.Release();
        public static void SafeRelease(GraphicsBuffer buffer) => buffer?.Release();

        public static void SetKeyword(Material material, string keyword, bool state)
        {
            if (material == null || string.IsNullOrEmpty(keyword)) return;
            if (state) material.EnableKeyword(keyword);
            else material.DisableKeyword(keyword);
        }

        public static void SetKeyword(Material material, LocalKeyword keyword, bool state)
        {
            if (material == null) return;
            material.SetKeyword(keyword, state);
        }

        public static void SetKeyword(ComputeShader cs, string keyword, bool state)
        {
            if (cs == null || string.IsNullOrEmpty(keyword)) return;
            if (state) cs.EnableKeyword(keyword);
            else cs.DisableKeyword(keyword);
        }

        public static void SetKeyword(CommandBuffer cmd, string keyword, bool state)
        {
            if (cmd == null || string.IsNullOrEmpty(keyword)) return;
            if (state) cmd.EnableShaderKeyword(keyword);
            else cmd.DisableShaderKeyword(keyword);
        }

        public static void SetKeyword(BaseCommandBuffer cmd, string keyword, bool state)
            => SetKeyword(cmd?.m_WrappedCommandBuffer, keyword, state);

        public static void SetKeyword(CommandBuffer cmd, ComputeShader cs, string keyword, bool state)
        {
            if (cmd == null || cs == null || string.IsNullOrEmpty(keyword)) return;
            if (state) cmd.EnableKeyword(cs, new LocalKeyword(cs, keyword));
            else cmd.DisableKeyword(cs, new LocalKeyword(cs, keyword));
        }

        public static Color ConvertSRGBToActiveColorSpace(Color color)
            => QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;

        public static Color ConvertLinearToActiveColorSpace(Color color)
            => QualitySettings.activeColorSpace == ColorSpace.Linear ? color : color.gamma;

        public static void ClearRenderTarget(CommandBuffer cmd, ClearFlag clearFlag, Color clearColor)
        {
            if (cmd == null || clearFlag == ClearFlag.None)
                return;
            RTClearFlags rtFlags = RTClearFlags.None;
            if ((clearFlag & ClearFlag.Color) != 0) rtFlags |= RTClearFlags.Color;
            if ((clearFlag & ClearFlag.Depth) != 0) rtFlags |= RTClearFlags.Depth;
            if ((clearFlag & ClearFlag.Stencil) != 0) rtFlags |= RTClearFlags.Stencil;
            cmd.ClearRenderTarget(rtFlags, clearColor, 1.0f, 0u);
        }

        public static void SetViewport(CommandBuffer cmd, RTHandle target)
        {
            if (cmd == null || target == null) return;
            if (target.useScaling)
            {
                var sz = target.GetScaledSize(target.rtHandleProperties.currentViewportSize);
                cmd.SetViewport(new Rect(0f, 0f, sz.x, sz.y));
            }
            else if (target.rt != null)
            {
                cmd.SetViewport(new Rect(0f, 0f, target.rt.width, target.rt.height));
            }
        }

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier buffer, ClearFlag clearFlag = ClearFlag.None, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
        {
            if (cmd == null) return;
            cmd.SetRenderTarget(buffer, miplevel, cubemapFace, depthSlice);
            ClearRenderTarget(cmd, clearFlag, Color.clear);
        }

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier buffer, ClearFlag clearFlag, Color clearColor, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
        {
            if (cmd == null) return;
            cmd.SetRenderTarget(buffer, miplevel, cubemapFace, depthSlice);
            ClearRenderTarget(cmd, clearFlag, clearColor);
        }

        public static void SetRenderTarget(CommandBuffer cmd, RTHandle buffer, ClearFlag clearFlag = ClearFlag.None, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
        {
            if (cmd == null || buffer == null) return;
            cmd.SetRenderTarget(buffer.nameID, miplevel, cubemapFace, depthSlice);
            SetViewport(cmd, buffer);
            ClearRenderTarget(cmd, clearFlag, Color.clear);
        }

        public static void SetRenderTarget(CommandBuffer cmd, RTHandle buffer, ClearFlag clearFlag, Color clearColor, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
        {
            if (cmd == null || buffer == null) return;
            cmd.SetRenderTarget(buffer.nameID, miplevel, cubemapFace, depthSlice);
            SetViewport(cmd, buffer);
            ClearRenderTarget(cmd, clearFlag, clearColor);
        }

        public static void SetRenderTarget(CommandBuffer cmd, RTHandle buffer, RenderBufferLoadAction loadAction, RenderBufferStoreAction storeAction, ClearFlag clearFlag, Color clearColor, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
        {
            if (cmd == null || buffer == null) return;
            cmd.SetRenderTarget(buffer.nameID, loadAction, storeAction);
            SetViewport(cmd, buffer);
            ClearRenderTarget(cmd, clearFlag, clearColor);
        }

        public static void SetRenderTarget(CommandBuffer cmd, RTHandle colorBuffer, RTHandle depthBuffer, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
            => SetRenderTarget(cmd, colorBuffer, depthBuffer, ClearFlag.None, Color.clear, miplevel, cubemapFace, depthSlice);

        public static void SetRenderTarget(CommandBuffer cmd, RTHandle colorBuffer, RTHandle depthBuffer, ClearFlag clearFlag, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
            => SetRenderTarget(cmd, colorBuffer, depthBuffer, clearFlag, Color.clear, miplevel, cubemapFace, depthSlice);

        public static void SetRenderTarget(CommandBuffer cmd, RTHandle colorBuffer, RTHandle depthBuffer, ClearFlag clearFlag, Color clearColor, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
        {
            if (cmd == null || colorBuffer == null || depthBuffer == null) return;
            cmd.SetRenderTarget(colorBuffer.nameID, depthBuffer.nameID, miplevel, cubemapFace, depthSlice);
            SetViewport(cmd, colorBuffer);
            ClearRenderTarget(cmd, clearFlag, clearColor);
        }

        public static void SetRenderTarget(CommandBuffer cmd, RTHandle colorBuffer, RenderBufferLoadAction colorLoadAction, RenderBufferStoreAction colorStoreAction, RTHandle depthBuffer, RenderBufferLoadAction depthLoadAction, RenderBufferStoreAction depthStoreAction, ClearFlag clearFlag, Color clearColor, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
        {
            if (cmd == null || colorBuffer == null || depthBuffer == null) return;
            cmd.SetRenderTarget(colorBuffer.nameID, colorLoadAction, colorStoreAction, depthBuffer.nameID, depthLoadAction, depthStoreAction);
            SetViewport(cmd, colorBuffer);
            ClearRenderTarget(cmd, clearFlag, clearColor);
        }

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier buffer, RenderBufferLoadAction loadAction, RenderBufferStoreAction storeAction, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
            => SetRenderTarget(cmd, buffer, loadAction, storeAction, ClearFlag.None, Color.clear, miplevel, cubemapFace, depthSlice);

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier buffer, RenderBufferLoadAction loadAction, RenderBufferStoreAction storeAction, ClearFlag clearFlag)
            => SetRenderTarget(cmd, buffer, loadAction, storeAction, clearFlag, Color.clear);

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier buffer, RenderBufferLoadAction loadAction, RenderBufferStoreAction storeAction, ClearFlag clearFlag, Color clearColor)
            => SetRenderTarget(cmd, buffer, loadAction, storeAction, clearFlag, clearColor, 0, CubemapFace.Unknown, -1);

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier buffer, RenderBufferLoadAction loadAction, RenderBufferStoreAction storeAction, ClearFlag clearFlag, Color clearColor, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
        {
            if (cmd == null) return;
            cmd.SetRenderTarget(buffer, loadAction, storeAction);
            ClearRenderTarget(cmd, clearFlag, clearColor);
        }

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier buffer, RenderBufferLoadAction colorLoadAction, RenderBufferStoreAction colorStoreAction, RenderBufferLoadAction depthLoadAction, RenderBufferStoreAction depthStoreAction, ClearFlag clearFlag, Color clearColor)
        {
            if (cmd == null) return;
            cmd.SetRenderTarget(buffer, colorLoadAction, colorStoreAction, depthLoadAction, depthStoreAction);
            ClearRenderTarget(cmd, clearFlag, clearColor);
        }

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier colorBuffer, RenderBufferLoadAction colorLoadAction, RenderBufferStoreAction colorStoreAction, RenderTargetIdentifier depthBuffer, RenderBufferLoadAction depthLoadAction, RenderBufferStoreAction depthStoreAction, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
            => SetRenderTarget(cmd, colorBuffer, colorLoadAction, colorStoreAction, depthBuffer, depthLoadAction, depthStoreAction, ClearFlag.None, Color.clear, miplevel, cubemapFace, depthSlice);

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier colorBuffer, RenderBufferLoadAction colorLoadAction, RenderBufferStoreAction colorStoreAction, RenderTargetIdentifier depthBuffer, RenderBufferLoadAction depthLoadAction, RenderBufferStoreAction depthStoreAction, ClearFlag clearFlag)
            => SetRenderTarget(cmd, colorBuffer, colorLoadAction, colorStoreAction, depthBuffer, depthLoadAction, depthStoreAction, clearFlag, Color.clear);

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier colorBuffer, RenderBufferLoadAction colorLoadAction, RenderBufferStoreAction colorStoreAction, RenderTargetIdentifier depthBuffer, RenderBufferLoadAction depthLoadAction, RenderBufferStoreAction depthStoreAction, ClearFlag clearFlag, Color clearColor)
            => SetRenderTarget(cmd, colorBuffer, colorLoadAction, colorStoreAction, depthBuffer, depthLoadAction, depthStoreAction, clearFlag, clearColor, 0, CubemapFace.Unknown, -1);

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier colorBuffer, RenderBufferLoadAction colorLoadAction, RenderBufferStoreAction colorStoreAction, RenderTargetIdentifier depthBuffer, RenderBufferLoadAction depthLoadAction, RenderBufferStoreAction depthStoreAction, ClearFlag clearFlag, Color clearColor, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
        {
            if (cmd == null) return;
            cmd.SetRenderTarget(colorBuffer, colorLoadAction, colorStoreAction, depthBuffer, depthLoadAction, depthStoreAction);
            ClearRenderTarget(cmd, clearFlag, clearColor);
        }

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier colorBuffer, RenderTargetIdentifier depthBuffer, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
            => SetRenderTarget(cmd, colorBuffer, depthBuffer, ClearFlag.None, Color.clear, miplevel, cubemapFace, depthSlice);

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier colorBuffer, RenderTargetIdentifier depthBuffer, ClearFlag clearFlag, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
            => SetRenderTarget(cmd, colorBuffer, depthBuffer, clearFlag, Color.clear, miplevel, cubemapFace, depthSlice);

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier colorBuffer, RenderTargetIdentifier depthBuffer, ClearFlag clearFlag, Color clearColor, int miplevel = 0, CubemapFace cubemapFace = CubemapFace.Unknown, int depthSlice = -1)
        {
            if (cmd == null) return;
            cmd.SetRenderTarget(colorBuffer, depthBuffer, miplevel, cubemapFace, depthSlice);
            ClearRenderTarget(cmd, clearFlag, clearColor);
        }

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier[] colorBuffers, RTHandle depthBuffer)
            => SetRenderTarget(cmd, colorBuffers, depthBuffer, ClearFlag.None, Color.clear);

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier[] colorBuffers, RTHandle depthBuffer, ClearFlag clearFlag = ClearFlag.None)
            => SetRenderTarget(cmd, colorBuffers, depthBuffer, clearFlag, Color.clear);

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier[] colorBuffers, RTHandle depthBuffer, ClearFlag clearFlag, Color clearColor)
        {
            if (cmd == null || colorBuffers == null || depthBuffer == null) return;
            cmd.SetRenderTarget(colorBuffers, depthBuffer.nameID);
            SetViewport(cmd, depthBuffer);
            ClearRenderTarget(cmd, clearFlag, clearColor);
        }

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier[] colorBuffers, RenderTargetIdentifier depthBuffer)
            => SetRenderTarget(cmd, colorBuffers, depthBuffer, ClearFlag.None, Color.clear);

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier[] colorBuffers, RenderTargetIdentifier depthBuffer, ClearFlag clearFlag = ClearFlag.None)
            => SetRenderTarget(cmd, colorBuffers, depthBuffer, clearFlag, Color.clear);

        public static void SetRenderTarget(CommandBuffer cmd, RenderTargetIdentifier[] colorBuffers, RenderTargetIdentifier depthBuffer, ClearFlag clearFlag, Color clearColor)
        {
            if (cmd == null || colorBuffers == null) return;
            cmd.SetRenderTarget(colorBuffers, depthBuffer);
            ClearRenderTarget(cmd, clearFlag, clearColor);
        }

        public static void DrawFullScreen(CommandBuffer commandBuffer, Material material, MaterialPropertyBlock properties = null, int shaderPassId = 0)
        {
            if (commandBuffer == null || material == null) return;
            commandBuffer.DrawProcedural(Matrix4x4.identity, material, shaderPassId, MeshTopology.Triangles, 3, 1, properties);
        }

        public static void DrawFullScreen(CommandBuffer commandBuffer, Material material, RenderTargetIdentifier colorBuffer, MaterialPropertyBlock properties = null, int shaderPassId = 0)
        {
            if (commandBuffer == null || material == null) return;
            commandBuffer.SetRenderTarget(colorBuffer);
            commandBuffer.DrawProcedural(Matrix4x4.identity, material, shaderPassId, MeshTopology.Triangles, 3, 1, properties);
        }

        public static void DrawFullScreen(CommandBuffer commandBuffer, Material material, RenderTargetIdentifier colorBuffer, RenderTargetIdentifier depthStencilBuffer, MaterialPropertyBlock properties = null, int shaderPassId = 0)
        {
            if (commandBuffer == null || material == null) return;
            commandBuffer.SetRenderTarget(colorBuffer, depthStencilBuffer);
            commandBuffer.DrawProcedural(Matrix4x4.identity, material, shaderPassId, MeshTopology.Triangles, 3, 1, properties);
        }

        public static void DrawFullScreen(CommandBuffer commandBuffer, Material material, RenderTargetIdentifier[] colorBuffers, MaterialPropertyBlock properties = null, int shaderPassId = 0)
        {
            if (commandBuffer == null || material == null || colorBuffers == null || colorBuffers.Length == 0) return;
            commandBuffer.SetRenderTarget(colorBuffers, colorBuffers[0]);
            commandBuffer.DrawProcedural(Matrix4x4.identity, material, shaderPassId, MeshTopology.Triangles, 3, 1, properties);
        }

        public static void DrawFullScreen(CommandBuffer commandBuffer, Material material, RenderTargetIdentifier[] colorBuffers, RenderTargetIdentifier depthStencilBuffer, MaterialPropertyBlock properties = null, int shaderPassId = 0)
        {
            if (commandBuffer == null || material == null || colorBuffers == null) return;
            commandBuffer.SetRenderTarget(colorBuffers, depthStencilBuffer);
            commandBuffer.DrawProcedural(Matrix4x4.identity, material, shaderPassId, MeshTopology.Triangles, 3, 1, properties);
        }

        public static void DrawFullScreen(RasterCommandBuffer commandBuffer, Material material, MaterialPropertyBlock properties = null, int shaderPassId = 0)
            => DrawFullScreen(commandBuffer?.m_WrappedCommandBuffer, material, properties, shaderPassId);

        public static void DrawRendererList(ScriptableRenderContext renderContext, CommandBuffer cmd, RendererList rendererList)
        {
            cmd?.DrawRendererList(rendererList);
        }

        public static IEnumerable<Type> GetAllTypesDerivedFrom<T>()
        {
            var baseType = typeof(T);
            var results = new List<Type>();
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type[] types;
                try { types = assemblies[i].GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                catch { continue; }
                if (types == null) continue;
                for (int j = 0; j < types.Length; j++)
                {
                    var t = types[j];
                    if (t != null && t != baseType && baseType.IsAssignableFrom(t))
                        results.Add(t);
                }
            }
            return results;
        }
    }

    public static partial class RTHandles
    {
        private static readonly RTHandleSystem s_DefaultInstance = new RTHandleSystem();

        public static int maxWidth => s_DefaultInstance.GetMaxWidth();
        public static int maxHeight => s_DefaultInstance.GetMaxHeight();
        public static RTHandleProperties rtHandleProperties => s_DefaultInstance.rtHandleProperties;

        public static void Initialize(int width, int height) => s_DefaultInstance.Initialize(width, height);
        public static void Initialize(int width, int height, bool useLegacyDynamicResControl = false) => s_DefaultInstance.Initialize(width, height, useLegacyDynamicResControl);
        public static void SetReferenceSize(int width, int height) => s_DefaultInstance.SetReferenceSize(width, height);
        public static void ResetReferenceSize(int width, int height) => s_DefaultInstance.ResetReferenceSize(width, height);
        public static void SetHardwareDynamicResolutionState(bool hwDynamicResRequested) => s_DefaultInstance.SetHardwareDynamicResolutionState(hwDynamicResRequested);
        public static void Release(RTHandle rth) => s_DefaultInstance.Release(rth);
        public static Vector2Int CalculateDimensions(Vector2 scaleFactor) => s_DefaultInstance.CalculateDimensions(scaleFactor);
        public static Vector2Int CalculateDimensions(ScaleFunc scaleFunc) => s_DefaultInstance.CalculateDimensions(scaleFunc);
        public static Vector2 CalculateRatioAgainstMaxSize(int width, int height)
        {
            int mw = Mathf.Max(maxWidth, 1);
            int mh = Mathf.Max(maxHeight, 1);
            return new Vector2((float)width / mw, (float)height / mh);
        }

        private static GraphicsFormat DescriptorFormat(in RenderTextureDescriptor d, out DepthBits depthBits)
        {
            if (d.graphicsFormat != GraphicsFormat.None)
            {
                depthBits = d.depthBufferBits > 0 ? (DepthBits)d.depthBufferBits : DepthBits.None;
                return d.graphicsFormat;
            }
            depthBits = DepthBits.None;
            if (d.depthStencilFormat != GraphicsFormat.None)
                return d.depthStencilFormat;
            return d.depthBufferBits > 0 ? GraphicsFormatUtility.GetDepthStencilFormat(d.depthBufferBits) : GraphicsFormat.None;
        }

        public static RTHandle Alloc(int width, int height, int slices = 1, DepthBits depthBufferBits = DepthBits.None, GraphicsFormat colorFormat = GraphicsFormat.R8G8B8A8_SRGB, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => s_DefaultInstance.Alloc(width, height, slices, depthBufferBits, colorFormat, filterMode, wrapMode, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public static RTHandle Alloc(int width, int height, GraphicsFormat format, int slices = 1, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => s_DefaultInstance.Alloc(width, height, format, slices, filterMode, wrapMode, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public static RTHandle Alloc(int width, int height, RTHandleAllocInfo info)
            => s_DefaultInstance.Alloc(width, height, info);

        public static RTHandle Alloc(int width, int height, TextureWrapMode wrapModeU, TextureWrapMode wrapModeV, TextureWrapMode wrapModeW = TextureWrapMode.Repeat, int slices = 1, DepthBits depthBufferBits = DepthBits.None, GraphicsFormat colorFormat = GraphicsFormat.R8G8B8A8_SRGB, FilterMode filterMode = FilterMode.Point, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => s_DefaultInstance.Alloc(width, height, wrapModeU, wrapModeV, wrapModeW, slices, depthBufferBits, colorFormat, filterMode, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public static RTHandle Alloc(RenderTexture tex, bool transferOwnership = false)
            => s_DefaultInstance.Alloc(tex, transferOwnership);

        public static RTHandle Alloc(in RenderTextureDescriptor descriptor, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, string name = "")
        {
            var fmt = DescriptorFormat(in descriptor, out var depthBits);
            return s_DefaultInstance.Alloc(descriptor.width, descriptor.height, descriptor.volumeDepth, depthBits, fmt, filterMode, wrapMode, descriptor.dimension, descriptor.enableRandomWrite, descriptor.useMipMap, descriptor.autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, (MSAASamples)descriptor.msaaSamples, descriptor.bindMS, descriptor.useDynamicScale, false, descriptor.memoryless, descriptor.vrUsage, name);
        }

        public static RTHandle Alloc(RenderTargetIdentifier tex) => s_DefaultInstance.Alloc(tex);
        public static RTHandle Alloc(RenderTargetIdentifier tex, string name) => s_DefaultInstance.Alloc(tex, name);
        public static RTHandle Alloc(Texture tex) => s_DefaultInstance.Alloc(tex);

        public static RTHandle Alloc(ScaleFunc scaleFunc, int slices = 1, DepthBits depthBufferBits = DepthBits.None, GraphicsFormat colorFormat = GraphicsFormat.R8G8B8A8_SRGB, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => s_DefaultInstance.Alloc(scaleFunc, slices, depthBufferBits, colorFormat, filterMode, wrapMode, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public static RTHandle Alloc(ScaleFunc scaleFunc, GraphicsFormat format, int slices = 1, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => s_DefaultInstance.Alloc(scaleFunc, format, slices, filterMode, wrapMode, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public static RTHandle Alloc(ScaleFunc scaleFunc, in RenderTextureDescriptor descriptor, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, string name = "")
        {
            var fmt = DescriptorFormat(in descriptor, out var depthBits);
            return s_DefaultInstance.Alloc(scaleFunc, descriptor.volumeDepth, depthBits, fmt, filterMode, wrapMode, descriptor.dimension, descriptor.enableRandomWrite, descriptor.useMipMap, descriptor.autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, (MSAASamples)descriptor.msaaSamples, descriptor.bindMS, descriptor.useDynamicScale, false, descriptor.memoryless, descriptor.vrUsage, name);
        }

        public static RTHandle Alloc(ScaleFunc scaleFunc, RTHandleAllocInfo info)
            => s_DefaultInstance.Alloc(scaleFunc, info);

        public static RTHandle Alloc(Vector2 scaleFactor, int slices = 1, DepthBits depthBufferBits = DepthBits.None, GraphicsFormat colorFormat = GraphicsFormat.R8G8B8A8_SRGB, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => s_DefaultInstance.Alloc(scaleFactor, slices, depthBufferBits, colorFormat, filterMode, wrapMode, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public static RTHandle Alloc(Vector2 scaleFactor, GraphicsFormat format, int slices = 1, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => s_DefaultInstance.Alloc(scaleFactor, format, slices, filterMode, wrapMode, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public static RTHandle Alloc(Vector2 scaleFactor, in RenderTextureDescriptor descriptor, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, string name = "")
        {
            var fmt = DescriptorFormat(in descriptor, out var depthBits);
            return s_DefaultInstance.Alloc(scaleFactor, descriptor.volumeDepth, depthBits, fmt, filterMode, wrapMode, descriptor.dimension, descriptor.enableRandomWrite, descriptor.useMipMap, descriptor.autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, (MSAASamples)descriptor.msaaSamples, descriptor.bindMS, descriptor.useDynamicScale, false, descriptor.memoryless, descriptor.vrUsage, name);
        }

        public static RTHandle Alloc(Vector2 scaleFactor, RTHandleAllocInfo info)
            => s_DefaultInstance.Alloc(scaleFactor, info);
    }

    public partial class ConstantBuffer
    {
        private static readonly List<ConstantBufferBase> s_RegisteredBuffers = new List<ConstantBufferBase>();

        internal static void Register(ConstantBufferBase cb)
        {
            if (cb != null && !s_RegisteredBuffers.Contains(cb))
                s_RegisteredBuffers.Add(cb);
        }

        public static void PushGlobal<CBType>(CommandBuffer cmd, in CBType data, int shaderId) where CBType : struct
            => ConstantBufferSingleton<CBType>.instance.PushGlobal(cmd, in data, shaderId);

        public static void PushGlobal<CBType>(in CBType data, int shaderId) where CBType : struct
            => ConstantBufferSingleton<CBType>.instance.PushGlobal(in data, shaderId);

        public static void Push<CBType>(CommandBuffer cmd, in CBType data, ComputeShader cs, int shaderId) where CBType : struct
        {
            var inst = ConstantBufferSingleton<CBType>.instance;
            inst.UpdateData(cmd, in data);
            inst.Set(cmd, cs, shaderId);
        }

        public static void Push<CBType>(in CBType data, ComputeShader cs, int shaderId) where CBType : struct
        {
            var inst = ConstantBufferSingleton<CBType>.instance;
            inst.UpdateData(in data);
            inst.Set(cs, shaderId);
        }

        public static void Push<CBType>(CommandBuffer cmd, in CBType data, Material mat, int shaderId) where CBType : struct
        {
            var inst = ConstantBufferSingleton<CBType>.instance;
            inst.UpdateData(cmd, in data);
            inst.Set(mat, shaderId);
        }

        public static void Push<CBType>(in CBType data, Material mat, int shaderId) where CBType : struct
        {
            var inst = ConstantBufferSingleton<CBType>.instance;
            inst.UpdateData(in data);
            inst.Set(mat, shaderId);
        }

        public static void UpdateData<CBType>(CommandBuffer cmd, in CBType data) where CBType : struct
            => ConstantBufferSingleton<CBType>.instance.UpdateData(cmd, in data);

        public static void UpdateData<CBType>(in CBType data) where CBType : struct
            => ConstantBufferSingleton<CBType>.instance.UpdateData(in data);

        public static void SetGlobal<CBType>(CommandBuffer cmd, int shaderId) where CBType : struct
            => ConstantBufferSingleton<CBType>.instance.SetGlobal(cmd, shaderId);

        public static void SetGlobal<CBType>(int shaderId) where CBType : struct
            => ConstantBufferSingleton<CBType>.instance.SetGlobal(shaderId);

        public static void Set<CBType>(CommandBuffer cmd, ComputeShader cs, int shaderId) where CBType : struct
            => ConstantBufferSingleton<CBType>.instance.Set(cmd, cs, shaderId);

        public static void Set<CBType>(ComputeShader cs, int shaderId) where CBType : struct
            => ConstantBufferSingleton<CBType>.instance.Set(cs, shaderId);

        public static void Set<CBType>(Material mat, int shaderId) where CBType : struct
            => ConstantBufferSingleton<CBType>.instance.Set(mat, shaderId);

        public static void ReleaseAll()
        {
            for (int i = 0; i < s_RegisteredBuffers.Count; i++)
                s_RegisteredBuffers[i]?.Release();
            s_RegisteredBuffers.Clear();
        }
    }

    public partial class ConstantBuffer<CBType> : ConstantBufferBase where CBType : struct
    {
        private readonly HashSet<int> m_GlobalBindings = new HashSet<int>();
        private readonly CBType[] m_Data = new CBType[1];
        private ComputeBuffer m_GPUConstantBuffer;

        public ConstantBuffer()
        {
            EnsureBuffer();
        }

        private void EnsureBuffer()
        {
            if (m_GPUConstantBuffer == null)
            {
                int rawSize = UnsafeUtility.SizeOf<CBType>();
                int alignedStride = ((Math.Max(rawSize, 1) + 15) / 16) * 16;
                m_GPUConstantBuffer = new ComputeBuffer(1, alignedStride, ComputeBufferType.Constant);
                ConstantBuffer.Register(this);
            }
        }

        public void UpdateData(CommandBuffer cmd, in CBType data)
        {
            EnsureBuffer();
            m_Data[0] = data;
            if (cmd != null)
                cmd.SetBufferData(m_GPUConstantBuffer, m_Data);
            else
                m_GPUConstantBuffer.SetData(m_Data);
        }

        public void UpdateData(in CBType data)
        {
            EnsureBuffer();
            m_Data[0] = data;
            m_GPUConstantBuffer.SetData(m_Data);
        }

        public void SetGlobal(CommandBuffer cmd, int shaderId)
        {
            EnsureBuffer();
            m_GlobalBindings.Add(shaderId);
            cmd?.SetGlobalConstantBuffer(m_GPUConstantBuffer, shaderId, 0, m_GPUConstantBuffer.stride);
        }

        public void SetGlobal(int shaderId)
        {
            EnsureBuffer();
            m_GlobalBindings.Add(shaderId);
            Shader.SetGlobalConstantBuffer(shaderId, m_GPUConstantBuffer, 0, m_GPUConstantBuffer.stride);
        }

        public void Set(CommandBuffer cmd, ComputeShader cs, int shaderId)
        {
            EnsureBuffer();
            cmd?.SetComputeConstantBufferParam(cs, shaderId, m_GPUConstantBuffer, 0, m_GPUConstantBuffer.stride);
        }

        public void Set(ComputeShader cs, int shaderId)
        {
            EnsureBuffer();
            cs?.SetConstantBuffer(shaderId, m_GPUConstantBuffer, 0, m_GPUConstantBuffer.stride);
        }

        public void Set(Material mat, int shaderId)
        {
            EnsureBuffer();
            mat?.SetConstantBuffer(shaderId, m_GPUConstantBuffer, 0, m_GPUConstantBuffer.stride);
        }

        public void Set(MaterialPropertyBlock mpb, int shaderId)
        {
            EnsureBuffer();
            mpb?.SetConstantBuffer(shaderId, m_GPUConstantBuffer, 0, m_GPUConstantBuffer.stride);
        }

        public void PushGlobal(CommandBuffer cmd, in CBType data, int shaderId)
        {
            UpdateData(cmd, in data);
            SetGlobal(cmd, shaderId);
        }

        public void PushGlobal(in CBType data, int shaderId)
        {
            UpdateData(in data);
            SetGlobal(shaderId);
        }

        public override void Release()
        {
            foreach (var id in m_GlobalBindings)
                Shader.SetGlobalConstantBuffer(id, (ComputeBuffer)null, 0, 0);
            m_GlobalBindings.Clear();
            CoreUtils.SafeRelease(m_GPUConstantBuffer);
            m_GPUConstantBuffer = null;
        }
    }

    internal partial class ConstantBufferSingleton<CBType> : ConstantBuffer<CBType> where CBType : struct
    {
        private static ConstantBufferSingleton<CBType> s_Instance;
        internal static ConstantBufferSingleton<CBType> instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = new ConstantBufferSingleton<CBType>();
                return s_Instance;
            }
        }

        public override void Release()
        {
            base.Release();
            s_Instance = null;
        }
    }
}
