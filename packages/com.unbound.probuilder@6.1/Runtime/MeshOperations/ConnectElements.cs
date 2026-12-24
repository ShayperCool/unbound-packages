using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder.MeshOperations
{
    public static class ConnectElements
    {
        public static Face[] Connect(this ProBuilderMesh mesh, IEnumerable<Face> faces)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (faces == null) return null;

            var targetSet = new HashSet<Face>();
            var targetList = new List<Face>();
            foreach (var f in faces)
            {
                if (f != null && targetSet.Add(f))
                    targetList.Add(f);
            }
            if (targetList.Count == 0) return null;

            var oldPos = mesh.positionsInternal;
            var oldUv = mesh.texturesInternal;
            var oldCol = mesh.colorsInternal;
            bool hasUv = oldUv != null && oldUv.Length == oldPos.Length;
            bool hasCol = oldCol != null && oldCol.Length == oldPos.Length;

            var posList = new List<Vector3>(oldPos);
            var uvList = hasUv ? new List<Vector2>(oldUv) : null;
            var colList = hasCol ? new List<Color>(oldCol) : null;

            var keptFaces = new List<Face>(mesh.faceCount + targetList.Count * 3);
            var existing = mesh.facesInternal;
            for (int i = 0; i < existing.Length; i++)
            {
                if (!targetSet.Contains(existing[i]))
                    keptFaces.Add(existing[i]);
            }

            var created = new List<Face>(targetList.Count * 4);

            for (int f = 0; f < targetList.Count; f++)
            {
                var face = targetList[f];
                var edges = WingedEdge.SortEdgesByAdjacency(face);
                int n = edges.Count;
                if (n < 3)
                {
                    keptFaces.Add(face);
                    continue;
                }

                // Extract ordered perimeter vertices
                var ring = new int[n];
                Vector3 centerPos = Vector3.zero;
                Vector2 centerUv = Vector2.zero;
                Color centerCol = new Color(0f, 0f, 0f, 0f);

                for (int i = 0; i < n; i++)
                {
                    ring[i] = edges[i].a;
                    centerPos += oldPos[ring[i]];
                    if (hasUv) centerUv += oldUv[ring[i]];
                    if (hasCol) centerCol += oldCol[ring[i]];
                }
                float invN = 1f / n;
                centerPos *= invN;
                centerUv *= invN;
                centerCol *= invN;

                // Ensure perimeter order matches original face normal
                Vector3 faceNormal = Math.Normal(mesh, face);
                Vector3 ringNormal = Vector3.Cross(oldPos[ring[1]] - oldPos[ring[0]], oldPos[ring[2]] - oldPos[ring[0]]);
                if (Vector3.Dot(ringNormal, faceNormal) < 0f)
                    Array.Reverse(ring);

                // Compute edge midpoints
                var midPos = new Vector3[n];
                var midUv = hasUv ? new Vector2[n] : null;
                var midCol = hasCol ? new Color[n] : null;
                for (int i = 0; i < n; i++)
                {
                    int a = ring[i];
                    int b = ring[(i + 1) % n];
                    midPos[i] = (oldPos[a] + oldPos[b]) * 0.5f;
                    if (hasUv) midUv[i] = (oldUv[a] + oldUv[b]) * 0.5f;
                    if (hasCol) midCol[i] = (oldCol[a] + oldCol[b]) * 0.5f;
                }

                // Emit N sub-quads around center: (corner[i], mid[i], center, mid[prev])
                for (int i = 0; i < n; i++)
                {
                    int prev = (i + n - 1) % n;
                    int baseIdx = posList.Count;
                    posList.Add(oldPos[ring[i]]);
                    posList.Add(midPos[i]);
                    posList.Add(centerPos);
                    posList.Add(midPos[prev]);

                    if (hasUv)
                    {
                        uvList.Add(oldUv[ring[i]]);
                        uvList.Add(midUv[i]);
                        uvList.Add(centerUv);
                        uvList.Add(midUv[prev]);
                    }
                    if (hasCol)
                    {
                        colList.Add(oldCol[ring[i]]);
                        colList.Add(midCol[i]);
                        colList.Add(centerCol);
                        colList.Add(midCol[prev]);
                    }

                    var subFace = new Face(new[] { baseIdx, baseIdx + 1, baseIdx + 2, baseIdx, baseIdx + 2, baseIdx + 3 })
                    {
                        submeshIndex = face.submeshIndex,
                        smoothingGroup = face.smoothingGroup,
                        uv = new AutoUnwrapSettings(face.uv),
                        manualUV = face.manualUV,
                        textureGroup = face.textureGroup
                    };
                    keptFaces.Add(subFace);
                    created.Add(subFace);
                }
            }

            var posArr = posList.ToArray();
            mesh.positionsInternal = posArr;
            if (hasUv) mesh.texturesInternal = uvList.ToArray();
            if (hasCol) mesh.colorsInternal = colList.ToArray();
            mesh.facesInternal = keptFaces.ToArray();
            MeshValidation.RemoveUnusedVertices(mesh);
            mesh.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(mesh.positionsInternal);
            mesh.InvalidateAllCaches();

            return created.ToArray();
        }

        public static SimpleTuple<Face[], Edge[]> Connect(this ProBuilderMesh mesh, IEnumerable<Edge> edges)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (edges == null) return new SimpleTuple<Face[], Edge[]>(null, null);

            var lookup = mesh.sharedVertexLookup;
            var selectedCommon = new HashSet<Edge>();
            foreach (var e in edges)
            {
                int ca = lookup.TryGetValue(e.a, out int va) ? va : e.a;
                int cb = lookup.TryGetValue(e.b, out int vb) ? vb : e.b;
                selectedCommon.Add(new Edge(ca, cb));
            }
            if (selectedCommon.Count == 0)
                return new SimpleTuple<Face[], Edge[]>(null, null);

            var oldPos = mesh.positionsInternal;
            var oldUv = mesh.texturesInternal;
            var oldCol = mesh.colorsInternal;
            bool hasUv = oldUv != null && oldUv.Length == oldPos.Length;
            bool hasCol = oldCol != null && oldCol.Length == oldPos.Length;

            var posList = new List<Vector3>(oldPos);
            var uvList = hasUv ? new List<Vector2>(oldUv) : null;
            var colList = hasCol ? new List<Color>(oldCol) : null;

            var allFaces = new List<Face>(mesh.faceCount + 4);
            var newFaces = new List<Face>();
            var newEdges = new List<Edge>();

            var existing = mesh.facesInternal;
            for (int f = 0; f < existing.Length; f++)
            {
                var face = existing[f];
                var sorted = WingedEdge.SortEdgesByAdjacency(face);
                int n = sorted.Count;
                var hitSlots = new List<int>(4);

                for (int i = 0; i < n; i++)
                {
                    int ca = lookup.TryGetValue(sorted[i].a, out int va) ? va : sorted[i].a;
                    int cb = lookup.TryGetValue(sorted[i].b, out int vb) ? vb : sorted[i].b;
                    if (selectedCommon.Contains(new Edge(ca, cb)))
                        hitSlots.Add(i);
                }

                if (hitSlots.Count < 2)
                {
                    allFaces.Add(face);
                    continue;
                }

                // Extract ordered ring oriented to face normal
                var ring = new int[n];
                for (int i = 0; i < n; i++) ring[i] = sorted[i].a;
                Vector3 faceNormal = Math.Normal(mesh, face);
                if (n >= 3 && Vector3.Dot(Vector3.Cross(oldPos[ring[1]] - oldPos[ring[0]], oldPos[ring[2]] - oldPos[ring[0]]), faceNormal) < 0f)
                {
                    Array.Reverse(ring);
                    // Recompute hitSlots on reversed ring
                    hitSlots.Clear();
                    for (int i = 0; i < n; i++)
                    {
                        int a = ring[i], b = ring[(i + 1) % n];
                        int ca = lookup.TryGetValue(a, out int va) ? va : a;
                        int cb = lookup.TryGetValue(b, out int vb) ? vb : b;
                        if (selectedCommon.Contains(new Edge(ca, cb)))
                            hitSlots.Add(i);
                    }
                }

                if (hitSlots.Count == 2)
                {
                    int s0 = hitSlots[0];
                    int s1 = hitSlots[1];
                    int a0 = ring[s0], b0 = ring[(s0 + 1) % n];
                    int a1 = ring[s1], b1 = ring[(s1 + 1) % n];

                    int m0 = AddMidpoint(posList, uvList, colList, oldPos, oldUv, oldCol, hasUv, hasCol, a0, b0);
                    int m1 = AddMidpoint(posList, uvList, colList, oldPos, oldUv, oldCol, hasUv, hasCol, a1, b1);

                    // Polygon 1: m0 -> ring[s0+1 .. s1] -> m1
                    var poly1 = new List<int> { m0 };
                    for (int i = (s0 + 1) % n; ; i = (i + 1) % n)
                    {
                        poly1.Add(ring[i]);
                        if (i == s1) break;
                    }
                    poly1.Add(m1);

                    // Polygon 2: m1 -> ring[s1+1 .. s0] -> m0
                    var poly2 = new List<int> { m1 };
                    for (int i = (s1 + 1) % n; ; i = (i + 1) % n)
                    {
                        poly2.Add(ring[i]);
                        if (i == s0) break;
                    }
                    poly2.Add(m0);

                    var f1 = MakeOwnedFanFace(poly1, face, posList, uvList, colList, hasUv, hasCol);
                    var f2 = MakeOwnedFanFace(poly2, face, posList, uvList, colList, hasUv, hasCol);
                    allFaces.Add(f1);
                    allFaces.Add(f2);
                    newFaces.Add(f1);
                    newFaces.Add(f2);
                    newEdges.Add(new Edge(f1.distinctIndexesInternal[0], f1.distinctIndexesInternal[f1.distinctIndexesInternal.Length - 1]));
                }
                else
                {
                    // General case (>2 edges selected on face): connect all selected edge midpoints to face center
                    Vector3 centerPos = Vector3.zero;
                    Vector2 centerUv = Vector2.zero;
                    Color centerCol = new Color(0f, 0f, 0f, 0f);
                    for (int i = 0; i < n; i++)
                    {
                        centerPos += oldPos[ring[i]];
                        if (hasUv) centerUv += oldUv[ring[i]];
                        if (hasCol) centerCol += oldCol[ring[i]];
                    }
                    int centerIdx = posList.Count;
                    posList.Add(centerPos / n);
                    if (hasUv) uvList.Add(centerUv / n);
                    if (hasCol) colList.Add(centerCol / n);

                    var mids = new int[hitSlots.Count];
                    for (int h = 0; h < hitSlots.Count; h++)
                    {
                        int s = hitSlots[h];
                        mids[h] = AddMidpoint(posList, uvList, colList, oldPos, oldUv, oldCol, hasUv, hasCol, ring[s], ring[(s + 1) % n]);
                    }

                    for (int h = 0; h < hitSlots.Count; h++)
                    {
                        int sStart = hitSlots[h];
                        int sEnd = hitSlots[(h + 1) % hitSlots.Count];
                        var poly = new List<int> { mids[h] };
                        for (int i = (sStart + 1) % n; ; i = (i + 1) % n)
                        {
                            poly.Add(ring[i]);
                            if (i == sEnd) break;
                        }
                        poly.Add(mids[(h + 1) % hitSlots.Count]);
                        poly.Add(centerIdx);
                        var nf = MakeOwnedFanFace(poly, face, posList, uvList, colList, hasUv, hasCol);
                        allFaces.Add(nf);
                        newFaces.Add(nf);
                        newEdges.Add(new Edge(nf.distinctIndexesInternal[0], nf.distinctIndexesInternal[nf.distinctIndexesInternal.Length - 1]));
                    }
                }
            }

            var posArr = posList.ToArray();
            mesh.positionsInternal = posArr;
            if (hasUv) mesh.texturesInternal = uvList.ToArray();
            if (hasCol) mesh.colorsInternal = colList.ToArray();
            mesh.facesInternal = allFaces.ToArray();
            if (MeshValidation.RemoveUnusedVertices(mesh, null, out var edgeRemap))
            {
                for (int i = 0; i < newEdges.Count; i++)
                {
                    var e = newEdges[i];
                    newEdges[i] = new Edge(edgeRemap[e.a], edgeRemap[e.b]);
                }
            }
            mesh.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(mesh.positionsInternal);
            mesh.InvalidateAllCaches();

            return new SimpleTuple<Face[], Edge[]>(newFaces.ToArray(), newEdges.ToArray());
        }

        public static int[] Connect(this ProBuilderMesh mesh, IList<int> indexes)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (indexes == null || indexes.Count < 2) return Array.Empty<int>();

            var lookup = mesh.sharedVertexLookup;
            var selCommon = new HashSet<int>();
            for (int i = 0; i < indexes.Count; i++)
                selCommon.Add(lookup.TryGetValue(indexes[i], out int c) ? c : indexes[i]);

            var oldPos = mesh.positionsInternal;
            var oldUv = mesh.texturesInternal;
            var oldCol = mesh.colorsInternal;
            bool hasUv = oldUv != null && oldUv.Length == oldPos.Length;
            bool hasCol = oldCol != null && oldCol.Length == oldPos.Length;

            var posList = new List<Vector3>(oldPos);
            var uvList = hasUv ? new List<Vector2>(oldUv) : null;
            var colList = hasCol ? new List<Color>(oldCol) : null;

            var allFaces = new List<Face>(mesh.faceCount);
            var connectedVerts = new List<int>();

            var existing = mesh.facesInternal;
            for (int f = 0; f < existing.Length; f++)
            {
                var face = existing[f];
                var sorted = WingedEdge.SortEdgesByAdjacency(face);
                int n = sorted.Count;
                if (n < 4)
                {
                    allFaces.Add(face);
                    continue;
                }

                var ring = new int[n];
                for (int i = 0; i < n; i++) ring[i] = sorted[i].a;
                Vector3 faceN = Math.Normal(mesh, face);
                if (Vector3.Dot(Vector3.Cross(oldPos[ring[1]] - oldPos[ring[0]], oldPos[ring[2]] - oldPos[ring[0]]), faceN) < 0f)
                    Array.Reverse(ring);

                var hits = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    int c = lookup.TryGetValue(ring[i], out int v) ? v : ring[i];
                    if (selCommon.Contains(c)) hits.Add(i);
                }

                if (hits.Count == 2 && System.Math.Abs(hits[1] - hits[0]) > 1 && !(hits[0] == 0 && hits[1] == n - 1))
                {
                    int h0 = hits[0], h1 = hits[1];
                    var p1 = new List<int>();
                    for (int i = h0; i <= h1; i++) p1.Add(ring[i]);
                    var p2 = new List<int>();
                    for (int i = h1; ; i = (i + 1) % n)
                    {
                        p2.Add(ring[i]);
                        if (i == h0) break;
                    }
                    var nf1 = MakeOwnedFanFace(p1, face, posList, uvList, colList, hasUv, hasCol);
                    var nf2 = MakeOwnedFanFace(p2, face, posList, uvList, colList, hasUv, hasCol);
                    allFaces.Add(nf1);
                    allFaces.Add(nf2);
                    connectedVerts.Add(nf1.distinctIndexesInternal[0]);
                    connectedVerts.Add(nf1.distinctIndexesInternal[nf1.distinctIndexesInternal.Length - 1]);
                }
                else
                {
                    allFaces.Add(face);
                }
            }

            mesh.positionsInternal = posList.ToArray();
            if (hasUv) mesh.texturesInternal = uvList.ToArray();
            if (hasCol) mesh.colorsInternal = colList.ToArray();
            mesh.facesInternal = allFaces.ToArray();
            if (MeshValidation.RemoveUnusedVertices(mesh, null, out var vertRemap))
            {
                for (int i = 0; i < connectedVerts.Count; i++)
                    connectedVerts[i] = vertRemap[connectedVerts[i]];
            }
            mesh.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(mesh.positionsInternal);
            mesh.InvalidateAllCaches();
            return connectedVerts.ToArray();
        }

        private static int AddMidpoint(
            List<Vector3> posList, List<Vector2> uvList, List<Color> colList,
            Vector3[] oldPos, Vector2[] oldUv, Color[] oldCol,
            bool hasUv, bool hasCol, int a, int b)
        {
            int idx = posList.Count;
            posList.Add((oldPos[a] + oldPos[b]) * 0.5f);
            if (hasUv) uvList.Add((oldUv[a] + oldUv[b]) * 0.5f);
            if (hasCol) colList.Add((oldCol[a] + oldCol[b]) * 0.5f);
            return idx;
        }

        private static Face MakeOwnedFanFace(
            List<int> srcPoly, Face template,
            List<Vector3> posList, List<Vector2> uvList, List<Color> colList,
            bool hasUv, bool hasCol)
        {
            int n = srcPoly.Count;
            int baseIdx = posList.Count;
            for (int i = 0; i < n; i++)
            {
                int v = srcPoly[i];
                posList.Add(posList[v]);
                if (hasUv) uvList.Add(uvList[v]);
                if (hasCol) colList.Add(colList[v]);
            }

            var tris = new int[(n - 2) * 3];
            for (int i = 0; i < n - 2; i++)
            {
                tris[i * 3] = baseIdx;
                tris[i * 3 + 1] = baseIdx + i + 1;
                tris[i * 3 + 2] = baseIdx + i + 2;
            }
            return new Face(tris)
            {
                submeshIndex = template.submeshIndex,
                smoothingGroup = template.smoothingGroup,
                uv = new AutoUnwrapSettings(template.uv),
                manualUV = template.manualUV,
                textureGroup = template.textureGroup
            };
        }
    }
}
