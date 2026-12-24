using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    internal static class UvUnwrapping
    {
        private static readonly List<Vector2> s_TempUVs = new List<Vector2>(64);
        private static readonly List<int> s_TempIndexes = new List<int>(64);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetStaticCaches()
        {
            s_TempUVs.Clear();
            s_TempIndexes.Clear();
        }

        public static void Unwrap(ProBuilderMesh mesh, Face face, Vector3 projection = default)
        {
            if (mesh == null || face == null || face.manualUV)
                return;

            var positions = mesh.positionsInternal;
            var textures = mesh.texturesInternal;
            if (positions == null || positions.Length == 0)
                return;

            if (textures == null || textures.Length != positions.Length)
            {
                textures = new Vector2[positions.Length];
                mesh.texturesInternal = textures;
            }

            var distinct = face.distinctIndexesInternal;
            if (distinct == null || distinct.Length == 0)
                return;

            var uv = face.uv;
            Vector3 normal = projection.sqrMagnitude > 1e-8f ? projection : Math.Normal(mesh, face);
            if (normal.sqrMagnitude < 1e-8f)
                normal = Vector3.up;

            bool useWorld = uv.useWorldSpace && mesh.transform != null;
            if (useWorld)
                normal = mesh.transform.TransformDirection(normal).normalized;

            Projection.GetProjectionBasis(normal, out Vector3 uAxis, out Vector3 vAxis);

            s_TempUVs.Clear();
            int n = distinct.Length;
            float minU = float.MaxValue, maxU = float.MinValue;
            float minV = float.MaxValue, maxV = float.MinValue;

            for (int i = 0; i < n; i++)
            {
                Vector3 p = positions[distinct[i]];
                if (useWorld)
                    p = mesh.transform.TransformPoint(p);

                float u = Vector3.Dot(p, uAxis);
                float v = Vector3.Dot(p, vAxis);
                if (uv.swapUV)
                {
                    float tmp = u; u = v; v = tmp;
                }
                if (uv.flipU) u = -u;
                if (uv.flipV) v = -v;

                if (u < minU) minU = u;
                if (u > maxU) maxU = u;
                if (v < minV) minV = v;
                if (v > maxV) maxV = v;
                s_TempUVs.Add(new Vector2(u, v));
            }

            float spanU = maxU - minU;
            float spanV = maxV - minV;

            // Fill mode normalization
            if (uv.fill == AutoUnwrapSettings.Fill.Stretch)
            {
                float invU = spanU > 1e-6f ? 1f / spanU : 1f;
                float invV = spanV > 1e-6f ? 1f / spanV : 1f;
                for (int i = 0; i < n; i++)
                {
                    var t = s_TempUVs[i];
                    s_TempUVs[i] = new Vector2((t.x - minU) * invU, (t.y - minV) * invV);
                }
                minU = 0f; maxU = 1f; minV = 0f; maxV = 1f;
            }
            else if (uv.fill == AutoUnwrapSettings.Fill.Fit)
            {
                float maxSpan = Mathf.Max(spanU, spanV);
                float inv = maxSpan > 1e-6f ? 1f / maxSpan : 1f;
                for (int i = 0; i < n; i++)
                {
                    var t = s_TempUVs[i];
                    s_TempUVs[i] = new Vector2((t.x - minU) * inv, (t.y - minV) * inv);
                }
                maxU = spanU * inv;
                maxV = spanV * inv;
                minU = 0f; minV = 0f;
            }

            // Apply scale (tiling multiplier; safe against 0)
            float sx = Mathf.Abs(uv.scale.x) > 1e-6f ? uv.scale.x : 1f;
            float sy = Mathf.Abs(uv.scale.y) > 1e-6f ? uv.scale.y : 1f;
            for (int i = 0; i < n; i++)
            {
                var t = s_TempUVs[i];
                s_TempUVs[i] = new Vector2(t.x * sx, t.y * sy);
            }

            // Apply rotation around UV bounds center
            if (Mathf.Abs(uv.rotation) > 1e-5f)
            {
                float rad = uv.rotation * Mathf.Deg2Rad;
                float cos = Mathf.Cos(rad);
                float sin = Mathf.Sin(rad);
                float cu = 0.5f * (minU + maxU) * sx;
                float cv = 0.5f * (minV + maxV) * sy;
                for (int i = 0; i < n; i++)
                {
                    var t = s_TempUVs[i];
                    float du = t.x - cu;
                    float dv = t.y - cv;
                    s_TempUVs[i] = new Vector2(cu + du * cos - dv * sin, cv + du * sin + dv * cos);
                }
            }

            // Apply anchor
            if (uv.anchor != AutoUnwrapSettings.Anchor.None)
            {
                float bMinU = float.MaxValue, bMaxU = float.MinValue;
                float bMinV = float.MaxValue, bMaxV = float.MinValue;
                for (int i = 0; i < n; i++)
                {
                    var t = s_TempUVs[i];
                    if (t.x < bMinU) bMinU = t.x;
                    if (t.x > bMaxU) bMaxU = t.x;
                    if (t.y < bMinV) bMinV = t.y;
                    if (t.y > bMaxV) bMaxV = t.y;
                }
                Vector2 shift = Vector2.zero;
                switch (uv.anchor)
                {
                    case AutoUnwrapSettings.Anchor.LowerLeft: shift = new Vector2(-bMinU, -bMinV); break;
                    case AutoUnwrapSettings.Anchor.LowerCenter: shift = new Vector2(0.5f - 0.5f * (bMinU + bMaxU), -bMinV); break;
                    case AutoUnwrapSettings.Anchor.LowerRight: shift = new Vector2(1f - bMaxU, -bMinV); break;
                    case AutoUnwrapSettings.Anchor.MiddleLeft: shift = new Vector2(-bMinU, 0.5f - 0.5f * (bMinV + bMaxV)); break;
                    case AutoUnwrapSettings.Anchor.MiddleCenter: shift = new Vector2(0.5f - 0.5f * (bMinU + bMaxU), 0.5f - 0.5f * (bMinV + bMaxV)); break;
                    case AutoUnwrapSettings.Anchor.MiddleRight: shift = new Vector2(1f - bMaxU, 0.5f - 0.5f * (bMinV + bMaxV)); break;
                    case AutoUnwrapSettings.Anchor.UpperLeft: shift = new Vector2(-bMinU, 1f - bMaxV); break;
                    case AutoUnwrapSettings.Anchor.UpperCenter: shift = new Vector2(0.5f - 0.5f * (bMinU + bMaxU), 1f - bMaxV); break;
                    case AutoUnwrapSettings.Anchor.UpperRight: shift = new Vector2(1f - bMaxU, 1f - bMaxV); break;
                }
                for (int i = 0; i < n; i++)
                    s_TempUVs[i] += shift;
            }

            // Apply offset and write back
            Vector2 off = uv.offset;
            for (int i = 0; i < n; i++)
                textures[distinct[i]] = s_TempUVs[i] + off;
        }
    }
}
