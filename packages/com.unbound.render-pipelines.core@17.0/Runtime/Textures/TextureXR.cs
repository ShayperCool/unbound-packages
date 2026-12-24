// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEngine.Rendering
{
    public static partial class TextureXR
    {
        private static int s_MaxViews = 1;
        private static Texture2D s_BlackTexture2D;
        private static Texture2D s_WhiteTexture2D;
        private static Texture2D s_ClearTexture2D;
        private static Texture2D s_MagentaTexture2D;
        private static Texture2DArray s_BlackTexture2DArray;
        private static Texture3D s_BlackTexture3D;
        private static RenderTexture s_BlackUIntTexture2D;
        private static RenderTexture s_BlackUIntTexture2DArray;

        private static RTHandle s_BlackTexture2DRTH;
        private static RTHandle s_WhiteTexture2DRTH;
        private static RTHandle s_ClearTexture2DRTH;
        private static RTHandle s_MagentaTexture2DRTH;
        private static RTHandle s_BlackTexture2DArrayRTH;
        private static RTHandle s_BlackTexture3DRTH;
        private static RTHandle s_BlackUIntTextureRTH;
        private static RTHandle s_BlackUIntTextureArrayRTH;

        public static int maxViews
        {
            set => s_MaxViews = value > 1 ? value : 1;
        }

        public static int slices => s_MaxViews;

        public static bool useTexArray => s_MaxViews > 1;

        public static TextureDimension dimension => useTexArray ? TextureDimension.Tex2DArray : TextureDimension.Tex2D;

        private static Texture2D CreateColorTexture2D(Color color, string name)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false, true);
            tex.name = name;
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.SetPixel(0, 0, color);
            tex.Apply(false, true);
            return tex;
        }

        private static RTHandle EnsureRTHandle(ref RTHandle handle, Texture texture)
        {
            if (handle == null || handle.rt != null || handle.externalTexture != texture)
            {
                handle?.Release();
                handle = RTHandles.Alloc(texture);
            }
            return handle;
        }

        public static RTHandle GetBlackTexture()
        {
            if (useTexArray)
                return GetBlackTextureArray();
            if (s_BlackTexture2D == null)
                s_BlackTexture2D = CreateColorTexture2D(new Color(0f, 0f, 0f, 1f), "BlackTexture2D");
            return EnsureRTHandle(ref s_BlackTexture2DRTH, s_BlackTexture2D);
        }

        public static RTHandle GetWhiteTexture()
        {
            if (s_WhiteTexture2D == null)
                s_WhiteTexture2D = CreateColorTexture2D(Color.white, "WhiteTexture2D");
            return EnsureRTHandle(ref s_WhiteTexture2DRTH, s_WhiteTexture2D);
        }

        public static RTHandle GetClearTexture()
        {
            if (s_ClearTexture2D == null)
                s_ClearTexture2D = CreateColorTexture2D(new Color(0f, 0f, 0f, 0f), "ClearTexture2D");
            return EnsureRTHandle(ref s_ClearTexture2DRTH, s_ClearTexture2D);
        }

        public static RTHandle GetMagentaTexture()
        {
            if (s_MagentaTexture2D == null)
                s_MagentaTexture2D = CreateColorTexture2D(Color.magenta, "MagentaTexture2D");
            return EnsureRTHandle(ref s_MagentaTexture2DRTH, s_MagentaTexture2D);
        }

        public static RTHandle GetBlackTextureArray()
        {
            if (s_BlackTexture2DArray == null)
            {
                int sliceCount = slices > 1 ? slices : 1;
                s_BlackTexture2DArray = new Texture2DArray(1, 1, sliceCount, TextureFormat.RGBA32, false, true);
                s_BlackTexture2DArray.name = "BlackTexture2DArray";
                s_BlackTexture2DArray.hideFlags = HideFlags.HideAndDontSave;
                var black = new Color[] { new Color(0f, 0f, 0f, 1f) };
                for (int i = 0; i < sliceCount; i++)
                    s_BlackTexture2DArray.SetPixels(black, i);
                s_BlackTexture2DArray.Apply(false, true);
            }
            return EnsureRTHandle(ref s_BlackTexture2DArrayRTH, s_BlackTexture2DArray);
        }

        public static RTHandle GetBlackTexture3D()
        {
            if (s_BlackTexture3D == null)
            {
                s_BlackTexture3D = new Texture3D(1, 1, 1, TextureFormat.RGBA32, false);
                s_BlackTexture3D.name = "BlackTexture3D";
                s_BlackTexture3D.hideFlags = HideFlags.HideAndDontSave;
                s_BlackTexture3D.SetPixel(0, 0, 0, new Color(0f, 0f, 0f, 1f));
                s_BlackTexture3D.Apply(false, true);
            }
            return EnsureRTHandle(ref s_BlackTexture3DRTH, s_BlackTexture3D);
        }

        public static RTHandle GetBlackUIntTexture()
        {
            if (useTexArray)
            {
                if (s_BlackUIntTexture2DArray == null)
                {
                    var desc = new RenderTextureDescriptor(1, 1, GraphicsFormat.R32_UInt, 0)
                    {
                        dimension = TextureDimension.Tex2DArray,
                        volumeDepth = slices > 1 ? slices : 1,
                        enableRandomWrite = true,
                        msaaSamples = 1,
                    };
                    s_BlackUIntTexture2DArray = new RenderTexture(desc)
                    {
                        name = "BlackUIntTexture2DArray",
                        hideFlags = HideFlags.HideAndDontSave,
                    };
                    s_BlackUIntTexture2DArray.Create();
                    s_BlackUIntTextureArrayRTH?.Release();
                    s_BlackUIntTextureArrayRTH = RTHandles.Alloc(s_BlackUIntTexture2DArray);
                }
                return s_BlackUIntTextureArrayRTH;
            }
            else
            {
                if (s_BlackUIntTexture2D == null)
                {
                    var desc = new RenderTextureDescriptor(1, 1, GraphicsFormat.R32_UInt, 0)
                    {
                        dimension = TextureDimension.Tex2D,
                        enableRandomWrite = true,
                        msaaSamples = 1,
                    };
                    s_BlackUIntTexture2D = new RenderTexture(desc)
                    {
                        name = "BlackUIntTexture2D",
                        hideFlags = HideFlags.HideAndDontSave,
                    };
                    s_BlackUIntTexture2D.Create();
                    s_BlackUIntTextureRTH?.Release();
                    s_BlackUIntTextureRTH = RTHandles.Alloc(s_BlackUIntTexture2D);
                }
                return s_BlackUIntTextureRTH;
            }
        }

        public static void Initialize(CommandBuffer cmd, ComputeShader clearR32_UIntShader)
        {
            _ = GetBlackTexture();
            _ = GetWhiteTexture();
            _ = GetClearTexture();
            _ = GetMagentaTexture();
            _ = GetBlackTexture3D();
            _ = GetBlackTextureArray();
            var uintTex = GetBlackUIntTexture();
            if (cmd != null && clearR32_UIntShader != null && uintTex != null)
            {
                int kernel = useTexArray
                    ? clearR32_UIntShader.FindKernel("ClearUIntTextureArray")
                    : clearR32_UIntShader.FindKernel("ClearUIntTexture");
                if (kernel >= 0)
                {
                    cmd.SetComputeTextureParam(clearR32_UIntShader, kernel, "_Target", uintTex);
                    cmd.DispatchCompute(clearR32_UIntShader, kernel, 1, 1, slices);
                }
            }
        }
    }
}
