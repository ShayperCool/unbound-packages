using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder.MeshOperations
{
    public static class ExtrudeElements
    {
        public static Face[] Extrude(this ProBuilderMesh mesh, IEnumerable<Face> faces, ExtrudeMethod method, float distance)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (faces == null) return null;

            var faceList = new List<Face>();
            var faceSet = new HashSet<Face>();
            foreach (var f in faces)
            {
                if (f != null && faceSet.Add(f))
                    faceList.Add(f);
            }
            if (faceList.Count == 0) return null;

            var posList = new List<Vector3>(mesh.positionsInternal);
            var uvList = mesh.texturesInternal != null && mesh.texturesInternal.Length == posList.Count
                ? new List<Vector2>(mesh.texturesInternal)
                : new List<Vector2>(new Vector2[posList.Count]);
            var colList = mesh.colorsInternal != null && mesh.colorsInternal.Length == posList.Count
                ? new List<Color>(mesh.colorsInternal)
                : null;
            var allFaces = new List<Face>(mesh.facesInternal);

            // Build mutable topological shared-vertex groups so we never overwrite unrelated split vertices
            // or re-weld zero-distance extrusions via position hashing.
            var sharedGroups = BuildMutableSharedGroups(mesh.sharedVerticesInternal, posList.Count, out var vertToGroup);

            // Detach raw vertex indices shared with unselected faces (or shared between selected faces
            // in IndividualFaces mode) so mutating extruded vertices never stretches adjacent faces.
            var unselectedVerts = new HashSet<int>();
            for (int f = 0; f < allFaces.Count; f++)
            {
                if (faceSet.Contains(allFaces[f])) continue;
                var dist = allFaces[f].distinctIndexesInternal;
                for (int i = 0; i < dist.Length; i++)
                    unselectedVerts.Add(dist[i]);
            }

            if (method == ExtrudeMethod.IndividualFaces)
            {
                var claimed = new HashSet<int>(unselectedVerts);
                for (int f = 0; f < faceList.Count; f++)
                {
                    var face = faceList[f];
                    var idx = face.indexesInternal;
                    Dictionary<int, int> localRemap = null;
                    for (int i = 0; i < idx.Length; i++)
                    {
                        int v = idx[i];
                        if (!claimed.Contains(v)) continue;
                        if (localRemap == null) localRemap = new Dictionary<int, int>();
                        if (!localRemap.TryGetValue(v, out int nv))
                        {
                            nv = DuplicateVertex(v, posList, uvList, colList, sharedGroups, vertToGroup);
                            localRemap[v] = nv;
                        }
                    }
                    if (localRemap != null)
                    {
                        var nextIdx = new int[idx.Length];
                        for (int i = 0; i < idx.Length; i++)
                            nextIdx[i] = localRemap.TryGetValue(idx[i], out int nv) ? nv : idx[i];
                        face.SetIndexes(nextIdx);
                    }
                    var newDist = face.distinctIndexesInternal;
                    for (int i = 0; i < newDist.Length; i++)
                        claimed.Add(newDist[i]);
                }
            }
            else if (unselectedVerts.Count > 0)
            {
                var sharedRemap = new Dictionary<int, int>();
                for (int f = 0; f < faceList.Count; f++)
                {
                    var face = faceList[f];
                    var idx = face.indexesInternal;
                    bool needsRemap = false;
                    for (int i = 0; i < idx.Length; i++)
                    {
                        if (unselectedVerts.Contains(idx[i])) { needsRemap = true; break; }
                    }
                    if (!needsRemap) continue;

                    var nextIdx = new int[idx.Length];
                    for (int i = 0; i < idx.Length; i++)
                    {
                        int v = idx[i];
                        if (unselectedVerts.Contains(v))
                        {
                            if (!sharedRemap.TryGetValue(v, out int nv))
                            {
                                nv = DuplicateVertex(v, posList, uvList, colList, sharedGroups, vertToGroup);
                                sharedRemap[v] = nv;
                            }
                            nextIdx[i] = nv;
                        }
                        else
                        {
                            nextIdx[i] = v;
                        }
                    }
                    face.SetIndexes(nextIdx);
                }
            }

            // Compute perimeter edges to extrude walls along
            var wallEdges = new List<(Face face, Edge edge)>();
            if (method == ExtrudeMethod.IndividualFaces)
            {
                for (int i = 0; i < faceList.Count; i++)
                {
                    var edges = WingedEdge.SortEdgesByAdjacency(faceList[i]);
                    for (int e = 0; e < edges.Count; e++)
                        wallEdges.Add((faceList[i], edges[e]));
                }
            }
            else
            {
                // Perimeter of the selected face group
                var commonEdgeCounts = new Dictionary<Edge, int>();
                var faceEdgePairs = new List<(Face face, Edge local, Edge common)>();
                for (int i = 0; i < faceList.Count; i++)
                {
                    var edges = WingedEdge.SortEdgesByAdjacency(faceList[i]);
                    for (int e = 0; e < edges.Count; e++)
                    {
                        var le = edges[e];
                        int ca = vertToGroup[le.a];
                        int cb = vertToGroup[le.b];
                        var ce = new Edge(ca, cb);
                        commonEdgeCounts[ce] = commonEdgeCounts.TryGetValue(ce, out int c) ? c + 1 : 1;
                        faceEdgePairs.Add((faceList[i], le, ce));
                    }
                }
                for (int i = 0; i < faceEdgePairs.Count; i++)
                {
                    if (commonEdgeCounts[faceEdgePairs[i].common] == 1)
                        wallEdges.Add((faceEdgePairs[i].face, faceEdgePairs[i].local));
                }
            }

            // Record original positions before translating extruded faces
            var origPos = new Vector3[posList.Count];
            posList.CopyTo(origPos);

            // Compute per-vertex displacement for selected faces
            if (method == ExtrudeMethod.IndividualFaces)
            {
                for (int i = 0; i < faceList.Count; i++)
                {
                    var f = faceList[i];
                    Vector3 n = ComputeFaceNormal(origPos, f);
                    var dist = f.distinctIndexesInternal;
                    for (int v = 0; v < dist.Length; v++)
                        posList[dist[v]] = origPos[dist[v]] + n * distance;
                }
            }
            else if (method == ExtrudeMethod.VertexNormal)
            {
                var commonNormals = new Dictionary<int, Vector3>();
                for (int i = 0; i < faceList.Count; i++)
                {
                    var f = faceList[i];
                    Vector3 n = ComputeFaceNormal(origPos, f);
                    var dist = f.distinctIndexesInternal;
                    for (int v = 0; v < dist.Length; v++)
                    {
                        int cv = vertToGroup[dist[v]];
                        commonNormals[cv] = commonNormals.TryGetValue(cv, out var acc) ? acc + n : n;
                    }
                }
                var movedVerts = new HashSet<int>();
                for (int i = 0; i < faceList.Count; i++)
                {
                    var dist = faceList[i].distinctIndexesInternal;
                    for (int v = 0; v < dist.Length; v++)
                    {
                        int vi = dist[v];
                        if (!movedVerts.Add(vi)) continue;
                        int cv = vertToGroup[vi];
                        Vector3 n = commonNormals[cv].sqrMagnitude > 1e-8f ? commonNormals[cv].normalized : Vector3.up;
                        posList[vi] = origPos[vi] + n * distance;
                    }
                }
            }
            else // ExtrudeMethod.FaceNormal: average normal of the selected face group
            {
                Vector3 groupNormal = Vector3.zero;
                for (int i = 0; i < faceList.Count; i++)
                    groupNormal += ComputeFaceNormal(origPos, faceList[i]);
                groupNormal = groupNormal.sqrMagnitude > 1e-8f ? groupNormal.normalized : Vector3.up;

                var movedVerts = new HashSet<int>();
                for (int i = 0; i < faceList.Count; i++)
                {
                    var dist = faceList[i].distinctIndexesInternal;
                    for (int v = 0; v < dist.Length; v++)
                    {
                        int vi = dist[v];
                        if (movedVerts.Add(vi))
                            posList[vi] = origPos[vi] + groupNormal * distance;
                    }
                }
            }

            // Prepare topological shared-vertex groups for extruded faces and wall vertices:
            // extruded vertices move into new top groups (separated from base/unselected groups even when distance == 0).
            var selectedVerts = new HashSet<int>();
            for (int i = 0; i < faceList.Count; i++)
            {
                var dist = faceList[i].distinctIndexesInternal;
                for (int v = 0; v < dist.Length; v++)
                    selectedVerts.Add(dist[v]);
            }

            Dictionary<(Face, int), int> indivTopGroups = null;
            Dictionary<int, int> groupTopMap = null;

            if (method == ExtrudeMethod.IndividualFaces)
            {
                indivTopGroups = new Dictionary<(Face, int), int>(selectedVerts.Count);
                for (int i = 0; i < faceList.Count; i++)
                {
                    var f = faceList[i];
                    var dist = f.distinctIndexesInternal;
                    for (int v = 0; v < dist.Length; v++)
                    {
                        int vi = dist[v];
                        int oldG = vertToGroup[vi];
                        sharedGroups[oldG].Remove(vi);
                        int topG = sharedGroups.Count;
                        sharedGroups.Add(new List<int>(4) { vi });
                        indivTopGroups[(f, vi)] = topG;
                    }
                }
            }
            else
            {
                var splitGroups = new HashSet<int>();
                for (int i = 0; i < wallEdges.Count; i++)
                {
                    splitGroups.Add(vertToGroup[wallEdges[i].edge.a]);
                    splitGroups.Add(vertToGroup[wallEdges[i].edge.b]);
                }
                foreach (int vi in selectedVerts)
                {
                    int g = vertToGroup[vi];
                    if (splitGroups.Contains(g)) continue;
                    var grp = sharedGroups[g];
                    for (int k = 0; k < grp.Count; k++)
                    {
                        if (!selectedVerts.Contains(grp[k]))
                        {
                            splitGroups.Add(g);
                            break;
                        }
                    }
                }

                groupTopMap = new Dictionary<int, int>(splitGroups.Count);
                foreach (int g in splitGroups)
                {
                    var oldList = sharedGroups[g];
                    var topList = new List<int>(4);
                    int write = 0;
                    for (int k = 0; k < oldList.Count; k++)
                    {
                        int member = oldList[k];
                        if (selectedVerts.Contains(member))
                            topList.Add(member);
                        else
                            oldList[write++] = member;
                    }
                    oldList.RemoveRange(write, oldList.Count - write);

                    int topG = sharedGroups.Count;
                    sharedGroups.Add(topList);
                    groupTopMap[g] = topG;
                }
            }

            // Build side wall quads bridging original perimeter positions -> extruded positions
            var newSideFaces = new List<Face>(wallEdges.Count);
            for (int i = 0; i < wallEdges.Count; i++)
            {
                var (parentFace, edge) = wallEdges[i];
                Vector3 a0 = origPos[edge.a];
                Vector3 b0 = origPos[edge.b];
                Vector3 a1 = posList[edge.a];
                Vector3 b1 = posList[edge.b];

                // CW outward quad is (a0, b0, b1, a1) for distance >= 0; flipped for distance < 0.
                int baseIdx = posList.Count;
                posList.Add(a0);
                posList.Add(b0);
                posList.Add(b1);
                posList.Add(a1);

                uvList.Add(uvList[edge.a]);
                uvList.Add(uvList[edge.b]);
                uvList.Add(uvList[edge.b]);
                uvList.Add(uvList[edge.a]);

                if (colList != null)
                {
                    colList.Add(colList[edge.a]);
                    colList.Add(colList[edge.b]);
                    colList.Add(colList[edge.b]);
                    colList.Add(colList[edge.a]);
                }

                int oldGA = vertToGroup[edge.a];
                int oldGB = vertToGroup[edge.b];
                int topGA = method == ExtrudeMethod.IndividualFaces ? indivTopGroups[(parentFace, edge.a)] : groupTopMap[oldGA];
                int topGB = method == ExtrudeMethod.IndividualFaces ? indivTopGroups[(parentFace, edge.b)] : groupTopMap[oldGB];

                sharedGroups[oldGA].Add(baseIdx);
                sharedGroups[oldGB].Add(baseIdx + 1);
                sharedGroups[topGB].Add(baseIdx + 2);
                sharedGroups[topGA].Add(baseIdx + 3);

                int[] quadIdx = distance >= 0f
                    ? new[] { baseIdx, baseIdx + 1, baseIdx + 2, baseIdx, baseIdx + 2, baseIdx + 3 }
                    : new[] { baseIdx, baseIdx + 2, baseIdx + 1, baseIdx, baseIdx + 3, baseIdx + 2 };

                var wallFace = new Face(quadIdx)
                {
                    submeshIndex = parentFace.submeshIndex,
                    smoothingGroup = 0,
                    uv = new AutoUnwrapSettings(parentFace.uv)
                };
                allFaces.Add(wallFace);
                newSideFaces.Add(wallFace);
            }

            mesh.positionsInternal = posList.ToArray();
            mesh.texturesInternal = uvList.ToArray();
            if (colList != null) mesh.colorsInternal = colList.ToArray();
            mesh.facesInternal = allFaces.ToArray();
            mesh.sharedVerticesInternal = PackSharedGroups(sharedGroups);
            mesh.InvalidateAllCaches();

            return newSideFaces.ToArray();
        }

        public static Edge[] Extrude(this ProBuilderMesh mesh, IEnumerable<Edge> edges, float distance, bool extrudeAsGroup, bool enableManifoldExtrude)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (edges == null) return null;

            var edgeList = new List<Edge>(edges);
            if (edgeList.Count == 0) return null;

            var lookup = mesh.sharedVertexLookup;
            var posList = new List<Vector3>(mesh.positionsInternal);
            var uvList = mesh.texturesInternal != null && mesh.texturesInternal.Length == posList.Count
                ? new List<Vector2>(mesh.texturesInternal)
                : new List<Vector2>(new Vector2[posList.Count]);
            var colList = mesh.colorsInternal != null && mesh.colorsInternal.Length == posList.Count
                ? new List<Color>(mesh.colorsInternal)
                : null;
            var allFaces = new List<Face>(mesh.facesInternal);

            var wings = WingedEdge.GetWingedEdges(mesh);
            // Pre-index wings in O(W) for O(1) edge lookup (preferring boundary wings where opposite == null).
            var localWingMap = new Dictionary<Edge, WingedEdge>(wings.Count);
            var commonWingMap = new Dictionary<Edge, WingedEdge>(wings.Count);
            for (int w = 0; w < wings.Count; w++)
            {
                var wing = wings[w];
                if (!localWingMap.TryGetValue(wing.edge.local, out var existingLocal) ||
                    (existingLocal.opposite != null && wing.opposite == null))
                {
                    localWingMap[wing.edge.local] = wing;
                }
                if (!commonWingMap.TryGetValue(wing.edge.common, out var existingCommon) ||
                    (existingCommon.opposite != null && wing.opposite == null))
                {
                    commonWingMap[wing.edge.common] = wing;
                }
            }

            var sharedGroups = BuildMutableSharedGroups(mesh.sharedVerticesInternal, posList.Count, out var vertToGroup);
            var frontierGroupByOld = extrudeAsGroup ? new Dictionary<int, int>() : null;
            var newFrontier = new List<Edge>(edgeList.Count);

            for (int i = 0; i < edgeList.Count; i++)
            {
                var e = edgeList[i];
                if (!localWingMap.TryGetValue(e, out var matched))
                {
                    int ca = lookup.TryGetValue(e.a, out int va) ? va : e.a;
                    int cb = lookup.TryGetValue(e.b, out int vb) ? vb : e.b;
                    commonWingMap.TryGetValue(new Edge(ca, cb), out matched);
                }

                if (matched == null) continue;
                if (!enableManifoldExtrude && matched.opposite != null) continue;

                var parentFace = matched.face;
                Vector3 faceN = Math.Normal(mesh, parentFace);
                Vector3 pa = posList[matched.edge.local.a];
                Vector3 pb = posList[matched.edge.local.b];
                Vector3 edgeDir = (pb - pa).normalized;
                // Outward perpendicular in the face plane
                Vector3 outDir = Vector3.Cross(edgeDir, faceN);
                if (outDir.sqrMagnitude < 1e-8f) outDir = faceN;
                outDir.Normalize();
                // Make sure outDir points away from parent face center
                Vector3 faceCenter = Math.Average(posList, parentFace.distinctIndexesInternal);
                Vector3 edgeMid = (pa + pb) * 0.5f;
                if (Vector3.Dot(outDir, edgeMid - faceCenter) < 0f)
                    outDir = -outDir;

                Vector3 paNew = pa + outDir * distance;
                Vector3 pbNew = pb + outDir * distance;

                int baseIdx = posList.Count;
                posList.Add(pa);
                posList.Add(pb);
                posList.Add(pbNew);
                posList.Add(paNew);

                uvList.Add(uvList[matched.edge.local.a]);
                uvList.Add(uvList[matched.edge.local.b]);
                uvList.Add(uvList[matched.edge.local.b]);
                uvList.Add(uvList[matched.edge.local.a]);

                if (colList != null)
                {
                    colList.Add(colList[matched.edge.local.a]);
                    colList.Add(colList[matched.edge.local.b]);
                    colList.Add(colList[matched.edge.local.b]);
                    colList.Add(colList[matched.edge.local.a]);
                }

                int oldGA = vertToGroup[matched.edge.local.a];
                int oldGB = vertToGroup[matched.edge.local.b];
                sharedGroups[oldGA].Add(baseIdx);
                sharedGroups[oldGB].Add(baseIdx + 1);

                if (extrudeAsGroup)
                {
                    if (!frontierGroupByOld.TryGetValue(oldGA, out int fGA))
                    {
                        fGA = sharedGroups.Count;
                        sharedGroups.Add(new List<int>(2));
                        frontierGroupByOld[oldGA] = fGA;
                    }
                    if (!frontierGroupByOld.TryGetValue(oldGB, out int fGB))
                    {
                        fGB = sharedGroups.Count;
                        sharedGroups.Add(new List<int>(2));
                        frontierGroupByOld[oldGB] = fGB;
                    }
                    sharedGroups[fGA].Add(baseIdx + 3);
                    sharedGroups[fGB].Add(baseIdx + 2);
                }
                else
                {
                    sharedGroups.Add(new List<int>(1) { baseIdx + 2 });
                    sharedGroups.Add(new List<int>(1) { baseIdx + 3 });
                }

                // Ensure normal matches parentFace normal
                Vector3 n = Vector3.Cross(pb - pa, pbNew - pa);
                int[] quadIdx = Vector3.Dot(n, faceN) >= 0f
                    ? new[] { baseIdx, baseIdx + 1, baseIdx + 2, baseIdx, baseIdx + 2, baseIdx + 3 }
                    : new[] { baseIdx, baseIdx + 2, baseIdx + 1, baseIdx, baseIdx + 3, baseIdx + 2 };

                var nf = new Face(quadIdx)
                {
                    submeshIndex = parentFace.submeshIndex,
                    smoothingGroup = parentFace.smoothingGroup,
                    uv = new AutoUnwrapSettings(parentFace.uv)
                };
                allFaces.Add(nf);
                newFrontier.Add(new Edge(baseIdx + 3, baseIdx + 2));
            }

            if (newFrontier.Count == 0)
                return null;

            mesh.positionsInternal = posList.ToArray();
            mesh.texturesInternal = uvList.ToArray();
            if (colList != null) mesh.colorsInternal = colList.ToArray();
            mesh.facesInternal = allFaces.ToArray();
            mesh.sharedVerticesInternal = PackSharedGroups(sharedGroups);
            mesh.InvalidateAllCaches();

            return newFrontier.ToArray();
        }

        private static List<List<int>> BuildMutableSharedGroups(SharedVertex[] sharedVertices, int vertCount, out Dictionary<int, int> vertToGroup)
        {
            var groups = new List<List<int>>(sharedVertices != null ? sharedVertices.Length + 16 : vertCount);
            vertToGroup = new Dictionary<int, int>(vertCount);
            if (sharedVertices != null)
            {
                for (int g = 0; g < sharedVertices.Length; g++)
                {
                    var arr = sharedVertices[g]?.arrayInternal;
                    if (arr == null || arr.Length == 0) continue;
                    var list = new List<int>(arr.Length);
                    int gid = groups.Count;
                    for (int i = 0; i < arr.Length; i++)
                    {
                        int v = arr[i];
                        if ((uint)v < (uint)vertCount && !vertToGroup.ContainsKey(v))
                        {
                            vertToGroup[v] = gid;
                            list.Add(v);
                        }
                    }
                    if (list.Count > 0)
                        groups.Add(list);
                }
            }
            for (int v = 0; v < vertCount; v++)
            {
                if (!vertToGroup.ContainsKey(v))
                {
                    int gid = groups.Count;
                    vertToGroup[v] = gid;
                    groups.Add(new List<int>(2) { v });
                }
            }
            return groups;
        }

        private static int DuplicateVertex(
            int srcIdx,
            List<Vector3> posList,
            List<Vector2> uvList,
            List<Color> colList,
            List<List<int>> sharedGroups,
            Dictionary<int, int> vertToGroup)
        {
            int nv = posList.Count;
            posList.Add(posList[srcIdx]);
            uvList.Add(uvList[srcIdx]);
            if (colList != null) colList.Add(colList[srcIdx]);
            int gid = vertToGroup[srcIdx];
            sharedGroups[gid].Add(nv);
            vertToGroup[nv] = gid;
            return nv;
        }

        private static Vector3 ComputeFaceNormal(Vector3[] positions, Face face)
        {
            var idx = face.indexesInternal;
            Vector3 n = Vector3.zero;
            if (idx != null)
            {
                for (int i = 0; i + 2 < idx.Length; i += 3)
                {
                    Vector3 a = positions[idx[i]];
                    Vector3 b = positions[idx[i + 1]];
                    Vector3 c = positions[idx[i + 2]];
                    n += Vector3.Cross(b - a, c - a);
                }
            }
            return n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;
        }

        private static SharedVertex[] PackSharedGroups(List<List<int>> groups)
        {
            var packed = new List<SharedVertex>(groups.Count);
            for (int i = 0; i < groups.Count; i++)
            {
                if (groups[i].Count > 0)
                    packed.Add(new SharedVertex(groups[i].ToArray(), takeOwnership: true));
            }
            return packed.ToArray();
        }

        public static List<Face> DetachFaces(this ProBuilderMesh mesh, IEnumerable<Face> faces)
        {
            return DetachFaces(mesh, faces, deleteSourceFaces: true);
        }

        public static List<Face> DetachFaces(this ProBuilderMesh mesh, IEnumerable<Face> faces, bool deleteSourceFaces)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            var result = new List<Face>();
            if (faces == null) return result;

            var targetList = new List<Face>(faces);
            if (targetList.Count == 0) return result;

            if (deleteSourceFaces)
            {
                var targetSet = new HashSet<Face>(targetList);
                var allFaces = mesh.facesInternal;
                var unselectedVerts = new HashSet<int>();
                for (int f = 0; f < allFaces.Length; f++)
                {
                    if (targetSet.Contains(allFaces[f])) continue;
                    var dist = allFaces[f].distinctIndexesInternal;
                    for (int j = 0; j < dist.Length; j++) unselectedVerts.Add(dist[j]);
                }

                // If any raw vertex index is shared with unselected faces (indexed meshes), duplicate it
                // for the detached target faces so translating them cannot stretch unselected neighbors.
                bool duplicatedAny = false;
                var posList = new List<Vector3>(mesh.positionsInternal);
                var uvList = mesh.texturesInternal != null && mesh.texturesInternal.Length == posList.Count
                    ? new List<Vector2>(mesh.texturesInternal)
                    : null;
                var colList = mesh.colorsInternal != null && mesh.colorsInternal.Length == posList.Count
                    ? new List<Color>(mesh.colorsInternal)
                    : null;
                var dupMap = new Dictionary<int, int>();

                if (unselectedVerts.Count > 0)
                {
                    for (int f = 0; f < targetList.Count; f++)
                    {
                        var face = targetList[f];
                        var idx = face.indexesInternal;
                        bool needsRemap = false;
                        for (int i = 0; i < idx.Length; i++)
                        {
                            if (unselectedVerts.Contains(idx[i])) { needsRemap = true; break; }
                        }
                        if (!needsRemap) continue;

                        duplicatedAny = true;
                        var nextIdx = new int[idx.Length];
                        for (int i = 0; i < idx.Length; i++)
                        {
                            int v = idx[i];
                            if (unselectedVerts.Contains(v))
                            {
                                if (!dupMap.TryGetValue(v, out int nv))
                                {
                                    nv = posList.Count;
                                    posList.Add(posList[v]);
                                    if (uvList != null) uvList.Add(uvList[v]);
                                    if (colList != null) colList.Add(colList[v]);
                                    dupMap[v] = nv;
                                }
                                nextIdx[i] = nv;
                            }
                            else
                            {
                                nextIdx[i] = v;
                            }
                        }
                        face.SetIndexes(nextIdx);
                    }
                }

                // Detach vertices of target faces from shared groups containing non-target faces
                var targetVerts = new HashSet<int>();
                for (int i = 0; i < targetList.Count; i++)
                {
                    var dist = targetList[i].distinctIndexesInternal;
                    for (int j = 0; j < dist.Length; j++) targetVerts.Add(dist[j]);
                }

                var shared = mesh.sharedVerticesInternal;
                var newShared = new List<SharedVertex>(shared.Length + targetVerts.Count);
                for (int g = 0; g < shared.Length; g++)
                {
                    var arr = shared[g].arrayInternal;
                    var inTarget = new List<int>();
                    var outTarget = new List<int>();
                    for (int i = 0; i < arr.Length; i++)
                    {
                        int v = arr[i];
                        if (targetVerts.Contains(v)) inTarget.Add(v);
                        else outTarget.Add(v);
                        if (dupMap.TryGetValue(v, out int nv))
                            inTarget.Add(nv);
                    }
                    if (outTarget.Count > 0) newShared.Add(new SharedVertex(outTarget.ToArray(), true));
                    if (inTarget.Count > 0) newShared.Add(new SharedVertex(inTarget.ToArray(), true));
                }

                if (duplicatedAny)
                {
                    // Ensure any duplicated vertex whose source wasn't in sharedVerticesInternal still gets its own group
                    var grouped = new HashSet<int>();
                    for (int g = 0; g < newShared.Count; g++)
                    {
                        var arr = newShared[g].arrayInternal;
                        for (int i = 0; i < arr.Length; i++) grouped.Add(arr[i]);
                    }
                    foreach (var kv in dupMap)
                    {
                        if (!grouped.Contains(kv.Value))
                            newShared.Add(new SharedVertex(new[] { kv.Value }, true));
                    }

                    mesh.positionsInternal = posList.ToArray();
                    if (uvList != null) mesh.texturesInternal = uvList.ToArray();
                    if (colList != null) mesh.colorsInternal = colList.ToArray();
                    mesh.InvalidateAllCaches();
                }

                mesh.sharedVerticesInternal = newShared.ToArray();
                result.AddRange(targetList);
                return result;
            }
            else
            {
                var posList = new List<Vector3>(mesh.positionsInternal);
                var uvList = mesh.texturesInternal != null ? new List<Vector2>(mesh.texturesInternal) : new List<Vector2>(new Vector2[posList.Count]);
                var colList = mesh.colorsInternal != null ? new List<Color>(mesh.colorsInternal) : null;
                var allFaces = new List<Face>(mesh.facesInternal);
                var newShared = new List<SharedVertex>(mesh.sharedVerticesInternal);

                for (int f = 0; f < targetList.Count; f++)
                {
                    var src = targetList[f];
                    var idx = src.indexesInternal;
                    var map = new Dictionary<int, int>();
                    var newIdx = new int[idx.Length];
                    for (int i = 0; i < idx.Length; i++)
                    {
                        int v = idx[i];
                        if (!map.TryGetValue(v, out int nv))
                        {
                            nv = posList.Count;
                            map[v] = nv;
                            posList.Add(posList[v]);
                            uvList.Add(uvList[v]);
                            if (colList != null) colList.Add(colList[v]);
                            newShared.Add(new SharedVertex(new[] { nv }, true));
                        }
                        newIdx[i] = nv;
                    }
                    var dup = new Face(src);
                    dup.SetIndexes(newIdx);
                    allFaces.Add(dup);
                    result.Add(dup);
                }

                mesh.positionsInternal = posList.ToArray();
                mesh.texturesInternal = uvList.ToArray();
                if (colList != null) mesh.colorsInternal = colList.ToArray();
                mesh.facesInternal = allFaces.ToArray();
                mesh.sharedVerticesInternal = newShared.ToArray();
                mesh.InvalidateAllCaches();
                return result;
            }
        }
    }
}
