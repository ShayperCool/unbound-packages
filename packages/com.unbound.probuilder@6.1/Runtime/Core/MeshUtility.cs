using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.ProBuilder
{
    public static class MeshUtility
    {
        public static Vertex[] GetVertices(this Mesh mesh)
        {
            if (mesh == null)
                throw new ArgumentNullException(nameof(mesh));

            int count = mesh.vertexCount;
            var verts = new Vertex[count];
            var pos = mesh.vertices;
            var col = mesh.colors;
            var norm = mesh.normals;
            var tan = mesh.tangents;
            var uv0 = mesh.uv;
            var uv2 = mesh.uv2;
            var uv3 = new List<Vector4>();
            var uv4 = new List<Vector4>();
            mesh.GetUVs(2, uv3);
            mesh.GetUVs(3, uv4);

            bool hasPos = pos != null && pos.Length == count;
            bool hasCol = col != null && col.Length == count;
            bool hasNorm = norm != null && norm.Length == count;
            bool hasTan = tan != null && tan.Length == count;
            bool hasUv0 = uv0 != null && uv0.Length == count;
            bool hasUv2 = uv2 != null && uv2.Length == count;
            bool hasUv3 = uv3.Count == count;
            bool hasUv4 = uv4.Count == count;

            for (int i = 0; i < count; i++)
            {
                var v = new Vertex();
                if (hasPos) v.position = pos[i];
                if (hasCol) v.color = col[i];
                if (hasNorm) v.normal = norm[i];
                if (hasTan) v.tangent = tan[i];
                if (hasUv0) v.uv0 = uv0[i];
                if (hasUv2) v.uv2 = uv2[i];
                if (hasUv3) v.uv3 = uv3[i];
                if (hasUv4) v.uv4 = uv4[i];
                verts[i] = v;
            }
            return verts;
        }

        private readonly struct SpatialCellKey : IEquatable<SpatialCellKey>
        {
            public readonly long x, y, z;
            public SpatialCellKey(long x, long y, long z) { this.x = x; this.y = y; this.z = z; }
            public bool Equals(SpatialCellKey other) => x == other.x && y == other.y && z == other.z;
            public override bool Equals(object obj) => obj is SpatialCellKey other && Equals(other);
            public override int GetHashCode()
            {
                unchecked
                {
                    long h = x * 73856093L ^ y * 19349663L ^ z * 83492791L;
                    return (int)(h ^ (h >> 32));
                }
            }
        }

        public static void CollapseSharedVertices(Mesh mesh, Vertex[] vertices = null)
        {
            if (mesh == null)
                throw new ArgumentNullException(nameof(mesh));

            var verts = vertices ?? mesh.GetVertices();
            int subMeshCount = mesh.subMeshCount;
            var uniqueVerts = new List<Vertex>(verts.Length);
            var remap = new int[verts.Length];

            // Spatial hash grid with cellSize matching Math.Approx3 tolerance (0.0001f).
            // Checking the 27 neighboring 3D cells guarantees exact Vertex.Equals matching
            // even across cell boundaries in O(N) time.
            const double invCell = 10000.0; // 1 / 0.0001
            var cells = new Dictionary<SpatialCellKey, List<int>>(verts.Length);
            List<int> nonFiniteBucket = null;

            for (int i = 0; i < verts.Length; i++)
            {
                var v = verts[i];
                Vector3 p = v.position;
                bool finite = !(float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) ||
                                float.IsInfinity(p.x) || float.IsInfinity(p.y) || float.IsInfinity(p.z)) &&
                              System.Math.Abs(p.x) < 1e12 && System.Math.Abs(p.y) < 1e12 && System.Math.Abs(p.z) < 1e12;

                int matchedIdx = -1;
                if (finite)
                {
                    long cx = (long)System.Math.Floor(p.x * invCell);
                    long cy = (long)System.Math.Floor(p.y * invCell);
                    long cz = (long)System.Math.Floor(p.z * invCell);

                    for (int dx = -1; dx <= 1 && matchedIdx < 0; dx++)
                    {
                        for (int dy = -1; dy <= 1 && matchedIdx < 0; dy++)
                        {
                            for (int dz = -1; dz <= 1; dz++)
                            {
                                if (cells.TryGetValue(new SpatialCellKey(cx + dx, cy + dy, cz + dz), out var bucket))
                                {
                                    for (int b = 0; b < bucket.Count; b++)
                                    {
                                        int cand = bucket[b];
                                        if (v.Equals(uniqueVerts[cand]))
                                        {
                                            matchedIdx = cand;
                                            break;
                                        }
                                    }
                                    if (matchedIdx >= 0) break;
                                }
                            }
                        }
                    }

                    if (matchedIdx < 0)
                    {
                        matchedIdx = uniqueVerts.Count;
                        uniqueVerts.Add(v);
                        var key = new SpatialCellKey(cx, cy, cz);
                        if (!cells.TryGetValue(key, out var bucket))
                        {
                            bucket = new List<int>(4);
                            cells[key] = bucket;
                        }
                        bucket.Add(matchedIdx);
                    }
                }
                else
                {
                    if (nonFiniteBucket != null)
                    {
                        for (int b = 0; b < nonFiniteBucket.Count; b++)
                        {
                            int cand = nonFiniteBucket[b];
                            if (v.Equals(uniqueVerts[cand]))
                            {
                                matchedIdx = cand;
                                break;
                            }
                        }
                    }
                    if (matchedIdx < 0)
                    {
                        matchedIdx = uniqueVerts.Count;
                        uniqueVerts.Add(v);
                        if (nonFiniteBucket == null) nonFiniteBucket = new List<int>(4);
                        nonFiniteBucket.Add(matchedIdx);
                    }
                }

                remap[i] = matchedIdx;
            }

            var subIndices = new int[subMeshCount][];
            var subTopos = new MeshTopology[subMeshCount];
            for (int s = 0; s < subMeshCount; s++)
            {
                subTopos[s] = mesh.GetTopology(s);
                var idx = mesh.GetIndices(s);
                for (int i = 0; i < idx.Length; i++)
                    idx[i] = remap[idx[i]];
                subIndices[s] = idx;
            }

            Vertex.SetMesh(mesh, uniqueVerts);
            mesh.subMeshCount = subMeshCount;
            for (int s = 0; s < subMeshCount; s++)
                mesh.SetIndices(subIndices[s], subTopos[s], s);
            mesh.RecalculateBounds();
        }

        public static void FitToSize(ProBuilderMesh mesh, Bounds currentSize, Vector3 sizeToFit)
        {
            if (mesh == null || mesh.vertexCount < 1) return;
            Vector3 scale = new Vector3(
                currentSize.size.x > 1e-5f ? sizeToFit.x / currentSize.size.x : 1f,
                currentSize.size.y > 1e-5f ? sizeToFit.y / currentSize.size.y : 1f,
                currentSize.size.z > 1e-5f ? sizeToFit.z / currentSize.size.z : 1f
            );
            var pos = mesh.positionsInternal;
            Vector3 center = currentSize.center;
            for (int i = 0; i < pos.Length; i++)
            {
                Vector3 d = pos[i] - center;
                pos[i] = new Vector3(center.x + d.x * scale.x, center.y + d.y * scale.y, center.z + d.z * scale.z);
            }
        }

        public static void Compile(ProBuilderMesh probuilderMesh, Mesh targetMesh, MeshTopology preferredTopology = MeshTopology.Triangles)
        {
            if (probuilderMesh == null) throw new ArgumentNullException(nameof(probuilderMesh));
            if (targetMesh == null) throw new ArgumentNullException(nameof(targetMesh));

            var pos = probuilderMesh.positionsInternal;
            int vertCount = pos != null ? pos.Length : 0;

            targetMesh.Clear();
            targetMesh.indexFormat = vertCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            if (vertCount == 0)
            {
                targetMesh.RecalculateBounds();
                return;
            }

            targetMesh.vertices = pos;

            var mr = probuilderMesh.GetComponent<MeshRenderer>();
            int matCount = mr != null && mr.sharedMaterials != null ? mr.sharedMaterials.Length : 1;
            if (matCount < 1) matCount = 1;

            var submeshes = Submesh.GetSubmeshes(probuilderMesh.facesInternal, matCount, preferredTopology);
            targetMesh.subMeshCount = submeshes.Length;
            for (int i = 0; i < submeshes.Length; i++)
                targetMesh.SetIndices(submeshes[i].indexesInternal, submeshes[i].topology, i, calculateBounds: false);

            targetMesh.RecalculateBounds();
        }

        public static void CopyTo(Mesh source, Mesh destination)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (destination == null) throw new ArgumentNullException(nameof(destination));

            destination.Clear();
            destination.indexFormat = source.indexFormat;
            destination.vertices = source.vertices;
            destination.normals = source.normals;
            destination.tangents = source.tangents;
            destination.colors = source.colors;
            destination.uv = source.uv;
            destination.uv2 = source.uv2;
            var uv3 = new List<Vector4>();
            source.GetUVs(2, uv3);
            if (uv3.Count > 0) destination.SetUVs(2, uv3);
            var uv4 = new List<Vector4>();
            source.GetUVs(3, uv4);
            if (uv4.Count > 0) destination.SetUVs(3, uv4);

            destination.subMeshCount = source.subMeshCount;
            for (int s = 0; s < source.subMeshCount; s++)
                destination.SetIndices(source.GetIndices(s), source.GetTopology(s), s);
            destination.RecalculateBounds();
        }

        public static Mesh DeepCopy(Mesh source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var copy = new Mesh { name = source.name };
            CopyTo(source, copy);
            return copy;
        }

        public static void GenerateTangent(Mesh mesh)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            int vertCount = mesh.vertexCount;
            if (vertCount == 0) return;

            var verts = mesh.vertices;
            var norms = mesh.normals;
            var uvs = mesh.uv;
            if (norms == null || norms.Length != vertCount)
            {
                mesh.RecalculateNormals();
                norms = mesh.normals;
            }
            bool hasUvs = uvs != null && uvs.Length == vertCount;

            var tan1 = new Vector3[vertCount];
            var tan2 = new Vector3[vertCount];

            if (hasUvs)
            {
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    if (mesh.GetTopology(s) != MeshTopology.Triangles) continue;
                    var tris = mesh.GetTriangles(s);
                    for (int i = 0; i + 2 < tris.Length; i += 3)
                    {
                        int i1 = tris[i], i2 = tris[i + 1], i3 = tris[i + 2];
                        Vector3 v1 = verts[i1], v2 = verts[i2], v3 = verts[i3];
                        Vector2 w1 = uvs[i1], w2 = uvs[i2], w3 = uvs[i3];
                        float x1 = v2.x - v1.x, x2 = v3.x - v1.x;
                        float y1 = v2.y - v1.y, y2 = v3.y - v1.y;
                        float z1 = v2.z - v1.z, z2 = v3.z - v1.z;
                        float s1 = w2.x - w1.x, s2 = w3.x - w1.x;
                        float t1 = w2.y - w1.y, t2 = w3.y - w1.y;
                        float denom = s1 * t2 - s2 * t1;
                        if (!(Mathf.Abs(denom) >= 1e-8f)) continue;
                        float r = 1f / denom;
                        var sdir = new Vector3((t2 * x1 - t1 * x2) * r, (t2 * y1 - t1 * y2) * r, (t2 * z1 - t1 * z2) * r);
                        var tdir = new Vector3((s1 * x2 - s2 * x1) * r, (s1 * y2 - s2 * y1) * r, (s1 * z2 - s2 * z1) * r);
                        tan1[i1] += sdir; tan1[i2] += sdir; tan1[i3] += sdir;
                        tan2[i1] += tdir; tan2[i2] += tdir; tan2[i3] += tdir;
                    }
                }
            }

            var tangents = new Vector4[vertCount];
            for (int i = 0; i < vertCount; i++)
            {
                Vector3 n = norms[i];
                Vector3 t = tan1[i];
                Vector3 ortho = t - n * Vector3.Dot(n, t);
                if (!(ortho.sqrMagnitude >= 1e-10f))
                {
                    ortho = Mathf.Abs(n.y) < 0.99f ? Vector3.Cross(Vector3.up, n) : Vector3.Cross(Vector3.right, n);
                    if (!(ortho.sqrMagnitude >= 1e-10f))
                        ortho = Vector3.right;
                }
                ortho.Normalize();
                float w = Vector3.Dot(Vector3.Cross(n, t), tan2[i]) < 0f ? -1f : 1f;
                tangents[i] = new Vector4(ortho.x, ortho.y, ortho.z, w);
            }
            mesh.tangents = tangents;
        }

        public static uint GetIndexCount(Mesh mesh)
        {
            if (mesh == null) return 0u;
            uint total = 0u;
            for (int s = 0; s < mesh.subMeshCount; s++)
                total += mesh.GetIndexCount(s);
            return total;
        }

        public static uint GetPrimitiveCount(Mesh mesh)
        {
            if (mesh == null) return 0u;
            uint total = 0u;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                uint c = mesh.GetIndexCount(s);
                switch (mesh.GetTopology(s))
                {
                    case MeshTopology.Triangles: total += c / 3u; break;
                    case MeshTopology.Quads: total += c / 4u; break;
                    case MeshTopology.Lines: total += c / 2u; break;
                    case MeshTopology.LineStrip: total += c > 0 ? c - 1u : 0u; break;
                    case MeshTopology.Points: total += c; break;
                }
            }
            return total;
        }

        public static string Print(Mesh mesh)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            var sb = new StringBuilder();
            sb.AppendLine($"Mesh '{mesh.name}': vertices={mesh.vertexCount}, subMeshes={mesh.subMeshCount}, bounds={mesh.bounds}");
            return sb.ToString();
        }
    }
}
