using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder.MeshOperations
{
    public static class ElementSelection
    {
        public static void GetNeighborFaces(ProBuilderMesh mesh, Edge edge, List<Face> neighborFaces)
        {
            if (mesh == null || neighborFaces == null) return;
            neighborFaces.Clear();
            var lookup = mesh.sharedVertexLookup;
            var faces = mesh.facesInternal;
            for (int f = 0; f < faces.Length; f++)
            {
                var edges = faces[f].edgesInternal;
                for (int e = 0; e < edges.Length; e++)
                {
                    if (edges[e].Equals(edge, lookup))
                    {
                        neighborFaces.Add(faces[f]);
                        break;
                    }
                }
            }
        }

        public static IEnumerable<Edge> GetPerimeterEdges(this ProBuilderMesh mesh, IEnumerable<Face> faces)
        {
            var result = new List<Edge>();
            if (mesh == null || faces == null) return result;

            var lookup = mesh.sharedVertexLookup;
            var counts = new Dictionary<Edge, int>();
            var edgeList = new List<(Edge common, Edge local)>();

            foreach (var f in faces)
            {
                if (f == null) continue;
                var edges = f.edgesInternal;
                for (int i = 0; i < edges.Length; i++)
                {
                    var local = edges[i];
                    int ca = lookup.TryGetValue(local.a, out int va) ? va : local.a;
                    int cb = lookup.TryGetValue(local.b, out int vb) ? vb : local.b;
                    var common = new Edge(ca, cb);
                    counts[common] = counts.TryGetValue(common, out int c) ? c + 1 : 1;
                    edgeList.Add((common, local));
                }
            }

            for (int i = 0; i < edgeList.Count; i++)
            {
                if (counts[edgeList[i].common] == 1)
                    result.Add(edgeList[i].local);
            }
            return result;
        }

        public static HashSet<Face> FloodSelection(ProBuilderMesh mesh, IList<Face> faces, float maxAngleDiff)
        {
            var result = new HashSet<Face>();
            if (mesh == null || faces == null || faces.Count == 0) return result;

            var wings = WingedEdge.GetWingedEdges(mesh);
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

            var queue = new Queue<Face>();
            for (int i = 0; i < faces.Count; i++)
            {
                if (faces[i] != null && result.Add(faces[i]))
                    queue.Enqueue(faces[i]);
            }

            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                Vector3 curN = Math.Normal(mesh, cur);
                if (!byFace.TryGetValue(cur, out var fWings)) continue;
                for (int i = 0; i < fWings.Count; i++)
                {
                    var opp = fWings[i].opposite;
                    if (opp == null || opp.face == null || result.Contains(opp.face)) continue;
                    Vector3 oppN = Math.Normal(mesh, opp.face);
                    if (maxAngleDiff < 0f || Vector3.Angle(curN, oppN) <= maxAngleDiff)
                    {
                        result.Add(opp.face);
                        queue.Enqueue(opp.face);
                    }
                }
            }
            return result;
        }

        public static HashSet<Face> GrowSelection(ProBuilderMesh mesh, IEnumerable<Face> faces, float maxAngleDiff = -1f)
        {
            var result = new HashSet<Face>();
            if (mesh == null || faces == null) return result;
            var seed = new HashSet<Face>(faces);
            foreach (var f in seed) result.Add(f);

            var wings = WingedEdge.GetWingedEdges(mesh);
            for (int i = 0; i < wings.Count; i++)
            {
                var w = wings[i];
                if (!seed.Contains(w.face) || w.opposite == null || seed.Contains(w.opposite.face))
                    continue;
                if (maxAngleDiff < 0f || Vector3.Angle(Math.Normal(mesh, w.face), Math.Normal(mesh, w.opposite.face)) <= maxAngleDiff)
                    result.Add(w.opposite.face);
            }
            return result;
        }

        public static HashSet<Face> GetFaceLoop(ProBuilderMesh mesh, Face[] faces, bool ring = false)
        {
            var result = new HashSet<Face>();
            if (mesh == null || faces == null || faces.Length == 0) return result;

            var wings = WingedEdge.GetWingedEdges(mesh, oneWingPerFace: true);
            var wingByFace = new Dictionary<Face, WingedEdge>(wings.Count);
            for (int i = 0; i < wings.Count; i++)
                wingByFace[wings[i].face] = wings[i];

            for (int i = 0; i < faces.Length; i++)
            {
                var f = faces[i];
                if (f == null) continue;
                result.Add(f);
                if (!wingByFace.TryGetValue(f, out var start)) continue;

                var startEdge = ring && start.next != null ? start.next : start;
                WalkQuadLoop(startEdge, result);
                if (startEdge.next?.next != null)
                    WalkQuadLoop(startEdge.next.next, result);
            }
            return result;
        }

        private static void WalkQuadLoop(WingedEdge start, HashSet<Face> visited)
        {
            var cur = start.opposite;
            int guard = 0;
            while (cur != null && guard++ < 4096)
            {
                if (!visited.Add(cur.face)) break;
                if (cur.Count() != 4) break;
                cur = cur.next?.next?.opposite;
            }
        }

        public static HashSet<Face> GetFaceRingAndLoop(ProBuilderMesh mesh, Face[] faces)
        {
            var loop = GetFaceLoop(mesh, faces, ring: false);
            var ring = GetFaceLoop(mesh, faces, ring: true);
            loop.UnionWith(ring);
            return loop;
        }
    }
}
