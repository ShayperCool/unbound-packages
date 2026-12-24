// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace UnityEngine.Polybrush
{
    internal static class PolyMeshUtility
    {
        sealed class CachedTopology
        {
            internal int geometryVersion;
            internal Dictionary<int, List<int>> commonVertices;
            internal Dictionary<int, List<int>> smoothNeighbors;
            internal HashSet<int> openEdgeVertices;
        }

        static readonly ConditionalWeakTable<PolyMesh, CachedTopology> s_TopologyCache =
            new ConditionalWeakTable<PolyMesh, CachedTopology>();

        internal static readonly Color clear = new Color(0f, 0f, 0f, 0f);

        internal static Mesh DeepCopy(Mesh src)
        {
            if (src == null)
                return null;

            var dst = new Mesh { name = src.name };
            Copy(dst, src);
            return dst;
        }

        internal static void Copy(Mesh dst, Mesh src)
        {
            if (dst == null || src == null)
                return;

            dst.Clear();
            dst.indexFormat = src.indexFormat;
            dst.vertices = src.vertices;
            dst.normals = src.normals;
            dst.tangents = src.tangents;
            dst.colors = src.colors;

            var uvs = new List<Vector4>();
            for (int ch = 0; ch < 4; ch++)
            {
                uvs.Clear();
                src.GetUVs(ch, uvs);
                if (uvs.Count > 0)
                    dst.SetUVs(ch, uvs);
            }

            dst.subMeshCount = src.subMeshCount;
            for (int s = 0; s < src.subMeshCount; s++)
                dst.SetIndices(src.GetIndices(s), src.GetTopology(s), s);

            if (src.boneWeights != null && src.boneWeights.Length > 0)
                dst.boneWeights = src.boneWeights;
            if (src.bindposes != null && src.bindposes.Length > 0)
                dst.bindposes = src.bindposes;

            int vCount = src.vertexCount;
            for (int b = 0; b < src.blendShapeCount; b++)
            {
                string shapeName = src.GetBlendShapeName(b);
                int frames = src.GetBlendShapeFrameCount(b);
                for (int f = 0; f < frames; f++)
                {
                    var dv = new Vector3[vCount];
                    var dn = new Vector3[vCount];
                    var dt = new Vector3[vCount];
                    src.GetBlendShapeFrameVertices(b, f, dv, dn, dt);
                    dst.AddBlendShapeFrame(shapeName, src.GetBlendShapeFrameWeight(b, f), dv, dn, dt);
                }
            }

            dst.RecalculateBounds();
        }

        internal static Mesh CreateOverlayMesh(PolyMesh polyMesh)
        {
            if (polyMesh == null || polyMesh.vertices == null)
                return null;

            var overlay = new Mesh { name = "PolybrushOverlay" };
            int vCount = polyMesh.vertices.Length;
            overlay.vertices = polyMesh.vertices;

            var colors = new Color[vCount];
            for (int i = 0; i < vCount; i++)
                colors[i] = clear;
            overlay.colors = colors;

            int[] tris = polyMesh.GetTriangles();
            if (tris != null && tris.Length >= 3)
            {
                int triCount = tris.Length / 3;
                var lineIndices = new int[triCount * 6];
                int o = 0;
                for (int i = 0; i < triCount * 3; i += 3)
                {
                    int a = tris[i];
                    int b = tris[i + 1];
                    int c = tris[i + 2];
                    lineIndices[o++] = a; lineIndices[o++] = b;
                    lineIndices[o++] = b; lineIndices[o++] = c;
                    lineIndices[o++] = c; lineIndices[o++] = a;
                }
                overlay.SetIndices(lineIndices, MeshTopology.Lines, 0);
            }

            overlay.RecalculateBounds();
            return overlay;
        }

        internal static Mesh CreateVertexBillboardMesh(PolyMesh polyMesh, IList<int> indices)
        {
            if (polyMesh == null || polyMesh.vertices == null || indices == null)
                return null;

            var mesh = new Mesh { name = "PolybrushVertexBillboards" };
            Vector3[] verts = null;
            Vector2[] uv0 = null;
            Vector2[] uv1 = null;
            Color[] colors = null;
            int[] tris = null;
            UpdateVertexBillboardMesh(mesh, polyMesh, indices, ref verts, ref uv0, ref uv1, ref colors, ref tris);
            return mesh;
        }

        internal static void UpdateVertexBillboardMesh(
            Mesh mesh,
            PolyMesh polyMesh,
            IList<int> indices,
            ref Vector3[] verts,
            ref Vector2[] uv0,
            ref Vector2[] uv1,
            ref Color[] colors,
            ref int[] tris)
        {
            if (mesh == null || polyMesh == null || polyMesh.vertices == null || indices == null)
                return;

            int count = Mathf.Min(indices.Count, 16000);
            if (count == 0)
            {
                mesh.Clear(true);
                return;
            }

            int vertLen = count * 4;
            int triLen = count * 6;
            bool resized = verts == null || verts.Length != vertLen;

            if (resized)
            {
                verts = new Vector3[vertLen];
                uv0 = new Vector2[vertLen];
                uv1 = new Vector2[vertLen];
                colors = new Color[vertLen];
                tris = new int[triLen];

                for (int i = 0; i < count; i++)
                {
                    int b = i * 4;
                    uv0[b] = new Vector2(0f, 0f);
                    uv0[b + 1] = new Vector2(1f, 0f);
                    uv0[b + 2] = new Vector2(1f, 1f);
                    uv0[b + 3] = new Vector2(0f, 1f);

                    uv1[b] = new Vector2(-1f, -1f);
                    uv1[b + 1] = new Vector2(1f, -1f);
                    uv1[b + 2] = new Vector2(1f, 1f);
                    uv1[b + 3] = new Vector2(-1f, 1f);

                    colors[b] = Color.white;
                    colors[b + 1] = Color.white;
                    colors[b + 2] = Color.white;
                    colors[b + 3] = Color.white;

                    int t = i * 6;
                    tris[t] = b;
                    tris[t + 1] = b + 2;
                    tris[t + 2] = b + 1;
                    tris[t + 3] = b;
                    tris[t + 4] = b + 3;
                    tris[t + 5] = b + 2;
                }
            }

            Vector3[] srcVerts = polyMesh.vertices;
            for (int i = 0; i < count; i++)
            {
                int vIdx = indices[i];
                Vector3 pos = (uint)vIdx < (uint)srcVerts.Length ? srcVerts[vIdx] : Vector3.zero;
                int b = i * 4;
                verts[b] = pos;
                verts[b + 1] = pos;
                verts[b + 2] = pos;
                verts[b + 3] = pos;
            }

            if (resized)
                mesh.Clear(true);

            mesh.vertices = verts;
            if (resized)
            {
                mesh.uv = uv0;
                mesh.uv2 = uv1;
                mesh.colors = colors;
                mesh.triangles = tris;
            }
            mesh.RecalculateBounds();
        }

        static CachedTopology GetOrBuildTopology(PolyMesh mesh)
        {
            if (s_TopologyCache.TryGetValue(mesh, out var cached) &&
                cached.geometryVersion == mesh.geometryVersion)
            {
                return cached;
            }

            var fresh = new CachedTopology { geometryVersion = mesh.geometryVersion };
            s_TopologyCache.Remove(mesh);
            s_TopologyCache.Add(mesh, fresh);
            return fresh;
        }

        internal static Dictionary<int, List<int>> GetCommonVertices(PolyMesh mesh)
        {
            if (mesh == null || mesh.vertices == null)
                return new Dictionary<int, List<int>>();

            CachedTopology cache = GetOrBuildTopology(mesh);
            if (cache.commonVertices != null)
                return cache.commonVertices;

            var verts = mesh.vertices;
            var lookup = new Dictionary<RndVec3, List<int>>(verts.Length);
            for (int i = 0; i < verts.Length; i++)
            {
                RndVec3 key = verts[i];
                if (!lookup.TryGetValue(key, out var group))
                {
                    group = new List<int>(2);
                    lookup[key] = group;
                }
                group.Add(i);
            }

            var result = new Dictionary<int, List<int>>(verts.Length);
            foreach (var kv in lookup)
            {
                var group = kv.Value;
                for (int i = 0; i < group.Count; i++)
                    result[group[i]] = group;
            }

            cache.commonVertices = result;
            return result;
        }

        internal static Dictionary<PolyEdge, List<int>> GetAdjacentTriangles(PolyMesh mesh)
        {
            var map = new Dictionary<PolyEdge, List<int>>();
            if (mesh == null)
                return map;

            int[] tris = mesh.GetTriangles();
            int triCount = tris.Length / 3;
            for (int t = 0; t < triCount; t++)
            {
                int a = tris[t * 3];
                int b = tris[t * 3 + 1];
                int c = tris[t * 3 + 2];

                AddEdgeTriangle(map, new PolyEdge(a, b), t);
                AddEdgeTriangle(map, new PolyEdge(b, c), t);
                AddEdgeTriangle(map, new PolyEdge(c, a), t);
            }
            return map;
        }

        static void AddEdgeTriangle(Dictionary<PolyEdge, List<int>> map, PolyEdge edge, int triIndex)
        {
            if (!map.TryGetValue(edge, out var list))
            {
                list = new List<int>(2);
                map[edge] = list;
            }
            list.Add(triIndex);
        }

        internal static HashSet<int> GetOpenEdgeVertices(PolyMesh mesh)
        {
            if (mesh == null || mesh.vertices == null)
                return new HashSet<int>();

            CachedTopology cache = GetOrBuildTopology(mesh);
            if (cache.openEdgeVertices != null)
                return cache.openEdgeVertices;

            var common = GetCommonVertices(mesh);
            int vCount = mesh.vertexCount;
            var canonical = new int[vCount];
            for (int i = 0; i < vCount; i++)
            {
                if (common.TryGetValue(i, out var group) && group.Count > 0)
                    canonical[i] = group[0];
                else
                    canonical[i] = i;
            }

            var edgeCounts = new Dictionary<PolyEdge, int>();
            int[] tris = mesh.GetTriangles();
            int triLen = tris.Length - (tris.Length % 3);
            for (int i = 0; i < triLen; i += 3)
            {
                int a = tris[i];
                int b = tris[i + 1];
                int c = tris[i + 2];
                if ((uint)a >= (uint)vCount || (uint)b >= (uint)vCount || (uint)c >= (uint)vCount)
                    continue;

                int ca = canonical[a];
                int cb = canonical[b];
                int cc = canonical[c];

                IncrementEdge(edgeCounts, new PolyEdge(ca, cb));
                IncrementEdge(edgeCounts, new PolyEdge(cb, cc));
                IncrementEdge(edgeCounts, new PolyEdge(cc, ca));
            }

            var openCanonical = new HashSet<int>();
            foreach (var kv in edgeCounts)
            {
                if (kv.Value == 1)
                {
                    openCanonical.Add(kv.Key.x);
                    openCanonical.Add(kv.Key.y);
                }
            }

            var openVerts = new HashSet<int>();
            for (int i = 0; i < vCount; i++)
            {
                if (openCanonical.Contains(canonical[i]))
                    openVerts.Add(i);
            }

            cache.openEdgeVertices = openVerts;
            return openVerts;
        }

        static void IncrementEdge(Dictionary<PolyEdge, int> counts, PolyEdge edge)
        {
            if (edge.x == edge.y)
                return;
            counts.TryGetValue(edge, out int cur);
            counts[edge] = cur + 1;
        }

        internal static Dictionary<int, List<int>> GetSmoothSeamLookup(PolyMesh mesh)
        {
            if (mesh == null || mesh.vertices == null)
                return new Dictionary<int, List<int>>();

            CachedTopology cache = GetOrBuildTopology(mesh);
            if (cache.smoothNeighbors != null)
                return cache.smoothNeighbors;

            int vCount = mesh.vertexCount;
            var commonLookup = GetCommonVertices(mesh);
            var adjacency = new Dictionary<int, HashSet<int>>(vCount);

            int[] tris = mesh.GetTriangles();
            int triLen = tris.Length - (tris.Length % 3);
            for (int i = 0; i < triLen; i += 3)
            {
                int a = tris[i];
                int b = tris[i + 1];
                int c = tris[i + 2];
                AddNeighbor(adjacency, a, b);
                AddNeighbor(adjacency, a, c);
                AddNeighbor(adjacency, b, a);
                AddNeighbor(adjacency, b, c);
                AddNeighbor(adjacency, c, a);
                AddNeighbor(adjacency, c, b);
            }

            var result = new Dictionary<int, List<int>>(vCount);
            for (int i = 0; i < vCount; i++)
            {
                var merged = new HashSet<int>();
                if (commonLookup.TryGetValue(i, out var welded))
                {
                    for (int w = 0; w < welded.Count; w++)
                    {
                        if (adjacency.TryGetValue(welded[w], out var set))
                        {
                            foreach (int n in set)
                                merged.Add(n);
                        }
                    }
                }
                else if (adjacency.TryGetValue(i, out var set))
                {
                    foreach (int n in set)
                        merged.Add(n);
                }

                result[i] = new List<int>(merged);
            }

            cache.smoothNeighbors = result;
            return result;
        }

        static void AddNeighbor(Dictionary<int, HashSet<int>> map, int v, int neighbor)
        {
            if (!map.TryGetValue(v, out var set))
            {
                set = new HashSet<int>();
                map[v] = set;
            }
            set.Add(neighbor);
        }

        internal static void ClearCache(PolyMesh mesh)
        {
            if (mesh == null)
                return;
            s_TopologyCache.Remove(mesh);
        }
    }
}
