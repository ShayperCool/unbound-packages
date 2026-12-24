using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    public struct ActiveRenderTextureScope : IDisposable
    {
        private readonly RenderTexture m_PreviousActive;

        public ActiveRenderTextureScope(RenderTexture rt)
        {
            m_PreviousActive = RenderTexture.active;
            RenderTexture.active = rt;
        }

        public void Dispose()
        {
            RenderTexture.active = m_PreviousActive;
        }
    }

    public class RTHandle
    {
        public struct RTHandleScope : IDisposable
        {
            private RTHandle m_Handle;

            internal RTHandleScope(RTHandle handle)
            {
                m_Handle = handle;
            }

            public void Dispose()
            {
                if (m_Handle != null)
                {
                    RTUtils.Release(m_Handle);
                    m_Handle = null;
                }
            }
        }

        private readonly RenderTexture m_RT;
        internal readonly bool m_IsTemp;

        internal RTHandle(RenderTexture rt, bool isTemp)
        {
            m_RT = rt;
            m_IsTemp = isTemp;
        }

        public RenderTexture RT => m_RT;

        public RenderTextureDescriptor Desc => m_RT != null ? m_RT.descriptor : default;

        public string Name
        {
            get => m_RT != null ? m_RT.name : string.Empty;
            set
            {
                if (m_RT != null)
                    m_RT.name = value;
            }
        }

        public RTHandle WithName(string name)
        {
            Name = name;
            return this;
        }

        public RTHandleScope Scoped() => new RTHandleScope(this);

        public static implicit operator RenderTexture(RTHandle handle) => handle != null ? handle.m_RT : null;
        public static implicit operator Texture(RTHandle handle) => handle != null ? handle.m_RT : null;
    }

    public static class RTUtils
    {
        private static readonly HashSet<RTHandle> s_ActiveHandles = new HashSet<RTHandle>();

        public static int GetHandleCount() => s_ActiveHandles.Count;

        public static RenderTextureDescriptor GetDescriptor(
            int width, int height, int depth, GraphicsFormat format, int mipCount = 0, bool srgb = false)
        {
            var desc = new RenderTextureDescriptor(width, height, format, depth)
            {
                enableRandomWrite = false,
                useMipMap = mipCount > 0,
                autoGenerateMips = false,
                mipCount = mipCount,
                sRGB = srgb,
                msaaSamples = 1,
                dimension = TextureDimension.Tex2D,
            };
            return desc;
        }

        public static RenderTextureDescriptor GetDescriptor(
            int width, int height, int depth, RenderTextureFormat format, int mipCount = 0, bool srgb = false)
        {
            var desc = new RenderTextureDescriptor(width, height, format, depth)
            {
                enableRandomWrite = false,
                useMipMap = mipCount > 0,
                autoGenerateMips = false,
                mipCount = mipCount,
                sRGB = srgb,
                msaaSamples = 1,
                dimension = TextureDimension.Tex2D,
            };
            return desc;
        }

        public static RenderTextureDescriptor GetDescriptorRW(
            int width, int height, int depth, GraphicsFormat format, int mipCount = 0, bool srgb = false)
        {
            var desc = GetDescriptor(width, height, depth, format, mipCount, srgb);
            desc.enableRandomWrite = true;
            return desc;
        }

        public static RenderTextureDescriptor GetDescriptorRW(
            int width, int height, int depth, RenderTextureFormat format, int mipCount = 0, bool srgb = false)
        {
            var desc = GetDescriptor(width, height, depth, format, mipCount, srgb);
            desc.enableRandomWrite = true;
            return desc;
        }

        public static RTHandle GetTempHandle(int width, int height, int depth, GraphicsFormat format)
        {
            return GetTempHandle(GetDescriptor(width, height, depth, format));
        }

        public static RTHandle GetTempHandle(RenderTextureDescriptor desc)
        {
            RenderTexture rt = RenderTexture.GetTemporary(desc);
            var handle = new RTHandle(rt, true);
            s_ActiveHandles.Add(handle);
            return handle;
        }

        public static RTHandle GetNewHandle(int width, int height, int depth, GraphicsFormat format)
        {
            return GetNewHandle(GetDescriptor(width, height, depth, format));
        }

        public static RTHandle GetNewHandle(RenderTextureDescriptor desc)
        {
            var rt = new RenderTexture(desc);
            rt.Create();
            var handle = new RTHandle(rt, false);
            s_ActiveHandles.Add(handle);
            return handle;
        }

        public static void Release(RTHandle handle)
        {
            if (handle == null || handle.RT == null)
                return;

            if (!s_ActiveHandles.Remove(handle))
            {
                throw new InvalidOperationException("Attempted to release an RTHandle that is not tracked or was already released.");
            }

            if (handle.m_IsTemp)
            {
                if (RenderTexture.active == handle.RT)
                    RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(handle.RT);
            }
            else
            {
                Destroy(handle.RT);
            }
        }

        public static void Destroy(RenderTexture rt)
        {
            if (rt == null)
                return;

            if (RenderTexture.active == rt)
                RenderTexture.active = null;

            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }

    public static class MeshUtils
    {
        public enum ShaderPass
        {
            Height = 0,
            Mask = 1,
        }

        private static Material s_DefaultProjectionMaterial;

        public static Material defaultProjectionMaterial
        {
            get
            {
                if (s_DefaultProjectionMaterial == null)
                {
                    Shader shader = Shader.Find("Hidden/TerrainTools/MeshUtility");
                    if (shader != null)
                    {
                        s_DefaultProjectionMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    }
                }
                return s_DefaultProjectionMaterial;
            }
        }

        public static Quaternion QuaternionFromMatrix(Matrix4x4 m)
        {
            float m00 = m.m00, m01 = m.m01, m02 = m.m02;
            float m10 = m.m10, m11 = m.m11, m12 = m.m12;
            float m20 = m.m20, m21 = m.m21, m22 = m.m22;

            float trace = m00 + m11 + m22;
            float x, y, z, w;

            if (trace > 0f)
            {
                float s = Mathf.Sqrt(trace + 1f) * 2f;
                w = 0.25f * s;
                x = (m21 - m12) / s;
                y = (m02 - m20) / s;
                z = (m10 - m01) / s;
            }
            else if (m00 > m11 && m00 > m22)
            {
                float s = Mathf.Sqrt(1f + m00 - m11 - m22) * 2f;
                w = (m21 - m12) / s;
                x = 0.25f * s;
                y = (m01 + m10) / s;
                z = (m02 + m20) / s;
            }
            else if (m11 > m22)
            {
                float s = Mathf.Sqrt(1f + m11 - m00 - m22) * 2f;
                w = (m02 - m20) / s;
                x = (m01 + m10) / s;
                y = 0.25f * s;
                z = (m12 + m21) / s;
            }
            else
            {
                float s = Mathf.Sqrt(1f + m22 - m00 - m11) * 2f;
                w = (m10 - m01) / s;
                x = (m02 + m20) / s;
                y = (m12 + m21) / s;
                z = 0.25f * s;
            }

            float invLen = 1f / Mathf.Sqrt(x * x + y * y + z * z + w * w);
            return new Quaternion(x * invLen, y * invLen, z * invLen, w * invLen);
        }

        public static Bounds TransformBounds(Matrix4x4 m, Bounds bounds)
        {
            Vector3 center = m.MultiplyPoint3x4(bounds.center);
            Vector3 ext = bounds.extents;

            float ex = Mathf.Abs(m.m00) * ext.x + Mathf.Abs(m.m01) * ext.y + Mathf.Abs(m.m02) * ext.z;
            float ey = Mathf.Abs(m.m10) * ext.x + Mathf.Abs(m.m11) * ext.y + Mathf.Abs(m.m12) * ext.z;
            float ez = Mathf.Abs(m.m20) * ext.x + Mathf.Abs(m.m21) * ext.y + Mathf.Abs(m.m22) * ext.z;

            return new Bounds(center, new Vector3(ex * 2f, ey * 2f, ez * 2f));
        }

        public static void RenderTopdownProjection(Mesh mesh, Matrix4x4 model, RenderTexture destination, Material mat, ShaderPass pass)
        {
            if (mesh == null || destination == null)
                return;

            Material useMat = mat != null ? mat : defaultProjectionMaterial;
            if (useMat == null)
                return;

            Bounds worldBounds = TransformBounds(model, mesh.bounds);
            Vector3 min = worldBounds.min;
            Vector3 max = worldBounds.max;
            float sizeX = Mathf.Max(max.x - min.x, 1e-4f);
            float sizeZ = Mathf.Max(max.z - min.z, 1e-4f);
            float sizeY = Mathf.Max(max.y - min.y, 1e-4f);

            Matrix4x4 proj = Matrix4x4.Ortho(-sizeX * 0.5f, sizeX * 0.5f, -sizeZ * 0.5f, sizeZ * 0.5f, -sizeY, sizeY);
            Matrix4x4 camWorld = Matrix4x4.TRS(
                new Vector3(worldBounds.center.x, worldBounds.center.y, worldBounds.center.z),
                Quaternion.Euler(90f, 0f, 0f),
                Vector3.one);
            // Flip Z for OpenGL/GL.modelview convention where camera looks down -Z (top faces closer than bottom).
            Matrix4x4 view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * camWorld.inverse;

            useMat.SetVector("_HeightBounds", new Vector4(min.y, max.y, 0f, 0f));

            using (new ActiveRenderTextureScope(destination))
            {
                GL.PushMatrix();
                GL.Clear(true, true, Color.clear);
                GL.LoadProjectionMatrix(proj);
                GL.modelview = view;
                if (useMat.SetPass((int)pass))
                {
                    Graphics.DrawMeshNow(mesh, model);
                }
                GL.PopMatrix();
            }
        }
    }

    public static class Utility
    {
        private static Material s_DefaultPreviewMaterial;
        private static Material s_PaintHeightMaterial;
        private static Material s_TexelValidityMaterial;

        private static readonly int s_FilterTexId = Shader.PropertyToID("_FilterTex");
        private static readonly int s_TexelValidityTexId = Shader.PropertyToID("_TexelValidityTex");
        private static readonly int s_PcPixelsPerMeterId = Shader.PropertyToID("_PcPixelsPerMeter");
        private static readonly int s_PcUVToHeightmapUVId = Shader.PropertyToID("_PcUVToHeightmapUV");

        public static Material GetDefaultPreviewMaterial(bool filtersPreviewEnabled = false)
        {
            if (s_DefaultPreviewMaterial == null)
            {
                Shader shader = Shader.Find("Hidden/TerrainTools/BrushPreview");
                if (shader != null)
                {
                    s_DefaultPreviewMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                }
            }

            if (s_DefaultPreviewMaterial != null)
            {
                SetMaterialKeyword(s_DefaultPreviewMaterial, FilterUtility.filterPreviewKeyword, filtersPreviewEnabled);
            }
            return s_DefaultPreviewMaterial;
        }

        public static Material GetPaintHeightMaterial()
        {
            if (s_PaintHeightMaterial == null)
            {
                Shader shader = Shader.Find("Hidden/TerrainEngine/PaintHeightTool");
                if (shader != null)
                {
                    s_PaintHeightMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                }
            }
            return s_PaintHeightMaterial;
        }

        private static Material GetTexelValidityMaterial()
        {
            if (s_TexelValidityMaterial == null)
            {
                Shader shader = Shader.Find("Hidden/TerrainTools/TexelValidityBlit");
                if (shader != null)
                {
                    s_TexelValidityMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                }
            }
            return s_TexelValidityMaterial;
        }

        public static void SetMaterialKeyword(Material mat, string keyword, bool enabled)
        {
            if (mat == null || string.IsNullOrEmpty(keyword))
                return;

            if (enabled)
                mat.EnableKeyword(keyword);
            else
                mat.DisableKeyword(keyword);
        }

        public static void SetupMaterialForPainting(PaintContext paintContext, BrushTransform brushTransform, Material material)
        {
            if (paintContext == null || material == null)
                return;

            TerrainPaintUtility.SetupTerrainToolMaterialProperties(paintContext, brushTransform, material);

            float ppmX = paintContext.pixelSize.x > 1e-6f ? 1f / paintContext.pixelSize.x : 1f;
            float ppmY = paintContext.pixelSize.y > 1e-6f ? 1f / paintContext.pixelSize.y : 1f;
            material.SetVector(s_PcPixelsPerMeterId, new Vector4(ppmX, ppmY, 0f, 0f));

            Terrain origin = paintContext.originTerrain;
            if (origin != null && origin.terrainData != null)
            {
                int res = Mathf.Max(origin.terrainData.heightmapResolution, 1);
                float sx = paintContext.pixelRect.width / (float)res;
                float sy = paintContext.pixelRect.height / (float)res;
                float ox = paintContext.pixelRect.x / (float)res;
                float oy = paintContext.pixelRect.y / (float)res;
                material.SetVector(s_PcUVToHeightmapUVId, new Vector4(sx, sy, ox, oy));
            }
            else
            {
                material.SetVector(s_PcUVToHeightmapUVId, new Vector4(1f, 1f, 0f, 0f));
            }
        }

        public static void SetupMaterialForPaintingWithTexelValidityContext(
            PaintContext paintContext, PaintContext texelCtx, BrushTransform brushTransform, Material material)
        {
            SetupMaterialForPainting(paintContext, brushTransform, material);
            if (material != null && texelCtx != null)
            {
                material.SetTexture(s_TexelValidityTexId, texelCtx.sourceRenderTexture);
            }
        }

        public static PaintContext CollectTexelValidity(Terrain terrain, Rect boundsInTerrainSpace, int extraBorderPixels = 0)
        {
            if (terrain == null || terrain.terrainData == null)
                return null;

            int res = terrain.terrainData.heightmapResolution;
            PaintContext ctx = PaintContext.CreateFromBounds(terrain, boundsInTerrainSpace, res, res, extraBorderPixels, false);
            ctx.CreateRenderTargets(RenderTextureFormat.R8);
            Material validityMat = GetTexelValidityMaterial();
            ctx.Gather(
                t => Texture2D.whiteTexture,
                new Color(0f, 0f, 0f, 0f),
                validityMat,
                0);
            return ctx;
        }

        public static Vector2 AnimationCurveToRenderTexture(AnimationCurve curve, ref Texture2D tex)
        {
            if (tex == null)
            {
                tex = new Texture2D(256, 1, TextureFormat.RFloat, false, true)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave,
                };
            }

            if (curve == null)
            {
                return new Vector2(0f, 1f);
            }

            int width = tex.width;
            if (width <= 0)
            {
                return new Vector2(0f, 1f);
            }

            float minVal = float.MaxValue;
            float maxVal = float.MinValue;
            float invDenom = width > 1 ? 1f / (width - 1) : 0f;

            for (int x = 0; x < width; x++)
            {
                float t = x * invDenom;
                float val = curve.Evaluate(t);
                if (val < minVal) minVal = val;
                if (val > maxVal) maxVal = val;
                tex.SetPixel(x, 0, new Color(val, val, val, 1f));
            }

            tex.Apply(false, false);
            return new Vector2(minVal, maxVal);
        }

        public static void GenerateAndSetFilterRT(
            IBrushUIGroup commonUI, IBrushRenderUnderCursor brushRender, RenderTexture destinationRenderTexture, Material mat)
        {
            if (commonUI == null || mat == null)
                return;

            bool hasFilters = commonUI.hasEnabledFilters;
            if (hasFilters && destinationRenderTexture != null)
            {
                commonUI.GenerateBrushMask(brushRender, destinationRenderTexture);
                mat.SetTexture(s_FilterTexId, destinationRenderTexture);
            }
            else
            {
                mat.SetTexture(s_FilterTexId, Texture2D.whiteTexture);
            }
            SetMaterialKeyword(mat, FilterUtility.filterPreviewKeyword, hasFilters);
        }

        public static void GenerateAndSetFilterRT(
            IBrushUIGroup commonUI, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture, Material mat)
        {
            if (commonUI == null || mat == null)
                return;

            bool hasFilters = commonUI.hasEnabledFilters;
            if (hasFilters && destinationRenderTexture != null)
            {
                commonUI.GenerateBrushMask(sourceRenderTexture, destinationRenderTexture);
                mat.SetTexture(s_FilterTexId, destinationRenderTexture);
            }
            else
            {
                mat.SetTexture(s_FilterTexId, Texture2D.whiteTexture);
            }
            SetMaterialKeyword(mat, FilterUtility.filterPreviewKeyword, hasFilters);
        }
    }
}
