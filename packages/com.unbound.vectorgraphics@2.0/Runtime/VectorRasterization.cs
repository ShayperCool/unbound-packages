// Clean-room Unbound VectorGraphics GPU Sprite Rasterizer (MIT License)
using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

namespace Unity.VectorGraphics
{
    public static partial class VectorUtils
    {
        private static Material s_DemultiplyMat;
        private static Material s_ExpandEdgesMat;
        private static Material s_BlendMaxMat;
        private static Mesh s_ScratchRenderMesh;

        private static Material GetCachedMaterial(ref Material field, string shaderName)
        {
            if (field != null)
                return field;
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
                return null;
            field = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return field;
        }

        private static Mesh GetScratchRenderMesh()
        {
            if (s_ScratchRenderMesh == null)
            {
                s_ScratchRenderMesh = new Mesh
                {
                    name = "UnboundVectorRenderScratch",
                    hideFlags = HideFlags.HideAndDontSave
                };
                s_ScratchRenderMesh.MarkDynamic();
            }
            return s_ScratchRenderMesh;
        }

        public static void RenderSprite(Sprite sprite, Material mat, bool clear = true)
        {
            if (sprite == null || mat == null)
                return;

            Vector2[] sVerts = sprite.vertices;
            ushort[] sTris = sprite.triangles;
            if (sVerts == null || sVerts.Length == 0 || sTris == null || sTris.Length == 0)
            {
                if (clear)
                    GL.Clear(true, true, Color.clear);
                return;
            }

            Mesh mesh = GetScratchRenderMesh();
            mesh.Clear();

            int vCount = sVerts.Length;
            var pos = new Vector3[vCount];
            for (int i = 0; i < vCount; i++)
                pos[i] = new Vector3(sVerts[i].x, sVerts[i].y, 0f);
            mesh.vertices = pos;

            Vector2[] sUV = sprite.uv;
            if (sUV != null && sUV.Length == vCount)
                mesh.uv = sUV;

            if (sprite.HasVertexAttribute(VertexAttribute.Color))
            {
                NativeSlice<Color32> colSlice = sprite.GetVertexAttribute<Color32>(VertexAttribute.Color);
                var cols = new Color32[vCount];
                for (int i = 0; i < vCount; i++)
                    cols[i] = colSlice[i];
                mesh.colors32 = cols;
            }
            else
            {
                var cols = new Color32[vCount];
                var white = new Color32(255, 255, 255, 255);
                for (int i = 0; i < vCount; i++)
                    cols[i] = white;
                mesh.colors32 = cols;
            }

            if (sprite.HasVertexAttribute(VertexAttribute.TexCoord2))
            {
                NativeSlice<Vector2> uv2Slice = sprite.GetVertexAttribute<Vector2>(VertexAttribute.TexCoord2);
                var uv2 = new Vector2[vCount];
                for (int i = 0; i < vCount; i++)
                    uv2[i] = uv2Slice[i];
                mesh.uv3 = uv2;
            }

            var tris = new int[sTris.Length];
            for (int i = 0; i < sTris.Length; i++)
                tris[i] = sTris[i];
            mesh.triangles = tris;

            Bounds b = sprite.bounds;
            float left = b.min.x;
            float right = b.max.x;
            float bottom = b.min.y;
            float top = b.max.y;
            if (right - left <= Epsilon) { left = -0.5f; right = 0.5f; }
            if (top - bottom <= Epsilon) { bottom = -0.5f; top = 0.5f; }

            Texture prevTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
            bool boundSpriteTex = sprite.texture != null && mat.HasProperty("_MainTex");
            if (boundSpriteTex)
                mat.SetTexture("_MainTex", sprite.texture);

            GL.PushMatrix();
            try
            {
                GL.LoadProjectionMatrix(Matrix4x4.Ortho(left, right, bottom, top, -10f, 10f));
                GL.modelview = Matrix4x4.identity;

                if (clear)
                    GL.Clear(true, true, Color.clear);

                if (mat.SetPass(0))
                {
                    Graphics.DrawMeshNow(mesh, Matrix4x4.identity);
                }
            }
            finally
            {
                GL.PopMatrix();
                if (boundSpriteTex)
                    mat.SetTexture("_MainTex", prevTex);
            }
        }

        public static Texture2D RenderSpriteToTexture2D(
            Sprite sprite,
            int width,
            int height,
            Material mat,
            int antiAliasing = 1,
            bool expandEdges = false)
        {
            if (sprite == null || mat == null || width <= 0 || height <= 0)
                return null;

            int samples = antiAliasing <= 1 ? 1 : (antiAliasing <= 2 ? 2 : (antiAliasing <= 4 ? 4 : 8));
            RenderTextureReadWrite rw = QualitySettings.activeColorSpace == ColorSpace.Linear
                ? RenderTextureReadWrite.sRGB
                : RenderTextureReadWrite.Default;

            RenderTexture prevRT = RenderTexture.active;
            RenderTexture rtDraw = null;
            RenderTexture rtDemult = null;
            RenderTexture rtExpand = null;

            try
            {
                rtDraw = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, rw, samples);
                RenderTexture.active = rtDraw;
                RenderSprite(sprite, mat, clear: true);

                RenderTexture finalRT = rtDraw;

                Material demultMat = GetCachedMaterial(ref s_DemultiplyMat, "Hidden/VectorDemultiply");
                if (demultMat != null)
                {
                    rtDemult = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, rw, 1);
                    RenderTexture.active = rtDemult;
                    GL.Clear(false, true, Color.clear);
                    Graphics.Blit(rtDraw, rtDemult, demultMat);
                    finalRT = rtDemult;

                    if (expandEdges)
                    {
                        Material expandMat = GetCachedMaterial(ref s_ExpandEdgesMat, "Hidden/VectorExpandEdges");
                        Material blendMaxMat = GetCachedMaterial(ref s_BlendMaxMat, "Hidden/VectorBlendMax");
                        if (expandMat != null && blendMaxMat != null)
                        {
                            rtExpand = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, rw, 1);
                            RenderTexture.active = rtExpand;
                            GL.Clear(false, true, Color.clear);
                            Graphics.Blit(rtDemult, rtExpand, expandMat);
                            Graphics.Blit(rtDemult, rtExpand, blendMaxMat);
                            finalRT = rtExpand;
                        }
                    }
                }

                RenderTexture.active = finalRT;
                var result = new Texture2D(width, height, TextureFormat.RGBA32, false);
                result.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                result.Apply(updateMipmaps: false, makeNoLongerReadable: false);
                return result;
            }
            finally
            {
                RenderTexture.active = prevRT;
                if (rtDraw != null) RenderTexture.ReleaseTemporary(rtDraw);
                if (rtDemult != null) RenderTexture.ReleaseTemporary(rtDemult);
                if (rtExpand != null) RenderTexture.ReleaseTemporary(rtExpand);
            }
        }
    }
}
