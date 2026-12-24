using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEditor.TerrainTools
{
    internal static class NoiseUtils
    {
        public const int kNumBlitPasses = 2;

        private static readonly Dictionary<string, Material> s_BlitMaterials = new Dictionary<string, Material>();
        private static Material s_PreviewMaterial;
        private static readonly int s_UvYId = Shader.PropertyToID("_UVY");
        private static readonly int s_NoiseTransformId = Shader.PropertyToID("_NoiseTransform");
        private static readonly int s_NoiseTexId = Shader.PropertyToID("_NoiseTex");

        public static GraphicsFormat singleChannelFormat => FilterUtility.defaultFormat;
        public static GraphicsFormat previewFormat => GraphicsFormat.R8G8B8A8_UNorm;

        public static Material GetDefaultBlitMaterial(NoiseSettings noise)
        {
            string fractal = noise?.domainSettings?.fractalTypeName;
            if (string.IsNullOrEmpty(fractal) || (fractal != "Fbm" && fractal != "None" && fractal != "Strata"))
                fractal = "Fbm";

            if (s_BlitMaterials.TryGetValue(fractal, out Material cached) && cached != null)
                return cached;

            string shaderName = $"Hidden/TerrainTools/Noise/NoiseBlit/NoiseBlit{fractal}";
            Shader s = Shader.Find(shaderName);
            if (s == null)
                return null;

            var mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            s_BlitMaterials[fractal] = mat;
            return mat;
        }

        public static void Blit2D(
            NoiseSettings noise,
            RenderTexture dest,
            Material mat = null,
            Matrix4x4? overrideTransform = null,
            Texture overridePositionTexture = null,
            bool heightmapAsY = false)
        {
            if (noise == null || dest == null)
                return;

            Material useMat = mat != null ? mat : GetDefaultBlitMaterial(noise);
            if (useMat == null)
                return;

            noise.SetupMaterial(useMat);
            Utility.SetMaterialKeyword(useMat, "USE_HEIGHTMAP_Y", false);
            if (overrideTransform.HasValue)
            {
                useMat.SetMatrix(s_NoiseTransformId, overrideTransform.Value);
            }
            int dimOffset = 1;
            if (overridePositionTexture != null)
            {
                if (heightmapAsY)
                {
                    Utility.SetMaterialKeyword(useMat, "USE_NOISE_TEXTURE", false);
                    Utility.SetMaterialKeyword(useMat, "USE_HEIGHTMAP_Y", true);
                    useMat.SetTexture(s_NoiseTexId, overridePositionTexture);
                    dimOffset = 2; // 3D pass evaluates (u, height, v)
                }
                else
                {
                    Utility.SetMaterialKeyword(useMat, "USE_NOISE_TEXTURE", true);
                    useMat.SetTexture(s_NoiseTexId, overridePositionTexture);
                }
            }
            useMat.SetFloat(s_UvYId, 0f);
            int pass = NoiseLib.GetNoiseTypePassIndex(noise.domainSettings?.noiseTypeName, dimOffset);
            Graphics.Blit(Texture2D.whiteTexture, dest, useMat, pass);
        }

        public static void Blit3D(NoiseSettings noise, RenderTexture dest, float sliceY, Material mat = null)
        {
            if (noise == null || dest == null)
                return;

            Material useMat = mat != null ? mat : GetDefaultBlitMaterial(noise);
            if (useMat == null)
                return;

            noise.SetupMaterial(useMat);
            Utility.SetMaterialKeyword(useMat, "USE_HEIGHTMAP_Y", false);
            useMat.SetFloat(s_UvYId, sliceY);
            int pass = NoiseLib.GetNoiseTypePassIndex(noise.domainSettings?.noiseTypeName, 2);
            Graphics.Blit(Texture2D.whiteTexture, dest, useMat, pass);
        }

        public static void BlitPreview2D(NoiseSettings noise, RenderTexture dest)
        {
            if (noise == null || dest == null)
                return;

            RTHandle tmp = RTUtils.GetTempHandle(dest.width, dest.height, 0, singleChannelFormat);
            try
            {
                Blit2D(noise, tmp.RT);
                if (s_PreviewMaterial == null)
                {
                    Shader s = Shader.Find("Hidden/TerrainTools/Noise/Preview");
                    if (s != null) s_PreviewMaterial = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
                }
                if (s_PreviewMaterial != null)
                    Graphics.Blit(tmp.RT, dest, s_PreviewMaterial, 0);
                else
                    Graphics.Blit(tmp.RT, dest);
            }
            finally
            {
                RTUtils.Release(tmp);
            }
        }

        public static void BakeToTexture2D(NoiseSettings noise, Texture2D dest)
        {
            if (noise == null || dest == null)
                return;

            RTHandle rt = RTUtils.GetTempHandle(dest.width, dest.height, 0, previewFormat);
            try
            {
                BlitPreview2D(noise, rt.RT);
                using (new ActiveRenderTextureScope(rt.RT))
                {
                    dest.ReadPixels(new Rect(0, 0, dest.width, dest.height), 0, 0);
                    dest.Apply(false, false);
                }
            }
            finally
            {
                RTUtils.Release(rt);
            }
        }

        public static void BakeToTexture3D(NoiseSettings noise, Texture3D dest)
        {
            if (noise == null || dest == null || dest.width <= 0 || dest.height <= 0 || dest.depth <= 0)
                return;

            int w = dest.width;
            int h = dest.height;
            int d = dest.depth;
            int sliceLen = w * h;
            var allPixels = new Color[sliceLen * d];

            RTHandle rawSlice = RTUtils.GetTempHandle(w, h, 0, singleChannelFormat);
            RTHandle previewSlice = RTUtils.GetTempHandle(w, h, 0, previewFormat);
            var readTex = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            try
            {
                if (s_PreviewMaterial == null)
                {
                    Shader s = Shader.Find("Hidden/TerrainTools/Noise/Preview");
                    if (s != null) s_PreviewMaterial = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
                }

                for (int z = 0; z < d; z++)
                {
                    float sliceY = (z + 0.5f) / (float)d;
                    Blit3D(noise, rawSlice.RT, sliceY);
                    if (s_PreviewMaterial != null)
                        Graphics.Blit(rawSlice.RT, previewSlice.RT, s_PreviewMaterial, 0);
                    else
                        Graphics.Blit(rawSlice.RT, previewSlice.RT);

                    using (new ActiveRenderTextureScope(previewSlice.RT))
                    {
                        readTex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                        readTex.Apply(false, false);
                    }

                    Color[] slicePixels = readTex.GetPixels();
                    System.Array.Copy(slicePixels, 0, allPixels, z * sliceLen, sliceLen);
                }

                dest.SetPixels(allPixels);
                dest.Apply(false, false);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(readTex);
                RTUtils.Release(previewSlice);
                RTUtils.Release(rawSlice);
            }
        }
    }
}
