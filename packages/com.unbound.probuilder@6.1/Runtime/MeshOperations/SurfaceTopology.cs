using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder.MeshOperations
{
    public static class SurfaceTopology
    {
        public static Face[] ToTriangles(this ProBuilderMesh mesh, IList<Face> faces)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (faces == null || faces.Count == 0) return Array.Empty<Face>();

            var targetSet = new HashSet<Face>(faces);
            var allFaces = new List<Face>(mesh.faceCount);
            var created = new List<Face>();

            var existing = mesh.facesInternal;
            for (int i = 0; i < existing.Length; i++)
            {
                var f = existing[i];
                if (!targetSet.Contains(f) || f.indexesInternal.Length <= 3)
                {
                    allFaces.Add(f);
                    continue;
                }
                var idx = f.indexesInternal;
                for (int t = 0; t + 2 < idx.Length; t += 3)
                {
                    var nf = new Face(f);
                    nf.SetIndexes(new[] { idx[t], idx[t + 1], idx[t + 2] });
                    allFaces.Add(nf);
                    created.Add(nf);
                }
            }
            mesh.facesInternal = allFaces.ToArray();
            return created.ToArray();
        }

        public static WindingOrder GetWindingOrder(this ProBuilderMesh mesh, Face face)
        {
            if (mesh == null || face == null) return WindingOrder.Unknown;
            var pts = Projection.PlanarProject(mesh.positionsInternal, face.distinctIndexesInternal);
            return GetWindingOrder(pts);
        }

        public static WindingOrder GetWindingOrder(IList<Vector2> points)
        {
            if (points == null || points.Count < 3) return WindingOrder.Unknown;
            float sum = 0f;
            int n = points.Count;
            for (int i = 0; i < n; i++)
            {
                var a = points[i];
                var b = points[(i + 1) % n];
                sum += (b.x - a.x) * (b.y + a.y);
            }
            if (Mathf.Approximately(sum, 0f)) return WindingOrder.Unknown;
            return sum > 0f ? WindingOrder.Clockwise : WindingOrder.CounterClockwise;
        }

        public static bool FlipEdge(this ProBuilderMesh mesh, Face face)
        {
            if (mesh == null || face == null || !face.IsQuad())
                return false;
            var q = face.ToQuad();
            // Switch diagonal (q[0],q[2]) <-> (q[1],q[3])
            var idx = face.indexesInternal;
            bool uses02 = (idx[0] == q[0] || idx[1] == q[0] || idx[2] == q[0]) &&
                          (idx[0] == q[2] || idx[1] == q[2] || idx[2] == q[2]);
            if (uses02)
                face.SetIndexes(new[] { q[0], q[1], q[3], q[1], q[2], q[3] });
            else
                face.SetIndexes(new[] { q[0], q[1], q[2], q[0], q[2], q[3] });
            return true;
        }

        public static ActionResult ConformNormals(this ProBuilderMesh mesh, IEnumerable<Face> faces)
        {
            if (mesh == null || faces == null)
                return new ActionResult(ActionResult.Status.Failure, "Null input");

            var list = new List<Face>(faces);
            if (list.Count == 0) return ActionResult.NoSelection;

            var wings = WingedEdge.GetWingedEdges(mesh, list);
            var byFace = new Dictionary<Face, List<WingedEdge>>();
            for (int i = 0; i < wings.Count; i++)
            {
                if (!byFace.TryGetValue(wings[i].face, out var l))
                {
                    l = new List<WingedEdge>(4);
                    byFace[wings[i].face] = l;
                }
                l.Add(wings[i]);
            }

            var visited = new HashSet<Face>();
            var flippedFaces = new HashSet<Face>();
            var queue = new Queue<Face>();
            int flipped = 0;

            for (int i = 0; i < list.Count; i++)
            {
                var seed = list[i];
                if (!visited.Add(seed)) continue;
                queue.Enqueue(seed);
                while (queue.Count > 0)
                {
                    var cur = queue.Dequeue();
                    bool curFlipped = flippedFaces.Contains(cur);
                    if (!byFace.TryGetValue(cur, out var fWings)) continue;
                    for (int w = 0; w < fWings.Count; w++)
                    {
                        var wing = fWings[w];
                        var opp = wing.opposite;
                        if (opp == null || !visited.Add(opp.face)) continue;
                        // Consistently oriented adjacent faces traverse their shared common edge in opposite directions.
                        // Account for whether cur was itself reversed earlier in this BFS.
                        bool sameRawDir = wing.edge.common.a == opp.edge.common.a && wing.edge.common.b == opp.edge.common.b;
                        bool sameEffectiveDir = curFlipped ? !sameRawDir : sameRawDir;
                        if (sameEffectiveDir)
                        {
                            opp.face.Reverse();
                            flippedFaces.Add(opp.face);
                            flipped++;
                        }
                        queue.Enqueue(opp.face);
                    }
                }
            }

            return new ActionResult(ActionResult.Status.Success, $"Conformed {list.Count} faces ({flipped} flipped)");
        }
    }

    public static class QuadUtility
    {
        public static List<Face> ToQuads(this ProBuilderMesh mesh, IList<Face> faces, bool smoothing = true)
        {
            var result = new List<Face>();
            if (mesh == null || faces == null || faces.Count == 0) return result;

            var wings = WingedEdge.GetWingedEdges(mesh, faces);
            var merged = new HashSet<Face>();
            var pairs = new List<SimpleTuple<Face, Face>>();

            for (int i = 0; i < wings.Count; i++)
            {
                var w = wings[i];
                if (w.opposite == null) continue;
                var f1 = w.face;
                var f2 = w.opposite.face;
                if (f1 == f2 || merged.Contains(f1) || merged.Contains(f2)) continue;
                if (f1.indexesInternal.Length != 3 || f2.indexesInternal.Length != 3) continue;
                if (f1.submeshIndex != f2.submeshIndex) continue;

                Vector3 n1 = Math.Normal(mesh, f1);
                Vector3 n2 = Math.Normal(mesh, f2);
                if (Vector3.Dot(n1, n2) < 0.99f) continue;

                merged.Add(f1);
                merged.Add(f2);
                pairs.Add(new SimpleTuple<Face, Face>(f1, f2));
            }

            if (pairs.Count > 0)
            {
                var created = MergeElements.MergePairs(mesh, pairs, collapseCoincidentVertices: true);
                result.AddRange(created);
            }

            foreach (var f in faces)
            {
                if (!merged.Contains(f))
                    result.Add(f);
            }
            return result;
        }
    }
}
