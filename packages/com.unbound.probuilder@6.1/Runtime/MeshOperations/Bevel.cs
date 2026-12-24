using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder.MeshOperations
{
    public static class Bevel
    {
        /// <summary>
        /// Two-pass edge chamfer supporting both single edges and multi-edge selections sharing corners.
        /// Pass 1 computes final per-face inset positions from immutable topology; Pass 2 applies insets,
        /// updates incident non-beveled end-cap faces, and emits watertight bevel strips + corner caps.
        /// </summary>
        public static List<Face> BevelEdges(ProBuilderMesh mesh, IList<Edge> edges, float amount)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (edges == null || edges.Count == 0) return null;

            float frac = Mathf.Clamp(amount, 0.005f, 0.45f);

            // Ensure each face owns distinct raw vertex indices (handles indexed meshes like 8-vertex cubes)
            // while keeping original vertex indices and their duplicates in the same SharedVertex groups.
            EnsurePerFaceUniqueVertices(mesh);

            var lookup = mesh.sharedVertexLookup;
            var wings = WingedEdge.GetWingedEdges(mesh);

            var selectedCommon = new HashSet<Edge>();
            for (int i = 0; i < edges.Count; i++)
            {
                int ca = lookup.TryGetValue(edges[i].a, out int va) ? va : edges[i].a;
                int cb = lookup.TryGetValue(edges[i].b, out int vb) ? vb : edges[i].b;
                selectedCommon.Add(new Edge(ca, cb));
            }

            var seenCommon = new HashSet<Edge>();
            var pairs = new List<(WingedEdge w1, WingedEdge w2, int cA, int cB, int w1a, int w1b, int w2a, int w2b)>();
            var faceNormals = new Dictionary<Face, Vector3>();
            var touchedCorners = new HashSet<int>();
            var bevelFacesPerCorner = new Dictionary<int, List<(Face face, int localVert)>>();

            for (int i = 0; i < wings.Count; i++)
            {
                var w = wings[i];
                if (w.opposite == null) continue;
                if (!selectedCommon.Contains(w.edge.common) || !seenCommon.Add(w.edge.common))
                    continue;

                var e1 = w.edge.local;
                var e2 = w.opposite.edge.local;
                int cA = lookup.TryGetValue(e1.a, out int va) ? va : e1.a;
                int cB = lookup.TryGetValue(e1.b, out int vb) ? vb : e1.b;
                int w2a = (lookup.TryGetValue(e2.a, out int v2a) ? v2a : e2.a) == cA ? e2.a : e2.b;
                int w2b = (w2a == e2.a) ? e2.b : e2.a;

                pairs.Add((w, w.opposite, cA, cB, e1.a, e1.b, w2a, w2b));
                touchedCorners.Add(cA);
                touchedCorners.Add(cB);

                if (!faceNormals.ContainsKey(w.face)) faceNormals[w.face] = Math.Normal(mesh, w.face);
                if (!faceNormals.ContainsKey(w.opposite.face)) faceNormals[w.opposite.face] = Math.Normal(mesh, w.opposite.face);

                RegisterCornerFace(bevelFacesPerCorner, cA, w.face, e1.a);
                RegisterCornerFace(bevelFacesPerCorner, cA, w.opposite.face, w2a);
                RegisterCornerFace(bevelFacesPerCorner, cB, w.face, e1.b);
                RegisterCornerFace(bevelFacesPerCorner, cB, w.opposite.face, w2b);
            }

            if (pairs.Count == 0) return null;

            // Immutable snapshot of original vertices & faces
            var origPos = (Vector3[])mesh.positionsInternal.Clone();
            var origFaces = mesh.facesInternal;
            var posList = new List<Vector3>(origPos);
            var uvList = mesh.texturesInternal != null && mesh.texturesInternal.Length == origPos.Length
                ? new List<Vector2>(mesh.texturesInternal)
                : new List<Vector2>(new Vector2[origPos.Length]);
            var colList = mesh.colorsInternal != null && mesh.colorsInternal.Length == origPos.Length
                ? new List<Color>(mesh.colorsInternal)
                : null;

            // PASS 1: Compute accumulated per-vertex inset offsets from immutable topology
            // For each vertex on a face touched by 1 or more beveled edges, pull along its incident non-beveled/adjacent edges
            var finalVertPos = new Dictionary<int, Vector3>();
            var vertBeveledNeighbors = new Dictionary<int, HashSet<int>>();

            for (int p = 0; p < pairs.Count; p++)
            {
                var pair = pairs[p];
                AddNeighbor(vertBeveledNeighbors, pair.w1a, pair.w1b);
                AddNeighbor(vertBeveledNeighbors, pair.w1b, pair.w1a);
                AddNeighbor(vertBeveledNeighbors, pair.w2a, pair.w2b);
                AddNeighbor(vertBeveledNeighbors, pair.w2b, pair.w2a);
            }

            // Map each vertex to its owning original face
            var vertOwnerFace = new Dictionary<int, Face>();
            for (int f = 0; f < origFaces.Length; f++)
            {
                var dist = origFaces[f].distinctIndexesInternal;
                for (int i = 0; i < dist.Length; i++)
                    vertOwnerFace[dist[i]] = origFaces[f];
            }

            foreach (var kv in vertBeveledNeighbors)
            {
                int vIdx = kv.Key;
                var beveledNbrs = kv.Value;
                if (!vertOwnerFace.TryGetValue(vIdx, out var face)) continue;

                Vector3 p0 = origPos[vIdx];
                Vector3 delta = Vector3.zero;
                var fEdges = face.edgesInternal;

                if (beveledNbrs.Count == 1)
                {
                    // Single beveled edge at this face corner: pull along the other incident edge of this face
                    int bevelOther = -1;
                    foreach (int bn in beveledNbrs) { bevelOther = bn; break; }
                    bool found = false;
                    for (int e = 0; e < fEdges.Length; e++)
                    {
                        var fe = fEdges[e];
                        if (fe.a == vIdx && fe.b != bevelOther) { delta = (origPos[fe.b] - p0) * frac; found = true; break; }
                        if (fe.b == vIdx && fe.a != bevelOther) { delta = (origPos[fe.a] - p0) * frac; found = true; break; }
                    }
                    if (!found)
                        delta = (Math.Average(origPos, face.distinctIndexesInternal) - p0) * frac;
                }
                else
                {
                    // Two (or more) beveled edges meet at this face corner: pull along ALL beveled edges meeting here!
                    foreach (int bn in beveledNbrs)
                        delta += (origPos[bn] - p0) * frac;
                }

                finalVertPos[vIdx] = p0 + delta;
            }

            // Apply PASS 1 positions to posList
            foreach (var kv in finalVertPos)
                posList[kv.Key] = kv.Value;

            // PASS 2A: Emit bevel strip quads directly from the FINAL inset positions so multi-edge corners stay connected
            var allFaces = new List<Face>(origFaces);
            var createdBevelFaces = new List<Face>(pairs.Count * 2);

            for (int p = 0; p < pairs.Count; p++)
            {
                var pair = pairs[p];
                Vector3 q1A = posList[pair.w1a];
                Vector3 q1B = posList[pair.w1b];
                Vector3 q2A = posList[pair.w2a];
                Vector3 q2B = posList[pair.w2b];

                if (Math.TriangleArea(q1A, q1B, q2B) <= 1e-6f && Math.TriangleArea(q1A, q2B, q2A) <= 1e-6f)
                    continue;

                Vector3 bevelN = faceNormals[pair.w1.face] + faceNormals[pair.w2.face];
                if (bevelN.sqrMagnitude < 1e-8f) bevelN = Vector3.up;
                bevelN.Normalize();

                int bIdx = posList.Count;
                posList.Add(q1A);
                posList.Add(q1B);
                posList.Add(q2B);
                posList.Add(q2A);

                uvList.Add(uvList[pair.w1a]);
                uvList.Add(uvList[pair.w1b]);
                uvList.Add(uvList[pair.w2b]);
                uvList.Add(uvList[pair.w2a]);

                if (colList != null)
                {
                    colList.Add(colList[pair.w1a]);
                    colList.Add(colList[pair.w1b]);
                    colList.Add(colList[pair.w2b]);
                    colList.Add(colList[pair.w2a]);
                }

                Vector3 triN = Vector3.Cross(q1B - q1A, q2B - q1A);
                int[] quadIdx = Vector3.Dot(triN, bevelN) >= 0f
                    ? new[] { bIdx, bIdx + 1, bIdx + 2, bIdx, bIdx + 2, bIdx + 3 }
                    : new[] { bIdx, bIdx + 2, bIdx + 1, bIdx, bIdx + 3, bIdx + 2 };

                var bevelFace = new Face(quadIdx)
                {
                    submeshIndex = pair.w1.face.submeshIndex,
                    smoothingGroup = 0,
                    uv = new AutoUnwrapSettings(pair.w1.face.uv)
                };
                allFaces.Add(bevelFace);
                createdBevelFaces.Add(bevelFace);
            }

            // PASS 2B: Handle each touched corner (either chamfer untouched end-cap faces OR emit corner cap polygon when >=3 beveled faces meet)
            foreach (int cornerCommon in touchedCorners)
            {
                if (!bevelFacesPerCorner.TryGetValue(cornerCommon, out var bfList) || bfList.Count < 2)
                    continue;

                // Collect unique inset positions around this corner
                var cornerPts = new List<Vector3>(bfList.Count);
                var bevelFaceSet = new HashSet<Face>();
                Vector3 avgCornerNormal = Vector3.zero;
                for (int i = 0; i < bfList.Count; i++)
                {
                    bevelFaceSet.Add(bfList[i].face);
                    avgCornerNormal += faceNormals[bfList[i].face];
                    Vector3 pt = posList[bfList[i].localVert];
                    bool dup = false;
                    for (int k = 0; k < cornerPts.Count; k++)
                        if ((cornerPts[k] - pt).sqrMagnitude < 1e-8f) { dup = true; break; }
                    if (!dup) cornerPts.Add(pt);
                }

                // Update any original non-beveled face that touches this corner (only 2 bevel faces at a corner -> end-cap pentagon)
                if (cornerPts.Count == 2)
                {
                    Vector3 q1 = cornerPts[0], q2 = cornerPts[1];
                    for (int f = 0; f < origFaces.Length; f++)
                    {
                        var face = origFaces[f];
                        if (bevelFaceSet.Contains(face)) continue;
                        SplitUntouchedEndCapFace(face, cornerCommon, q1, q2, origPos, posList, uvList, colList, lookup);
                    }
                }
                else if (cornerPts.Count >= 3)
                {
                    // 3+ beveled faces meet at this corner -> emit a clean outward-facing corner cap polygon
                    if (avgCornerNormal.sqrMagnitude < 1e-8f) avgCornerNormal = Vector3.up;
                    avgCornerNormal.Normalize();

                    Vector3 center = Vector3.zero;
                    for (int i = 0; i < cornerPts.Count; i++) center += cornerPts[i];
                    center /= cornerPts.Count;

                    Projection.GetProjectionBasis(avgCornerNormal, out var uAxis, out var vAxis);
                    cornerPts.Sort((a, b) =>
                    {
                        float angA = Mathf.Atan2(Vector3.Dot(a - center, vAxis), Vector3.Dot(a - center, uAxis));
                        float angB = Mathf.Atan2(Vector3.Dot(b - center, vAxis), Vector3.Dot(b - center, uAxis));
                        return angA.CompareTo(angB);
                    });

                    // Ensure CW outward winding matching avgCornerNormal
                    if (Vector3.Dot(Vector3.Cross(cornerPts[1] - cornerPts[0], cornerPts[2] - cornerPts[0]), avgCornerNormal) < 0f)
                        cornerPts.Reverse();

                    int bIdx = posList.Count;
                    for (int i = 0; i < cornerPts.Count; i++)
                    {
                        posList.Add(cornerPts[i]);
                        uvList.Add(Vector2.zero);
                        if (colList != null) colList.Add(colList[bfList[0].localVert]);
                    }

                    var capIdx = new List<int>((cornerPts.Count - 2) * 3);
                    for (int i = 0; i < cornerPts.Count - 2; i++)
                    {
                        if (Math.TriangleArea(cornerPts[0], cornerPts[i + 1], cornerPts[i + 2]) > 1e-6f)
                        {
                            capIdx.Add(bIdx);
                            capIdx.Add(bIdx + i + 1);
                            capIdx.Add(bIdx + i + 2);
                        }
                    }
                    if (capIdx.Count >= 3)
                    {
                        var capFace = new Face(capIdx)
                        {
                            submeshIndex = bfList[0].face.submeshIndex,
                            smoothingGroup = 0,
                            uv = new AutoUnwrapSettings(bfList[0].face.uv)
                        };
                        allFaces.Add(capFace);
                        createdBevelFaces.Add(capFace);
                    }
                }
            }

            var posArr = posList.ToArray();
            mesh.positionsInternal = posArr;
            mesh.texturesInternal = uvList.ToArray();
            if (colList != null) mesh.colorsInternal = colList.ToArray();
            mesh.facesInternal = allFaces.ToArray();
            mesh.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(posArr);
            mesh.InvalidateAllCaches();

            return createdBevelFaces;
        }

        private static void RegisterCornerFace(Dictionary<int, List<(Face, int)>> map, int commonCorner, Face face, int localVert)
        {
            if (!map.TryGetValue(commonCorner, out var list))
            {
                list = new List<(Face, int)>(4);
                map[commonCorner] = list;
            }
            for (int i = 0; i < list.Count; i++)
                if (list[i].Item1 == face) return;
            list.Add((face, localVert));
        }

        private static void AddNeighbor(Dictionary<int, HashSet<int>> map, int a, int b)
        {
            if (!map.TryGetValue(a, out var set))
            {
                set = new HashSet<int>();
                map[a] = set;
            }
            set.Add(b);
        }

        private static void SplitUntouchedEndCapFace(
            Face face, int cornerCommon, Vector3 q1, Vector3 q2,
            Vector3[] origPos, List<Vector3> posList, List<Vector2> uvList, List<Color> colList,
            Dictionary<int, int> lookup)
        {
            var sorted = WingedEdge.SortEdgesByAdjacency(face);
            int n = sorted.Count;
            if (n < 3) return;

            int hitIdx = -1;
            var ring = new int[n];
            for (int i = 0; i < n; i++)
            {
                ring[i] = sorted[i].a;
                int c = lookup.TryGetValue(ring[i], out int cv) ? cv : ring[i];
                if (c == cornerCommon) hitIdx = i;
            }
            if (hitIdx < 0) return;

            // Compute original face normal from immutable origPos
            Vector3 faceN = Vector3.zero;
            var idx = face.indexesInternal;
            for (int t = 0; t + 2 < idx.Length; t += 3)
                faceN += Vector3.Cross(posList[idx[t + 1]] - posList[idx[t]], posList[idx[t + 2]] - posList[idx[t]]);
            if (faceN.sqrMagnitude < 1e-8f) return;

            Vector3 ringN = Vector3.Cross(posList[ring[1]] - posList[ring[0]], posList[ring[2]] - posList[ring[0]]);
            if (Vector3.Dot(ringN, faceN) < 0f)
            {
                Array.Reverse(ring);
                hitIdx = n - 1 - hitIdx;
            }

            int prevVert = ring[(hitIdx + n - 1) % n];
            int nextVert = ring[(hitIdx + 1) % n];
            Vector3 pPrev = posList[prevVert];
            Vector3 pNext = posList[nextVert];
            bool q1CloserToPrev = (q1 - pPrev).sqrMagnitude + (q2 - pNext).sqrMagnitude <=
                                  (q2 - pPrev).sqrMagnitude + (q1 - pNext).sqrMagnitude;
            Vector3 firstQ = q1CloserToPrev ? q1 : q2;
            Vector3 secondQ = q1CloserToPrev ? q2 : q1;

            int vOld = ring[hitIdx];
            posList[vOld] = firstQ;
            int vNew = posList.Count;
            posList.Add(secondQ);
            uvList.Add(uvList[vOld]);
            if (colList != null) colList.Add(colList[vOld]);

            var poly = new List<int>(n + 1);
            for (int i = 0; i < n; i++)
            {
                poly.Add(ring[i]);
                if (i == hitIdx) poly.Add(vNew);
            }

            var tris = new int[(poly.Count - 2) * 3];
            for (int i = 0; i < poly.Count - 2; i++)
            {
                tris[i * 3] = poly[0];
                tris[i * 3 + 1] = poly[i + 1];
                tris[i * 3 + 2] = poly[i + 2];
            }
            face.SetIndexes(tris);
        }

        private static bool EnsurePerFaceUniqueVertices(ProBuilderMesh mesh)
        {
            var faces = mesh.facesInternal;
            var oldPos = mesh.positionsInternal;
            if (faces == null || oldPos == null || oldPos.Length == 0) return false;

            int vc = oldPos.Length;
            var seen = new bool[vc];
            bool anyShared = false;
            for (int f = 0; f < faces.Length && !anyShared; f++)
            {
                var dist = faces[f].distinctIndexesInternal;
                for (int i = 0; i < dist.Length; i++)
                {
                    int v = dist[i];
                    if ((uint)v >= (uint)vc) continue;
                    if (seen[v]) { anyShared = true; break; }
                    seen[v] = true;
                }
            }
            if (!anyShared) return false;

            var posList = new List<Vector3>(oldPos);
            var uvList = mesh.texturesInternal != null && mesh.texturesInternal.Length == vc
                ? new List<Vector2>(mesh.texturesInternal)
                : null;
            var colList = mesh.colorsInternal != null && mesh.colorsInternal.Length == vc
                ? new List<Color>(mesh.colorsInternal)
                : null;

            var oldShared = mesh.sharedVerticesInternal;
            var groups = new List<List<int>>(oldShared != null ? oldShared.Length : vc);
            var vertToGroup = new Dictionary<int, int>(vc);
            if (oldShared != null)
            {
                for (int g = 0; g < oldShared.Length; g++)
                {
                    var arr = oldShared[g]?.arrayInternal;
                    if (arr == null || arr.Length == 0) continue;
                    int gid = groups.Count;
                    var list = new List<int>(arr.Length);
                    for (int i = 0; i < arr.Length; i++)
                    {
                        int v = arr[i];
                        if ((uint)v < (uint)vc && !vertToGroup.ContainsKey(v))
                        {
                            vertToGroup[v] = gid;
                            list.Add(v);
                        }
                    }
                    if (list.Count > 0) groups.Add(list);
                }
            }
            for (int v = 0; v < vc; v++)
            {
                if (!vertToGroup.ContainsKey(v))
                {
                    int gid = groups.Count;
                    vertToGroup[v] = gid;
                    groups.Add(new List<int>(2) { v });
                }
            }

            Array.Clear(seen, 0, vc);
            for (int f = 0; f < faces.Length; f++)
            {
                var idx = faces[f].indexesInternal;
                Dictionary<int, int> localRemap = null;
                for (int i = 0; i < idx.Length; i++)
                {
                    int v = idx[i];
                    if ((uint)v >= (uint)vc || !seen[v]) continue;
                    if (localRemap == null) localRemap = new Dictionary<int, int>();
                    if (!localRemap.TryGetValue(v, out int nv))
                    {
                        nv = posList.Count;
                        posList.Add(posList[v]);
                        if (uvList != null) uvList.Add(uvList[v]);
                        if (colList != null) colList.Add(colList[v]);
                        int gid = vertToGroup[v];
                        groups[gid].Add(nv);
                        vertToGroup[nv] = gid;
                        localRemap[v] = nv;
                    }
                }
                if (localRemap != null)
                {
                    var nextIdx = new int[idx.Length];
                    for (int i = 0; i < idx.Length; i++)
                        nextIdx[i] = localRemap.TryGetValue(idx[i], out int nv) ? nv : idx[i];
                    faces[f].SetIndexes(nextIdx);
                }
                var dist = faces[f].distinctIndexesInternal;
                for (int i = 0; i < dist.Length; i++)
                {
                    int v = dist[i];
                    if ((uint)v < (uint)vc) seen[v] = true;
                }
            }

            var packed = new SharedVertex[groups.Count];
            for (int g = 0; g < groups.Count; g++)
                packed[g] = new SharedVertex(groups[g].ToArray(), takeOwnership: true);

            mesh.positionsInternal = posList.ToArray();
            if (uvList != null) mesh.texturesInternal = uvList.ToArray();
            if (colList != null) mesh.colorsInternal = colList.ToArray();
            mesh.sharedVerticesInternal = packed;
            mesh.InvalidateAllCaches();
            return true;
        }
    }
}
