using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.ProBuilder.KdTree;
using UnityEngine.ProBuilder.KdTree.Math;

namespace UnityEngine.ProBuilder.MeshOperations
{
    public static class MergeElements
    {
        public static List<Face> MergePairs(ProBuilderMesh target, IEnumerable<SimpleTuple<Face, Face>> pairs, bool collapseCoincidentVertices = true)
        {
            var result = new List<Face>();
            if (target == null || pairs == null) return result;

            var removeSet = new HashSet<Face>();
            var allFaces = new List<Face>(target.facesInternal);

            foreach (var pair in pairs)
            {
                if (pair.item1 == null || pair.item2 == null || pair.item1 == pair.item2) continue;
                if (removeSet.Contains(pair.item1) || removeSet.Contains(pair.item2)) continue;

                var idx = new int[pair.item1.indexesInternal.Length + pair.item2.indexesInternal.Length];
                Array.Copy(pair.item1.indexesInternal, 0, idx, 0, pair.item1.indexesInternal.Length);
                Array.Copy(pair.item2.indexesInternal, 0, idx, pair.item1.indexesInternal.Length, pair.item2.indexesInternal.Length);

                var merged = new Face(pair.item1);
                merged.SetIndexes(idx);
                removeSet.Add(pair.item1);
                removeSet.Add(pair.item2);
                allFaces.Add(merged);
                result.Add(merged);
            }

            if (removeSet.Count > 0)
            {
                var kept = new List<Face>(allFaces.Count);
                for (int i = 0; i < allFaces.Count; i++)
                    if (!removeSet.Contains(allFaces[i])) kept.Add(allFaces[i]);
                target.facesInternal = kept.ToArray();
                if (collapseCoincidentVertices)
                    CollapseCoincidentFaceVertices(target, result);
            }
            return result;
        }

        public static Face Merge(ProBuilderMesh target, IEnumerable<Face> faces)
        {
            if (target == null || faces == null) return null;
            var list = new List<Face>(faces);
            if (list.Count == 0) return null;
            if (list.Count == 1) return list[0];

            var allIdx = new List<int>();
            var removeSet = new HashSet<Face>();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && removeSet.Add(list[i]))
                    allIdx.AddRange(list[i].indexesInternal);
            }

            var merged = new Face(list[0]);
            merged.SetIndexes(allIdx);

