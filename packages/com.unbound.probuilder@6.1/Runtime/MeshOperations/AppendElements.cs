using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.ProBuilder.Poly2Tri;

namespace UnityEngine.ProBuilder.MeshOperations
{
    public static class AppendElements
    {
        public static ActionResult CreateShapeFromPolygon(this PolyShape poly)
        {
            if (poly == null)
                return new ActionResult(ActionResult.Status.Failure, "PolyShape is null");
            if (poly.mesh == null)
                return new ActionResult(ActionResult.Status.Failure, "PolyShape has no ProBuilderMesh component");

            return CreateShapeFromPolygon(poly.mesh, poly.m_Points, poly.extrude, poly.flipNormals);
        }

        public static ActionResult CreateShapeFromPolygon(this ProBuilderMesh mesh, IList<Vector3> points, float extrude, bool flipNormals)
        {
            return CreateShapeFromPolygon(mesh, points, extrude, flipNormals, null);
        }

        public static ActionResult CreateShapeFromPolygon(this ProBuilderMesh mesh, IList<Vector3> points, float extrude, bool flipNormals, IList<IList<Vector3>> holePoints)
        {
            return CreateShapeFromPolygon(mesh, points, extrude, flipNormals, Vector3.zero, holePoints);
        }

        public static ActionResult CreateShapeFromPolygon(
            this ProBuilderMesh mesh,
            IList<Vector3> points,
            float extrude,
            bool flipNormals,
            Vector3 cameraLookAt,
            IList<IList<Vector3>> holePoints = null)
        {
            if (mesh == null)
                return new ActionResult(ActionResult.Status.Failure, "ProBuilderMesh is null");
            if (points == null || points.Count < 3)
            {
                mesh.Clear();
                return new ActionResult(ActionResult.Status.Failure, "Polygon requires at least 3 control points.");
            }

            // Determine best-fit plane and 2D orthonormal basis
            var plane = Projection.FindBestPlane(points);
            Vector3 polyNormal = plane.normal;
            if (polyNormal.sqrMagnitude < 1e-8f)
                polyNormal = Vector3.up;

            // Canonical upward orientation for horizontal XZ polygons so positive extrude goes +Y
            if (Mathf.Abs(polyNormal.y) > 0.9f && polyNormal.y < 0f)
                polyNormal = -polyNormal;
            else if (cameraLookAt.sqrMagnitude > 1e-6f && Vector3.Dot(polyNormal, cameraLookAt) > 0f)
                polyNormal = -polyNormal;

            Vector3 origin = points[0];
            Vector3 tangent = Mathf.Abs(Vector3.Dot(polyNormal, Vector3.right)) < 0.9f
                ? Vector3.Cross(Vector3.up, polyNormal)
                : Vector3.Cross(Vector3.forward, polyNormal);
            if (tangent.sqrMagnitude < 1e-8f)
                tangent = Vector3.Cross(Vector3.right, polyNormal);
            tangent.Normalize();
            Vector3 bitangent = Vector3.Cross(polyNormal, tangent).normalized;

            // Project outer contour to 2D
            int n = points.Count;
            var outer2D = new List<PolygonPoint>(n);
            for (int i = 0; i < n; i++)
            {
                Vector3 rel = points[i] - origin;
                outer2D.Add(new PolygonPoint(Vector3.Dot(rel, tangent), Vector3.Dot(rel, bitangent), i));
            }

            var poly = new Polygon(outer2D);
            var allPoints3D = new List<Vector3>(points);

            if (holePoints != null)
            {
                for (int h = 0; h < holePoints.Count; h++)
                {
                    var hole = holePoints[h];
                    if (hole == null || hole.Count < 3) continue;
                    var hPts = new List<PolygonPoint>(hole.Count);
                    for (int i = 0; i < hole.Count; i++)
                    {
                        int idx = allPoints3D.Count;
                        allPoints3D.Add(hole[i]);
                        Vector3 rel = hole[i] - origin;
                        hPts.Add(new PolygonPoint(Vector3.Dot(rel, tangent), Vector3.Dot(rel, bitangent), idx));
                    }
                    poly.AddHole(new Polygon(hPts));
                }
            }

            P2T.Triangulate(poly);
            if (poly.Triangles.Count == 0)
            {
                mesh.Clear();
                return new ActionResult(ActionResult.Status.Failure, "Failed to triangulate polygon (degenerate or collinear points).");
            }

            var posList = new List<Vector3>();
            var faceList = new List<Face>();

            bool hasExtrude = Mathf.Abs(extrude) > 1e-5f;
            Vector3 extrudeDir = extrude >= 0f ? polyNormal : -polyNormal;
            Vector3 extrudeVec = polyNormal * extrude;

            // Bottom cap (points opposite to extrudeDir when extruded, or along polyNormal when flat)
            Vector3 bottomTargetN = hasExtrude ? -extrudeDir : polyNormal;
            if (flipNormals) bottomTargetN = -bottomTargetN;

            var bottomIdx = new List<int>(poly.Triangles.Count * 3);
            var bottomVertMap = new Dictionary<int, int>();
            for (int t = 0; t < poly.Triangles.Count; t++)
            {
                var tri = poly.Triangles[t];
                int i0 = tri.Points[0].Index, i1 = tri.Points[1].Index, i2 = tri.Points[2].Index;
                Vector3 p0 = allPoints3D[i0], p1 = allPoints3D[i1], p2 = allPoints3D[i2];
                int v0 = GetOrAddVert(posList, bottomVertMap, i0, p0);
                int v1 = GetOrAddVert(posList, bottomVertMap, i1, p1);
                int v2 = GetOrAddVert(posList, bottomVertMap, i2, p2);
                if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), bottomTargetN) >= 0f)
                {
                    bottomIdx.Add(v0); bottomIdx.Add(v1); bottomIdx.Add(v2);
                }
                else
                {
                    bottomIdx.Add(v0); bottomIdx.Add(v2); bottomIdx.Add(v1);
                }
            }
            faceList.Add(new Face(bottomIdx));

            if (hasExtrude)
            {
                // Top cap
                Vector3 topTargetN = flipNormals ? -extrudeDir : extrudeDir;
                var topIdx = new List<int>(poly.Triangles.Count * 3);
                var topVertMap = new Dictionary<int, int>();
                for (int t = 0; t < poly.Triangles.Count; t++)
                {
                    var tri = poly.Triangles[t];
                    int i0 = tri.Points[0].Index, i1 = tri.Points[1].Index, i2 = tri.Points[2].Index;
                    Vector3 p0 = allPoints3D[i0] + extrudeVec;
                    Vector3 p1 = allPoints3D[i1] + extrudeVec;
                    Vector3 p2 = allPoints3D[i2] + extrudeVec;
                    int v0 = GetOrAddVert(posList, topVertMap, i0, p0);
                    int v1 = GetOrAddVert(posList, topVertMap, i1, p1);
                    int v2 = GetOrAddVert(posList, topVertMap, i2, p2);
                    if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), topTargetN) >= 0f)
                    {
                        topIdx.Add(v0); topIdx.Add(v1); topIdx.Add(v2);
                    }
                    else
                    {
                        topIdx.Add(v0); topIdx.Add(v2); topIdx.Add(v1);
                    }
                }
                faceList.Add(new Face(topIdx));

                // Side wall quads along outer loop
                double signedArea2D = 0.0;
                for (int i = 0; i < n; i++)
                {
                    var a = outer2D[i];
                    var b = outer2D[(i + 1) % n];
                    signedArea2D += a.X * b.Y - b.X * a.Y;
                }
                bool outerCCW = signedArea2D > 0.0;

                AddExtrudeSideWalls(posList, faceList, points, extrudeVec, polyNormal, outerCCW, flipNormals, isHole: false);

                if (holePoints != null)
                {
                    for (int h = 0; h < holePoints.Count; h++)
                    {
                        var hole = holePoints[h];
                        if (hole == null || hole.Count < 3) continue;
                        double hArea = 0.0;
                        for (int i = 0; i < hole.Count; i++)
                        {
                            Vector3 r0 = hole[i] - origin;
                            Vector3 r1 = hole[(i + 1) % hole.Count] - origin;
                            hArea += Vector3.Dot(r0, tangent) * Vector3.Dot(r1, bitangent) - Vector3.Dot(r1, tangent) * Vector3.Dot(r0, bitangent);
                        }
                        AddExtrudeSideWalls(posList, faceList, hole, extrudeVec, polyNormal, hArea > 0.0, flipNormals, isHole: true);
                    }
                }
            }

            var posArr = posList.ToArray();
            mesh.positionsInternal = posArr;
            mesh.facesInternal = faceList.ToArray();
            mesh.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(posArr);
            mesh.InvalidateAllCaches();
            mesh.ToMesh();
            mesh.Refresh();

            return ActionResult.Success;
        }

        private static void AddExtrudeSideWalls(
            List<Vector3> posList, List<Face> faceList, IList<Vector3> loop,
            Vector3 extrudeVec, Vector3 polyNormal, bool isCCWInBasis, bool flipNormals, bool isHole)
        {
            int n = loop.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 a0 = loop[i];
                Vector3 b0 = loop[(i + 1) % n];
                if ((b0 - a0).sqrMagnitude < 1e-10f) continue;
                Vector3 a1 = a0 + extrudeVec;
                Vector3 b1 = b0 + extrudeVec;

                // Expected outward normal for a CCW loop in (tangent, bitangent, +polyNormal)
                // Edge dir = (b0 - a0); outward is Cross(edgeDir, polyNormal) for CCW outer (or negated for CW / hole),
                // independent of the sign of extrude since outerCCW/hole winding is evaluated in +polyNormal.
                Vector3 edgeDir = b0 - a0;
                Vector3 outward = Vector3.Cross(edgeDir, polyNormal);
                if (!isCCWInBasis) outward = -outward;
                if (isHole) outward = -outward;
                if (flipNormals) outward = -outward;

                int baseIdx = posList.Count;
                posList.Add(a0);
                posList.Add(b0);
                posList.Add(b1);
                posList.Add(a1);

                Vector3 triN = Vector3.Cross(b0 - a0, b1 - a0);
                int[] quadIdx = Vector3.Dot(triN, outward) >= 0f
                    ? new[] { baseIdx, baseIdx + 1, baseIdx + 2, baseIdx, baseIdx + 2, baseIdx + 3 }
                    : new[] { baseIdx, baseIdx + 2, baseIdx + 1, baseIdx, baseIdx + 3, baseIdx + 2 };

                faceList.Add(new Face(quadIdx));
            }
        }

        private static int GetOrAddVert(List<Vector3> posList, Dictionary<int, int> map, int srcIdx, Vector3 pos)
        {
            if (map.TryGetValue(srcIdx, out int v)) return v;
            v = posList.Count;
            posList.Add(pos);
            map[srcIdx] = v;
            return v;
        }

        public static Face CreatePolygon(this ProBuilderMesh mesh, IList<int> indexes, bool unordered)
        {
            if (mesh == null || indexes == null || indexes.Count < 3) return null;
            var pos = mesh.positionsInternal;
            var pts = new Vector3[indexes.Count];
            for (int i = 0; i < indexes.Count; i++) pts[i] = pos[indexes[i]];

            var plane = Projection.FindBestPlane(pts);
            var proj = Projection.PlanarProject(pts, null, plane.normal);

            var order = new int[indexes.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;

            if (unordered)
            {
                Vector2 center = Vector2.zero;
                for (int i = 0; i < proj.Length; i++) center += proj[i];
                center /= proj.Length;
                Array.Sort(order, (a, b) =>
                    Mathf.Atan2(proj[a].y - center.y, proj[a].x - center.x)
                        .CompareTo(Mathf.Atan2(proj[b].y - center.y, proj[b].x - center.x)));
            }

            var p2tPts = new List<PolygonPoint>(order.Length);
            for (int i = 0; i < order.Length; i++)
                p2tPts.Add(new PolygonPoint(proj[order[i]].x, proj[order[i]].y, indexes[order[i]]));

            var poly = new Polygon(p2tPts);
            P2T.Triangulate(poly);
            if (poly.Triangles.Count == 0) return null;

            var triIdx = new int[poly.Triangles.Count * 3];
            for (int t = 0; t < poly.Triangles.Count; t++)
            {
                triIdx[t * 3] = poly.Triangles[t].Points[0].Index;
                triIdx[t * 3 + 1] = poly.Triangles[t].Points[1].Index;
                triIdx[t * 3 + 2] = poly.Triangles[t].Points[2].Index;
            }

            var face = new Face(triIdx);
            var allFaces = new List<Face>(mesh.facesInternal) { face };
            mesh.facesInternal = allFaces.ToArray();
            return face;
        }

        public static Face CreatePolygonWithHole(this ProBuilderMesh mesh, IList<int> indexes, IList<IList<int>> holes)
        {
            if (mesh == null || indexes == null || indexes.Count < 3) return null;
            var pos = mesh.positionsInternal;
            var plane = Projection.FindBestPlane(pos, indexes);
            Vector3 n = plane.normal.sqrMagnitude > 1e-8f ? plane.normal : Vector3.up;
            Projection.GetProjectionBasis(n, out var uAxis, out var vAxis);

            var outerPts = new List<PolygonPoint>(indexes.Count);
            for (int i = 0; i < indexes.Count; i++)
            {
                Vector3 p = pos[indexes[i]];
                outerPts.Add(new PolygonPoint(Vector3.Dot(p, uAxis), Vector3.Dot(p, vAxis), indexes[i]));
            }
            var poly = new Polygon(outerPts);
            if (holes != null)
            {
                for (int h = 0; h < holes.Count; h++)
                {
                    if (holes[h] == null || holes[h].Count < 3) continue;
                    var hPts = new List<PolygonPoint>(holes[h].Count);
                    for (int i = 0; i < holes[h].Count; i++)
                    {
                        Vector3 p = pos[holes[h][i]];
                        hPts.Add(new PolygonPoint(Vector3.Dot(p, uAxis), Vector3.Dot(p, vAxis), holes[h][i]));
                    }
                    poly.AddHole(new Polygon(hPts));
                }
            }

            P2T.Triangulate(poly);
            if (poly.Triangles.Count == 0) return null;

            var triIdx = new int[poly.Triangles.Count * 3];
            for (int t = 0; t < poly.Triangles.Count; t++)
            {
                triIdx[t * 3] = poly.Triangles[t].Points[0].Index;
                triIdx[t * 3 + 1] = poly.Triangles[t].Points[1].Index;
                triIdx[t * 3 + 2] = poly.Triangles[t].Points[2].Index;
            }
            var face = new Face(triIdx);
            var allFaces = new List<Face>(mesh.facesInternal) { face };
            mesh.facesInternal = allFaces.ToArray();
            return face;
        }

        public static Face[] AppendFaces(
            this ProBuilderMesh mesh,
            Vector3[][] positions,
            Color[][] colors,
            Vector2[][] uvs,
            Face[] faces,
            int[][] shared)
        {
            if (mesh == null || positions == null || faces == null) return Array.Empty<Face>();
            var posList = new List<Vector3>(mesh.positionsInternal);
            var uvList = mesh.texturesInternal != null ? new List<Vector2>(mesh.texturesInternal) : new List<Vector2>(new Vector2[posList.Count]);
            var colList = mesh.colorsInternal != null ? new List<Color>(mesh.colorsInternal) : null;
            var allFaces = new List<Face>(mesh.facesInternal);
            var added = new List<Face>(faces.Length);

            int count = System.Math.Min(positions.Length, faces.Length);
            for (int i = 0; i < count; i++)
            {
                int offset = posList.Count;
                var pArr = positions[i];
                for (int j = 0; j < pArr.Length; j++)
                {
                    posList.Add(pArr[j]);
                    uvList.Add(uvs != null && i < uvs.Length && uvs[i] != null && j < uvs[i].Length ? uvs[i][j] : Vector2.zero);
                    if (colList != null)
                        colList.Add(colors != null && i < colors.Length && colors[i] != null && j < colors[i].Length ? colors[i][j] : Color.white);
                }
                var nf = new Face(faces[i]);
                nf.ShiftIndexes(offset);
                allFaces.Add(nf);
                added.Add(nf);
            }

            var finalPos = posList.ToArray();
            mesh.positionsInternal = finalPos;
            mesh.texturesInternal = uvList.ToArray();
            if (colList != null) mesh.colorsInternal = colList.ToArray();
            mesh.facesInternal = allFaces.ToArray();
            mesh.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(finalPos);
            mesh.InvalidateAllCaches();
            return added.ToArray();
        }

        public static Face Bridge(this ProBuilderMesh mesh, Edge a, Edge b, bool allowNonManifoldGeometry = false)
        {
            if (mesh == null || !a.IsValid() || !b.IsValid()) return null;
            var posList = new List<Vector3>(mesh.positionsInternal);
            var uvList = mesh.texturesInternal != null ? new List<Vector2>(mesh.texturesInternal) : new List<Vector2>(new Vector2[posList.Count]);
            var colList = mesh.colorsInternal != null ? new List<Color>(mesh.colorsInternal) : null;

            Vector3 pa0 = posList[a.a], pa1 = posList[a.b];
            Vector3 pb0 = posList[b.a], pb1 = posList[b.b];

            // Avoid bowtie crossing by pairing endpoints with shorter diagonals
            bool flipB = Vector3.SqrMagnitude(pa0 - pb1) + Vector3.SqrMagnitude(pa1 - pb0) <
                         Vector3.SqrMagnitude(pa0 - pb0) + Vector3.SqrMagnitude(pa1 - pb1);
            Vector3 q0 = pa0, q1 = pa1;
            Vector3 q2 = flipB ? pb0 : pb1;
            Vector3 q3 = flipB ? pb1 : pb0;

            int baseIdx = posList.Count;
            posList.Add(q0); posList.Add(q1); posList.Add(q2); posList.Add(q3);
            uvList.Add(Vector2.zero); uvList.Add(Vector2.right); uvList.Add(Vector2.one); uvList.Add(Vector2.up);
            if (colList != null) { colList.Add(Color.white); colList.Add(Color.white); colList.Add(Color.white); colList.Add(Color.white); }

            var nf = new Face(new[] { baseIdx, baseIdx + 1, baseIdx + 2, baseIdx, baseIdx + 2, baseIdx + 3 });
            var allFaces = new List<Face>(mesh.facesInternal) { nf };

            var posArr = posList.ToArray();
            mesh.positionsInternal = posArr;
            mesh.texturesInternal = uvList.ToArray();
            if (colList != null) mesh.colorsInternal = colList.ToArray();
            mesh.facesInternal = allFaces.ToArray();
            mesh.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(posArr);
            mesh.InvalidateAllCaches();
            return nf;
        }

        public static void DuplicateAndFlip(this ProBuilderMesh mesh, Face[] faces)
        {
            if (mesh == null || faces == null || faces.Length == 0) return;
            var dupes = mesh.DetachFaces(faces, deleteSourceFaces: false);
            for (int i = 0; i < dupes.Count; i++)
                dupes[i].Reverse();
        }

        public static List<Edge> AppendVerticesToEdge(this ProBuilderMesh mesh, Edge edge, int count)
        {
            return AppendVerticesToEdge(mesh, new[] { edge }, count);
        }

        public static List<Edge> AppendVerticesToEdge(this ProBuilderMesh mesh, IList<Edge> edges, int count)
        {
            var result = new List<Edge>();
            if (mesh == null || edges == null || count < 1) return result;

            var posList = new List<Vector3>(mesh.positionsInternal);
            for (int e = 0; e < edges.Count; e++)
            {
                var edge = edges[e];
                if (!edge.IsValid() || (uint)edge.a >= (uint)posList.Count || (uint)edge.b >= (uint)posList.Count)
                    continue;
                Vector3 pa = posList[edge.a], pb = posList[edge.b];
                int prev = edge.a;
                bool insertedAny = false;
                for (int k = 1; k <= count; k++)
                {
                    float t = (float)k / (count + 1);
                    var v = InsertVertexOnEdge(mesh, new Edge(prev, edge.b), Vector3.Lerp(pa, pb, t));
                    if (v != null)
                    {
                        int cur = mesh.vertexCount - 1;
                        result.Add(new Edge(prev, cur));
                        prev = cur;
                        insertedAny = true;
                    }
                    else
                    {
                        break;
                    }
                }
                if (insertedAny)
                    result.Add(new Edge(prev, edge.b));
            }
            return result;
        }

        public static Vertex InsertVertexOnEdge(this ProBuilderMesh mesh, Edge originalEdge, Vector3 point)
        {
            if (mesh == null || !originalEdge.IsValid()) return null;
            var posArrIn = mesh.positionsInternal;
            if (posArrIn == null || (uint)originalEdge.a >= (uint)posArrIn.Length || (uint)originalEdge.b >= (uint)posArrIn.Length)
                return null;

            var lookup = mesh.sharedVertexLookup;
            var posList = new List<Vector3>(posArrIn);
            var uvList = mesh.texturesInternal != null && mesh.texturesInternal.Length == posList.Count
                ? new List<Vector2>(mesh.texturesInternal)
                : new List<Vector2>(new Vector2[posList.Count]);
            var colList = mesh.colorsInternal != null && mesh.colorsInternal.Length == posList.Count
                ? new List<Color>(mesh.colorsInternal)
                : null;

            Vector2 midUv = (uvList[originalEdge.a] + uvList[originalEdge.b]) * 0.5f;
            Color midCol = colList != null ? (colList[originalEdge.a] + colList[originalEdge.b]) * 0.5f : Color.white;

            var faces = mesh.facesInternal;
            bool anyFaceModified = false;
            for (int f = 0; f < faces.Length; f++)
            {
                var idx = faces[f].indexesInternal;
                var newTris = new List<int>(idx.Length + 3);
                bool modified = false;
                int faceNewIdx = -1;

                int EnsureFaceVertex()
                {
                    if (faceNewIdx >= 0) return faceNewIdx;
                    faceNewIdx = posList.Count;
                    posList.Add(point);
                    uvList.Add(midUv);
                    if (colList != null) colList.Add(midCol);
                    return faceNewIdx;
                }

                for (int i = 0; i + 2 < idx.Length; i += 3)
                {
                    int i0 = idx[i], i1 = idx[i + 1], i2 = idx[i + 2];
                    if (new Edge(i0, i1).Equals(originalEdge, lookup))
                    {
                        int nv = EnsureFaceVertex();
                        newTris.Add(i0); newTris.Add(nv); newTris.Add(i2);
                        newTris.Add(nv); newTris.Add(i1); newTris.Add(i2);
                        modified = true;
                    }
                    else if (new Edge(i1, i2).Equals(originalEdge, lookup))
                    {
                        int nv = EnsureFaceVertex();
                        newTris.Add(i0); newTris.Add(i1); newTris.Add(nv);
                        newTris.Add(i0); newTris.Add(nv); newTris.Add(i2);
                        modified = true;
                    }
                    else if (new Edge(i2, i0).Equals(originalEdge, lookup))
                    {
                        int nv = EnsureFaceVertex();
                        newTris.Add(i0); newTris.Add(i1); newTris.Add(nv);
                        newTris.Add(nv); newTris.Add(i1); newTris.Add(i2);
                        modified = true;
                    }
                    else
                    {
                        newTris.Add(i0); newTris.Add(i1); newTris.Add(i2);
                    }
                }
                if (modified)
                {
                    faces[f].SetIndexes(newTris);
                    anyFaceModified = true;
                }
            }

            if (!anyFaceModified)
                return null;

            var posArr = posList.ToArray();
            mesh.positionsInternal = posArr;
            mesh.texturesInternal = uvList.ToArray();
            if (colList != null) mesh.colorsInternal = colList.ToArray();
            mesh.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(posArr);
            mesh.InvalidateAllCaches();
            return new Vertex { position = point, uv0 = midUv };
        }

        public static Face AppendVerticesToFace(this ProBuilderMesh mesh, Face face, Vector3[] points)
        {
            return AppendVerticesToFace(mesh, face, points, insertOnEdge: true);
        }

        public static Face AppendVerticesToFace(this ProBuilderMesh mesh, Face face, Vector3[] points, bool insertOnEdge)
        {
            if (mesh == null || face == null || points == null || points.Length == 0) return face;
            var activeFaces = new List<Face> { face };
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 pt = points[i];
                Face target = FindClosestFace(mesh, activeFaces, pt);
                if (target == null) break;
                var created = InsertVertexInFace(mesh, target, pt);
                if (created != null && created.Length > 0)
                {
                    activeFaces.Remove(target);
                    activeFaces.AddRange(created);
                }
            }
            return activeFaces.Count > 0 ? activeFaces[0] : face;
        }

        private static Face FindClosestFace(ProBuilderMesh mesh, List<Face> candidates, Vector3 point)
        {
            var pos = mesh.positionsInternal;
            Face best = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < candidates.Count; i++)
            {
                var f = candidates[i];
                Vector3 c = Math.Average(pos, f.distinctIndexesInternal);
                float dSq = (c - point).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = f;
                }
            }
            return best;
        }

        public static Face[] InsertVertexInFace(this ProBuilderMesh mesh, Face face, Vector3 point)
        {
            if (mesh == null || face == null) return Array.Empty<Face>();
            var posList = new List<Vector3>(mesh.positionsInternal);
            var uvList = mesh.texturesInternal != null ? new List<Vector2>(mesh.texturesInternal) : new List<Vector2>(new Vector2[posList.Count]);
            var colList = mesh.colorsInternal != null ? new List<Color>(mesh.colorsInternal) : null;

            Vector2 centerUv = Math.Average(uvList, face.distinctIndexesInternal);
            Color centerCol = colList != null ? colList[face.distinctIndexesInternal[0]] : Color.white;

            var sorted = WingedEdge.SortEdgesByAdjacency(face);
            var newFaces = new List<Face>(sorted.Count);
            var allFaces = new List<Face>(mesh.facesInternal);
            allFaces.Remove(face);

            Vector3 faceN = Math.Normal(mesh, face);
            for (int i = 0; i < sorted.Count; i++)
            {
                var e = sorted[i];
                Vector3 pa = posList[e.a], pb = posList[e.b];
                if (Math.TriangleArea(pa, pb, point) <= 1e-6f) continue;

                // Allocate dedicated per-face vertices (welded via SharedVertex) so painting/UVs never bleed across split faces
                int bIdx = posList.Count;
                posList.Add(pa);
                posList.Add(pb);
                posList.Add(point);
                uvList.Add(uvList[e.a]);
                uvList.Add(uvList[e.b]);
                uvList.Add(centerUv);
                if (colList != null)
                {
                    colList.Add(colList[e.a]);
                    colList.Add(colList[e.b]);
                    colList.Add(centerCol);
                }

                Vector3 tn = Vector3.Cross(pb - pa, point - pa);
                int[] tri = Vector3.Dot(tn, faceN) >= 0f
                    ? new[] { bIdx, bIdx + 1, bIdx + 2 }
                    : new[] { bIdx + 1, bIdx, bIdx + 2 };
                var nf = new Face(tri)
                {
                    submeshIndex = face.submeshIndex,
                    smoothingGroup = face.smoothingGroup,
                    uv = new AutoUnwrapSettings(face.uv)
                };
                allFaces.Add(nf);
                newFaces.Add(nf);
            }

            mesh.positionsInternal = posList.ToArray();
            mesh.texturesInternal = uvList.ToArray();
            if (colList != null) mesh.colorsInternal = colList.ToArray();
            mesh.facesInternal = allFaces.ToArray();
            MeshValidation.RemoveUnusedVertices(mesh);
            mesh.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(mesh.positionsInternal);
            mesh.InvalidateAllCaches();
            return newFaces.ToArray();
        }

        public static Vertex InsertVertexInMesh(this ProBuilderMesh mesh, Vector3 point, Vector3 normal)
        {
            if (mesh == null) return null;
            var posList = new List<Vector3>(mesh.positionsInternal) { point };
            var uvList = mesh.texturesInternal != null ? new List<Vector2>(mesh.texturesInternal) { Vector2.zero } : null;
            var colList = mesh.colorsInternal != null ? new List<Color>(mesh.colorsInternal) { Color.white } : null;

            var posArr = posList.ToArray();
            mesh.positionsInternal = posArr;
            if (uvList != null) mesh.texturesInternal = uvList.ToArray();
            if (colList != null) mesh.colorsInternal = colList.ToArray();
            mesh.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(posArr);
            mesh.InvalidateAllCaches();
            return new Vertex { position = point, normal = normal };
        }
    }
}
