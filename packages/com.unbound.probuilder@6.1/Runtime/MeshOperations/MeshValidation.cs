using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder.MeshOperations
{
    public static class MeshValidation
    {
        private const float k_DegenerateAreaEpsilon = 1e-6f;

        public static bool ContainsDegenerateTriangles(this ProBuilderMesh mesh)
        {
            if (mesh == null || mesh.facesInternal == null) return false;
            return ContainsDegenerateTriangles(mesh, mesh.facesInternal);
        }

        public static bool ContainsDegenerateTriangles(this ProBuilderMesh mesh, IList<Face> faces)
        {
            if (mesh == null || faces == null) return false;
            for (int i = 0; i < faces.Count; i++)
            {
                if (ContainsDegenerateTriangles(mesh, faces[i]))
                    return true;
            }
            return false;
        }

        public static bool ContainsDegenerateTriangles(this ProBuilderMesh mesh, Face face)
        {
            if (mesh == null || face == null) return false;
            var pos = mesh.positionsInternal;
            var idx = face.indexesInternal;
            if (pos == null || idx == null) return false;
            int vc = pos.Length;

            for (int i = 0; i + 2 < idx.Length; i += 3)
            {
                int a = idx[i], b = idx[i + 1], c = idx[i + 2];
                if (a == b || b == c || c == a) return true;
                if ((uint)a >= (uint)vc || (uint)b >= (uint)vc || (uint)c >= (uint)vc) return true;
                Vector3 pa = pos[a], pb = pos[b], pc = pos[c];
                if (IsNaNOrInf(pa) || IsNaNOrInf(pb) || IsNaNOrInf(pc)) return true;
                if (Math.TriangleArea(pa, pb, pc) <= k_DegenerateAreaEpsilon)
                    return true;
            }
            return false;
        }

        private static bool IsNaNOrInf(Vector3 v) =>
            float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
            float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z);

        public static bool ContainsNonContiguousTriangles(this ProBuilderMesh mesh, Face face)
        {
            if (mesh == null || face == null || face.indexesInternal == null || face.indexesInternal.Length <= 3)
                return false;
            var groups = CollectContiguousTriangleGroups(face.indexesInternal);
            return groups.Count > 1;
        }

        public static List<Face> EnsureFacesAreComposedOfContiguousTriangles(this ProBuilderMesh mesh, IEnumerable<Face> faces)
        {
            var result = new List<Face>();
            if (mesh == null || faces == null) return result;
            var allFaces = new List<Face>(mesh.facesInternal);
            bool modified = false;

            foreach (var face in faces)
            {
                if (face == null || face.indexesInternal == null || face.indexesInternal.Length <= 3)
                    continue;
                var groups = CollectContiguousTriangleGroups(face.indexesInternal);
                if (groups.Count <= 1) continue;

                face.SetIndexes(groups[0]);
                for (int g = 1; g < groups.Count; g++)
                {
                    var nf = new Face(face);
                    nf.SetIndexes(groups[g]);
                    allFaces.Add(nf);
                    result.Add(nf);
                }
                modified = true;
            }

            if (modified)
                mesh.facesInternal = allFaces.ToArray();
            return result;
        }

        private static List<List<int>> CollectContiguousTriangleGroups(int[] idx)
        {
            int triCount = idx.Length / 3;
            var visited = new bool[triCount];
            var groups = new List<List<int>>();
            var queue = new Queue<int>();

            for (int t = 0; t < triCount; t++)
            {
                if (visited[t]) continue;
                var group = new List<int>();
                visited[t] = true;
                queue.Enqueue(t);
                while (queue.Count > 0)
                {
                    int cur = queue.Dequeue();
                    int a = idx[cur * 3], b = idx[cur * 3 + 1], c = idx[cur * 3 + 2];
                    group.Add(a); group.Add(b); group.Add(c);

                    for (int n = 0; n < triCount; n++)
                    {
                        if (visited[n]) continue;
                        int na = idx[n * 3], nb = idx[n * 3 + 1], nc = idx[n * 3 + 2];
                        int shared = 0;
                        if (na == a || na == b || na == c) shared++;
                        if (nb == a || nb == b || nb == c) shared++;
                        if (nc == a || nc == b || nc == c) shared++;
                        if (shared >= 2)
                        {
                            visited[n] = true;
                            queue.Enqueue(n);
                        }
                    }
                }
                groups.Add(group);
            }
            return groups;
        }

        public static bool RemoveDegenerateTriangles(ProBuilderMesh mesh, List<int> removed = null)
        {
            return RemoveDegenerateTriangles(mesh, removed, out _);
        }

        internal static bool RemoveDegenerateTriangles(ProBuilderMesh mesh, List<int> removed, out int[] remap)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            remap = null;
            var pos = mesh.positionsInternal;
            var faces = mesh.facesInternal;
            if (pos == null || faces == null) return false;

            bool anyRemoved = false;
            var keptFaces = new List<Face>(faces.Length);
            var keptIdx = new List<int>();

            for (int f = 0; f < faces.Length; f++)
            {
                var face = faces[f];
                var idx = face.indexesInternal;
                keptIdx.Clear();
                bool faceChanged = false;
                for (int i = 0; i + 2 < idx.Length; i += 3)
                {
                    int a = idx[i], b = idx[i + 1], c = idx[i + 2];
                    if (a == b || b == c || c == a ||
                        (uint)a >= (uint)pos.Length || (uint)b >= (uint)pos.Length || (uint)c >= (uint)pos.Length ||
                        IsNaNOrInf(pos[a]) || IsNaNOrInf(pos[b]) || IsNaNOrInf(pos[c]) ||
                        !(Math.TriangleArea(pos[a], pos[b], pos[c]) > k_DegenerateAreaEpsilon))
                    {
                        faceChanged = true;
                        anyRemoved = true;
                    }
                    else
                    {
                        keptIdx.Add(a); keptIdx.Add(b); keptIdx.Add(c);
                    }
                }
                if (keptIdx.Count >= 3)
                {
                    if (faceChanged) face.SetIndexes(keptIdx);
                    keptFaces.Add(face);
                }
                else
                {
                    anyRemoved = true;
                }
            }

            if (anyRemoved)
            {
                mesh.facesInternal = keptFaces.ToArray();
                RemoveUnusedVertices(mesh, removed, out remap);
            }
            return anyRemoved;
        }

        public static bool RemoveUnusedVertices(ProBuilderMesh mesh, List<int> removed = null)
        {
            return RemoveUnusedVertices(mesh, removed, out _);
        }

        internal static bool RemoveUnusedVertices(ProBuilderMesh mesh, List<int> removed, out int[] remap)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            int vc = mesh.vertexCount;
            if (vc == 0)
            {
                remap = Array.Empty<int>();
                return false;
            }

            var used = new bool[vc];
            var faces = mesh.facesInternal;
            for (int f = 0; f < faces.Length; f++)
            {
                var idx = faces[f].indexesInternal;
                for (int i = 0; i < idx.Length; i++)
                {
                    int v = idx[i];
                    if ((uint)v < (uint)vc) used[v] = true;
                }
            }

            int newCount = 0;
            remap = new int[vc];
            var removedLocal = removed ?? new List<int>();
            removedLocal.Clear();

            for (int i = 0; i < vc; i++)
            {
                if (used[i])
                    remap[i] = newCount++;
                else
                {
                    remap[i] = -1;
                    removedLocal.Add(i);
                }
            }

            if (newCount == vc)
                return false;

            var oldPos = mesh.positionsInternal;
            var newPos = new Vector3[newCount];
            var oldUv0 = mesh.texturesInternal;
            var newUv0 = oldUv0 != null && oldUv0.Length == vc ? new Vector2[newCount] : null;
            var oldCol = mesh.colorsInternal;
            var newCol = oldCol != null && oldCol.Length == vc ? new Color[newCount] : null;
            var oldNorm = mesh.normalsInternal;
            var newNorm = oldNorm != null && oldNorm.Length == vc ? new Vector3[newCount] : null;
            var oldTan = mesh.tangentsInternal;
            var newTan = oldTan != null && oldTan.Length == vc ? new Vector4[newCount] : null;
            var oldUv2 = mesh.textures2Internal;
            var newUv2 = oldUv2 != null && oldUv2.Count == vc ? new List<Vector4>(newCount) : null;
            var oldUv3 = mesh.textures3Internal;
            var newUv3 = oldUv3 != null && oldUv3.Count == vc ? new List<Vector4>(newCount) : null;

            for (int i = 0; i < vc; i++)
            {
                int dst = remap[i];
                if (dst < 0) continue;
                newPos[dst] = oldPos[i];
                if (newUv0 != null) newUv0[dst] = oldUv0[i];
                if (newCol != null) newCol[dst] = oldCol[i];
                if (newNorm != null) newNorm[dst] = oldNorm[i];
                if (newTan != null) newTan[dst] = oldTan[i];
                if (newUv2 != null) newUv2.Add(oldUv2[i]);
                if (newUv3 != null) newUv3.Add(oldUv3[i]);
            }

            for (int f = 0; f < faces.Length; f++)
            {
                var idx = faces[f].indexesInternal;
                var nIdx = new int[idx.Length];
                for (int i = 0; i < idx.Length; i++)
                    nIdx[i] = remap[idx[i]];
                faces[f].indexesInternal = nIdx;
            }

            var oldShared = mesh.sharedVerticesInternal;
            var newShared = new List<SharedVertex>(oldShared.Length);
            var groupBuf = new List<int>(8);
            for (int g = 0; g < oldShared.Length; g++)
            {
                var arr = oldShared[g].arrayInternal;
                if (arr == null) continue;
                groupBuf.Clear();
                for (int i = 0; i < arr.Length; i++)
                {
                    int oldIdx = arr[i];
                    if ((uint)oldIdx < (uint)vc && remap[oldIdx] >= 0)
                        groupBuf.Add(remap[oldIdx]);
                }
                if (groupBuf.Count > 0)
                    newShared.Add(new SharedVertex(groupBuf.ToArray(), takeOwnership: true));
            }

            mesh.positionsInternal = newPos;
            mesh.texturesInternal = newUv0;
            mesh.colorsInternal = newCol;
            mesh.normalsInternal = newNorm;
            mesh.tangentsInternal = newTan;
            mesh.textures2Internal = newUv2;
            mesh.textures3Internal = newUv3;
            mesh.sharedVerticesInternal = newShared.ToArray();
            mesh.InvalidateAllCaches();
            return true;
        }
    }
}