            var kept = new List<Face>(target.faceCount);
            var existing = target.facesInternal;
            for (int i = 0; i < existing.Length; i++)
            {
                if (!removeSet.Contains(existing[i]))
                    kept.Add(existing[i]);
            }
            kept.Add(merged);
            target.facesInternal = kept.ToArray();
            CollapseCoincidentFaceVertices(target, new[] { merged });
            return merged;
        }

        private static void CollapseCoincidentFaceVertices(ProBuilderMesh mesh, IEnumerable<Face> faces)
        {
            var lookup = mesh.sharedVertexLookup;
            foreach (var face in faces)
            {
                var idx = face.indexesInternal;
                var canonical = new Dictionary<int, int>();
                var newIdx = new int[idx.Length];
                for (int i = 0; i < idx.Length; i++)
                {
                    int v = idx[i];
                    int c = lookup.TryGetValue(v, out int cv) ? cv : v;
                    if (!canonical.TryGetValue(c, out int first))
                    {
                        first = v;
                        canonical[c] = first;
                    }
                    newIdx[i] = first;
                }
                face.SetIndexes(newIdx);
            }
            MeshValidation.RemoveUnusedVertices(mesh);
        }
    }

    public static class CombineMeshes
    {
        public static List<ProBuilderMesh> Combine(IEnumerable<ProBuilderMesh> meshes)
        {
            return Combine(meshes, null);
        }

        public static List<ProBuilderMesh> Combine(IEnumerable<ProBuilderMesh> meshes, ProBuilderMesh meshTarget)
        {
            var result = new List<ProBuilderMesh>();
            if (meshes == null) return result;

            var srcList = new List<ProBuilderMesh>();
            foreach (var m in meshes)
            {
                if (m != null && m.vertexCount > 0 && m.faceCount > 0)
                    srcList.Add(m);
            }
            if (srcList.Count == 0) return result;

            var target = meshTarget != null ? meshTarget : ProBuilderMesh.Create();
            if (meshTarget == null)
                target.gameObject.name = srcList[0].gameObject.name + "_Combined";

            var posList = new List<Vector3>();
            var uvList = new List<Vector2>();
            var colList = new List<Color>();
            var faceList = new List<Face>();
            var materials = new List<Material>();
            var matIndexMap = new Dictionary<Material, int>();
            bool anyColor = false;

            for (int i = 0; i < srcList.Count; i++)
                if (srcList[i].colorsInternal != null && srcList[i].colorsInternal.Length == srcList[i].vertexCount)
                    anyColor = true;

            Matrix4x4 worldToTarget = target.transform.worldToLocalMatrix;

            for (int m = 0; m < srcList.Count; m++)
            {
                var src = srcList[m];
                var srcPos = src.positionsInternal;
                var srcUv = src.texturesInternal;
                var srcCol = src.colorsInternal;
                var srcFaces = src.facesInternal;
                var srcMr = src.GetComponent<MeshRenderer>();
                var srcMats = srcMr != null ? srcMr.sharedMaterials : null;

                Matrix4x4 mat = worldToTarget * src.transform.localToWorldMatrix;
                int vOffset = posList.Count;

                for (int i = 0; i < srcPos.Length; i++)
                {
                    posList.Add(mat.MultiplyPoint3x4(srcPos[i]));
                    uvList.Add(srcUv != null && i < srcUv.Length ? srcUv[i] : Vector2.zero);
                    if (anyColor)
                        colList.Add(srcCol != null && i < srcCol.Length ? srcCol[i] : Color.white);
                }

                for (int f = 0; f < srcFaces.Length; f++)
                {
                    var nf = new Face(srcFaces[f]);
                    nf.ShiftIndexes(vOffset);

                    Material faceMat = null;
                    if (srcMats != null && srcMats.Length > 0)
                        faceMat = srcMats[Math.Clamp(srcFaces[f].submeshIndex, 0, srcMats.Length - 1)];
                    if (faceMat == null)
                        faceMat = BuiltinMaterials.defaultMaterial;

                    if (!matIndexMap.TryGetValue(faceMat, out int subIdx))
                    {
                        subIdx = materials.Count;
                        materials.Add(faceMat);
                        matIndexMap[faceMat] = subIdx;
                    }
                    nf.submeshIndex = subIdx;
                    faceList.Add(nf);
                }
            }

            var posArr = posList.ToArray();
            target.positionsInternal = posArr;
            target.texturesInternal = uvList.ToArray();
            target.colorsInternal = anyColor ? colList.ToArray() : null;
            target.facesInternal = faceList.ToArray();
            target.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(posArr);

            if (target.renderer != null && materials.Count > 0)
                target.renderer.sharedMaterials = materials.ToArray();

            target.InvalidateAllCaches();
            target.ToMesh();
            target.Refresh();
            result.Add(target);
            return result;
        }
    }

    public static class MeshTransform
    {
        public static void CenterPivot(this ProBuilderMesh mesh, int[] indexes)
        {
            if (mesh == null || mesh.vertexCount == 0) return;
            Vector3 localCenter = Math.Average(mesh.positionsInternal, indexes);
            Vector3 worldCenter = mesh.transform.TransformPoint(localCenter);
            SetPivot(mesh, worldCenter);
        }

        public static void SetPivot(this ProBuilderMesh mesh, Vector3 worldPosition)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            Vector3 localOffset = mesh.transform.InverseTransformPoint(worldPosition);
            var pos = mesh.positionsInternal;
            for (int i = 0; i < pos.Length; i++)
                pos[i] -= localOffset;
            mesh.transform.position = worldPosition;
            mesh.ToMesh();
            mesh.Refresh(RefreshMask.Bounds | RefreshMask.Collisions);
        }

        public static void FreezeScaleTransform(this ProBuilderMesh mesh)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            Vector3 scale = mesh.transform.localScale;
            var pos = mesh.positionsInternal;
            for (int i = 0; i < pos.Length; i++)
                pos[i] = Vector3.Scale(pos[i], scale);

            // If odd number of negative scale axes, reverse face windings to preserve outward normals
            if (scale.x * scale.y * scale.z < 0f)
            {
                var faces = mesh.facesInternal;
                for (int i = 0; i < faces.Length; i++)
                    faces[i].Reverse();
            }

            mesh.transform.localScale = Vector3.one;
        }
    }

    public static class VertexEditing
    {
        private readonly struct WeldCellKey : IEquatable<WeldCellKey>
        {
            public readonly long x, y, z;
            public WeldCellKey(long x, long y, long z) { this.x = x; this.y = y; this.z = z; }
            public bool Equals(WeldCellKey other) => x == other.x && y == other.y && z == other.z;
            public override bool Equals(object obj) => obj is WeldCellKey other && Equals(other);
            public override int GetHashCode()
            {
                unchecked
                {
                    long h = x * 73856093L ^ y * 19349663L ^ z * 83492791L;
                    return (int)(h ^ (h >> 32));
                }
            }
        }

        public static int MergeVertices(this ProBuilderMesh mesh, int[] indexes, bool collapseToFirst = false)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (indexes == null || indexes.Length == 0) return -1;

            var pos = mesh.positionsInternal;
            Vector3 target = collapseToFirst ? pos[indexes[0]] : Math.Average(pos, indexes);

            var coincident = mesh.GetCoincidentVertices(indexes);
            for (int i = 0; i < coincident.Count; i++)
                pos[coincident[i]] = target;

            mesh.SetVerticesCoincident(coincident);
            MeshValidation.RemoveDegenerateTriangles(mesh, null, out int[] remap);

            if (remap == null)
                return (uint)indexes[0] < (uint)mesh.vertexCount ? indexes[0] : -1;

            for (int i = 0; i < indexes.Length; i++)
            {
                int idx = indexes[i];
                if ((uint)idx < (uint)remap.Length && remap[idx] >= 0)
                    return remap[idx];
            }
            for (int i = 0; i < coincident.Count; i++)
            {
                int idx = coincident[i];
                if ((uint)idx < (uint)remap.Length && remap[idx] >= 0)
                    return remap[idx];
            }
            return -1;
        }

        public static void SplitVertices(this ProBuilderMesh mesh, Edge edge)
        {
            SplitVertices(mesh, new[] { edge.a, edge.b });
        }

        public static void SplitVertices(this ProBuilderMesh mesh, IEnumerable<int> vertices)
        {
            if (mesh == null || vertices == null) return;
            var toSplit = new HashSet<int>(vertices);
            var shared = mesh.sharedVerticesInternal;
            var next = new List<SharedVertex>(shared.Length + toSplit.Count);

            for (int g = 0; g < shared.Length; g++)
            {
                var arr = shared[g].arrayInternal;
                bool touches = false;
                for (int i = 0; i < arr.Length; i++)
                {
                    if (toSplit.Contains(arr[i])) { touches = true; break; }
                }
                if (!touches)
                {
                    next.Add(shared[g]);
                }
                else
                {
                    for (int i = 0; i < arr.Length; i++)
                        next.Add(new SharedVertex(new[] { arr[i] }, true));
                }
            }
            mesh.sharedVerticesInternal = next.ToArray();
        }

        public static int[] WeldVertices(this ProBuilderMesh mesh, IEnumerable<int> indexes, float neighborRadius)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (indexes == null) return Array.Empty<int>();

            var pos = mesh.positionsInternal;
            var targetIndices = new List<int>(indexes);
            if (targetIndices.Count < 2) return targetIndices.ToArray();

            if (float.IsNaN(neighborRadius)) return Array.Empty<int>();
            float radius = Mathf.Max(1e-5f, neighborRadius);
            double invRadius = 1.0 / radius;
            float radiusSq = radius * radius;

            // Collect deduplicated finite target vertices; never weld NaN/Infinity vertices into valid groups.
            var finiteTargets = new List<int>(targetIndices.Count);
            var seenTargets = new HashSet<int>();
            for (int i = 0; i < targetIndices.Count; i++)
            {
                int vi = targetIndices[i];
                if ((uint)vi >= (uint)pos.Length || !seenTargets.Add(vi)) continue;
                Vector3 p = pos[vi];
                if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) ||
                    float.IsInfinity(p.x) || float.IsInfinity(p.y) || float.IsInfinity(p.z))
                    continue;
                finiteTargets.Add(vi);
            }

            if (finiteTargets.Count < 2)
                return Array.Empty<int>();

            // Rebase coordinates around the first finite target vertex so translated meshes at large
            // world coordinates still fit within safe spatial-hash cell indices.
            Vector3 origin = pos[finiteTargets[0]];
            double ox = origin.x, oy = origin.y, oz = origin.z;
            bool useSpatialGrid = true;
            for (int i = 0; i < finiteTargets.Count; i++)
            {
                Vector3 p = pos[finiteTargets[i]];
                if (System.Math.Abs((p.x - ox) * invRadius) > 1e15 ||
                    System.Math.Abs((p.y - oy) * invRadius) > 1e15 ||
                    System.Math.Abs((p.z - oz) * invRadius) > 1e15)
                {
                    useSpatialGrid = false;
                    break;
                }
            }

            var weldedGroups = new List<List<int>>();

            if (useSpatialGrid)
            {
                // Strict O(N) 3D spatial hash grid clustering (cell size = radius, 27-neighbor lookup).
                var grid = new Dictionary<WeldCellKey, List<int>>(finiteTargets.Count);
                for (int i = 0; i < finiteTargets.Count; i++)
                {
                    int vi = finiteTargets[i];
                    Vector3 p = pos[vi];
                    var key = new WeldCellKey(
                        (long)System.Math.Floor((p.x - ox) * invRadius),
                        (long)System.Math.Floor((p.y - oy) * invRadius),
                        (long)System.Math.Floor((p.z - oz) * invRadius));
                    if (!grid.TryGetValue(key, out var bucket))
                    {
                        bucket = new List<int>(4);
                        grid[key] = bucket;
                    }
                    bucket.Add(vi);
                }

                var visited = new HashSet<int>();
                for (int i = 0; i < finiteTargets.Count; i++)
                {
                    int vi = finiteTargets[i];
                    if (!visited.Add(vi)) continue;

                    Vector3 p = pos[vi];
                    long cx = (long)System.Math.Floor((p.x - ox) * invRadius);
                    long cy = (long)System.Math.Floor((p.y - oy) * invRadius);
                    long cz = (long)System.Math.Floor((p.z - oz) * invRadius);

                    var group = new List<int> { vi };
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dz = -1; dz <= 1; dz++)
                            {
                                if (!grid.TryGetValue(new WeldCellKey(cx + dx, cy + dy, cz + dz), out var bucket))
                                    continue;
                                for (int b = 0; b < bucket.Count; b++)
                                {
                                    int cand = bucket[b];
                                    if (visited.Contains(cand)) continue;
                                    if ((pos[cand] - p).sqrMagnitude <= radiusSq)
                                    {
                                        visited.Add(cand);
                                        group.Add(cand);
                                    }
                                }
                            }
                        }
                    }

                    if (group.Count > 1)
                        weldedGroups.Add(group);
                }
            }
            else
            {
                // Bulk O(N log N) balanced median-split KD-tree fallback for extreme local coordinate spans.
                var items = new List<(float[] point, int value)>(finiteTargets.Count);
                for (int i = 0; i < finiteTargets.Count; i++)
                {
                    int vi = finiteTargets[i];
                    Vector3 p = pos[vi];
                    items.Add((new[] { p.x, p.y, p.z }, vi));
                }
                var tree = new KdTree<float, int>(3, new FloatMath(), AddDuplicateBehavior.List);
                tree.BuildFromPoints(items);

                var visited = new HashSet<int>();
                var query = new float[3];
                var searchBuf = new List<KdTreeNode<float, int>>(16);

                for (int i = 0; i < finiteTargets.Count; i++)
                {
                    int vi = finiteTargets[i];
                    if (!visited.Add(vi)) continue;

                    Vector3 p = pos[vi];
                    query[0] = p.x; query[1] = p.y; query[2] = p.z;
                    tree.RadialSearchNonAlloc(query, radius, searchBuf);

                    var group = new List<int> { vi };
                    for (int k = 0; k < searchBuf.Count; k++)
                    {
                        var node = searchBuf[k];
                        if (visited.Add(node.Value)) group.Add(node.Value);
                        if (node.Duplicates != null)
                        {
                            for (int d = 0; d < node.Duplicates.Count; d++)
                                if (visited.Add(node.Duplicates[d])) group.Add(node.Duplicates[d]);
                        }
                    }
                    if (group.Count > 1)
                        weldedGroups.Add(group);
                }
            }

            for (int g = 0; g < weldedGroups.Count; g++)
            {
                var grp = weldedGroups[g];
                Vector3 avg = Math.Average(pos, grp);
                for (int i = 0; i < grp.Count; i++)
                    pos[grp[i]] = avg;
            }

            mesh.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(pos);
            MeshValidation.RemoveDegenerateTriangles(mesh, null, out int[] remap);

            var result = new List<int>(weldedGroups.Count);
            int finalVertCount = mesh.vertexCount;
            for (int g = 0; g < weldedGroups.Count; g++)
            {
                var grp = weldedGroups[g];
                if (remap == null)
                {
                    if ((uint)grp[0] < (uint)finalVertCount)
                        result.Add(grp[0]);
                }
                else
                {
                    for (int i = 0; i < grp.Count; i++)
                    {
                        int oldIdx = grp[i];
                        if ((uint)oldIdx < (uint)remap.Length && remap[oldIdx] >= 0)
                        {
                            result.Add(remap[oldIdx]);
                            break;
                        }
                    }
                }
            }
            return result.ToArray();
        }
    }

    [Serializable]
    public sealed class MeshImportSettings
    {
        [SerializeField] private bool m_Quads = true;
        [SerializeField] private bool m_Smoothing = true;
        [SerializeField] private float m_SmoothingThreshold = 1f;

        public bool quads { get => m_Quads; set => m_Quads = value; }
        public bool smoothing { get => m_Smoothing; set => m_Smoothing = value; }
        public float smoothingAngle { get => m_SmoothingThreshold; set => m_SmoothingThreshold = value; }

        public MeshImportSettings() { }

        public override string ToString() => $"quads: {m_Quads}\nsmoothing: {m_Smoothing}\nthreshold: {m_SmoothingThreshold}";
    }

    public sealed class MeshImporter
    {
        private readonly Mesh m_SourceMesh;
        private readonly Material[] m_SourceMaterials;
        private ProBuilderMesh m_Destination;

        public MeshImporter(GameObject gameObject)
        {
            if (gameObject == null) throw new ArgumentNullException(nameof(gameObject));
            var mf = gameObject.GetComponent<MeshFilter>();
            var mr = gameObject.GetComponent<MeshRenderer>();
            m_SourceMesh = mf != null ? mf.sharedMesh : null;
            m_SourceMaterials = mr != null ? mr.sharedMaterials : null;
            m_Destination = gameObject.GetComponent<ProBuilderMesh>() ?? gameObject.AddComponent<ProBuilderMesh>();
        }

        public MeshImporter(Mesh sourceMesh, Material[] sourceMaterials, ProBuilderMesh destination)
        {
            m_SourceMesh = sourceMesh ?? throw new ArgumentNullException(nameof(sourceMesh));
            m_SourceMaterials = sourceMaterials;
            m_Destination = destination ?? throw new ArgumentNullException(nameof(destination));
        }

        public MeshImporter(ProBuilderMesh destination)
        {
            m_Destination = destination ?? throw new ArgumentNullException(nameof(destination));
            var mf = destination.GetComponent<MeshFilter>();
            var mr = destination.GetComponent<MeshRenderer>();
            m_SourceMesh = mf != null ? mf.sharedMesh : null;
            m_SourceMaterials = mr != null ? mr.sharedMaterials : null;
        }

        public bool Import(GameObject go, MeshImportSettings importSettings = null)
        {
            if (go == null) return false;
            var mf = go.GetComponent<MeshFilter>();
            var mr = go.GetComponent<MeshRenderer>();
            if (mf == null || mf.sharedMesh == null) return false;
            ImportMesh(mf.sharedMesh, mr != null ? mr.sharedMaterials : null, m_Destination ?? go.GetComponent<ProBuilderMesh>() ?? go.AddComponent<ProBuilderMesh>(), importSettings);
            return true;
        }

        public void Import(MeshImportSettings importSettings = null)
        {
            if (m_SourceMesh == null || m_Destination == null) return;
            ImportMesh(m_SourceMesh, m_SourceMaterials, m_Destination, importSettings);
        }

        private static void ImportMesh(Mesh sourceMesh, Material[] sourceMaterials, ProBuilderMesh dst, MeshImportSettings settings)
        {
            settings = settings ?? new MeshImportSettings();
            var srcVerts = sourceMesh.GetVertices();
            var outVerts = new List<Vertex>();
            var faces = new List<Face>();

            for (int s = 0; s < sourceMesh.subMeshCount; s++)
            {
                var topo = sourceMesh.GetTopology(s);
                var indices = sourceMesh.GetIndices(s);
                if (topo == MeshTopology.Triangles)
                {
                    for (int i = 0; i + 2 < indices.Length; i += 3)
                    {
                        int b = outVerts.Count;
                        outVerts.Add(new Vertex(srcVerts[indices[i]]));
                        outVerts.Add(new Vertex(srcVerts[indices[i + 1]]));
                        outVerts.Add(new Vertex(srcVerts[indices[i + 2]]));
                        faces.Add(new Face(new[] { b, b + 1, b + 2 }) { submeshIndex = s, manualUV = true });
                    }
                }
                else if (topo == MeshTopology.Quads)
                {
                    for (int i = 0; i + 3 < indices.Length; i += 4)
                    {
                        int b = outVerts.Count;
                        outVerts.Add(new Vertex(srcVerts[indices[i]]));
                        outVerts.Add(new Vertex(srcVerts[indices[i + 1]]));
                        outVerts.Add(new Vertex(srcVerts[indices[i + 2]]));
                        outVerts.Add(new Vertex(srcVerts[indices[i + 3]]));
                        faces.Add(new Face(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }) { submeshIndex = s, manualUV = true });
                    }
                }
            }

            dst.Clear();
            dst.SetVertices(outVerts);
            dst.facesInternal = faces.ToArray();
            dst.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(dst.positionsInternal);

            if (sourceMaterials != null && sourceMaterials.Length > 0 && dst.renderer != null)
                dst.renderer.sharedMaterials = (Material[])sourceMaterials.Clone();

            if (settings.quads)
                dst.ToQuads(dst.facesInternal, settings.smoothing);

            if (settings.smoothing)
                Smoothing.ApplySmoothingGroups(dst, dst.facesInternal, settings.smoothingAngle);

            dst.InvalidateAllCaches();
        }
    }
}
