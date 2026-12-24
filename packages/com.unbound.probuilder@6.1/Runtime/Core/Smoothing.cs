using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    public static class Smoothing
    {
        internal const int smoothingGroupNone = 0;
        internal const int smoothRangeMin = 1;
        internal const int smoothRangeMax = 24;
        internal const int hardRangeMin = 25;
        internal const int hardRangeMax = 42;

        public static int GetUnusedSmoothingGroup(ProBuilderMesh mesh)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            var used = new HashSet<int>();
            var faces = mesh.facesInternal;
            if (faces != null)
            {
                for (int i = 0; i < faces.Length; i++)
                    used.Add(faces[i].smoothingGroup);
            }
            for (int g = smoothRangeMin; g <= smoothRangeMax; g++)
                if (!used.Contains(g)) return g;
            int next = hardRangeMax + 1;
            while (used.Contains(next)) next++;
            return next;
        }

        public static bool IsSmooth(int index)
        {
            return index > smoothingGroupNone && (index < hardRangeMin || index > hardRangeMax);
        }

        public static void ApplySmoothingGroups(ProBuilderMesh mesh, IEnumerable<Face> faces, float angleThreshold)
        {
            if (mesh == null || faces == null)
                return;

            float clampedThreshold = Mathf.Clamp(angleThreshold, 0f, 89.999f);
            float cosThreshold = Mathf.Cos(clampedThreshold * Mathf.Deg2Rad);

            var faceList = new List<Face>();
            foreach (var f in faces)
            {
                if (f != null)
                {
                    f.smoothingGroup = smoothingGroupNone;
                    faceList.Add(f);
                }
            }
            if (faceList.Count < 2)
                return;

            var faceNormals = new Dictionary<Face, Vector3>(faceList.Count);
            for (int i = 0; i < faceList.Count; i++)
                faceNormals[faceList[i]] = Math.Normal(mesh, faceList[i]);

            var wings = WingedEdge.GetWingedEdges(mesh, faceList);
            var adjacency = new Dictionary<Face, List<Face>>(faceList.Count);
            for (int i = 0; i < wings.Count; i++)
            {
                var w = wings[i];
                if (w.opposite == null || w.face == w.opposite.face) continue;
                if (!faceNormals.TryGetValue(w.face, out var n1) || !faceNormals.TryGetValue(w.opposite.face, out var n2))
                    continue;

                if (Vector3.Dot(n1, n2) > cosThreshold)
                {
                    if (!adjacency.TryGetValue(w.face, out var list1))
                    {
                        list1 = new List<Face>(4);
                        adjacency[w.face] = list1;
                    }
                    if (!list1.Contains(w.opposite.face))
                        list1.Add(w.opposite.face);
                }
            }

            var visited = new HashSet<Face>();
            var queue = new Queue<Face>();
            int nextGroup = smoothRangeMin;

            for (int i = 0; i < faceList.Count; i++)
            {
                var start = faceList[i];
                if (visited.Contains(start) || !adjacency.ContainsKey(start))
                    continue;

                int group = nextGroup++;
                if (nextGroup > smoothRangeMax && nextGroup <= hardRangeMax)
                    nextGroup = hardRangeMax + 1;

                visited.Add(start);
                queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    var cur = queue.Dequeue();
                    cur.smoothingGroup = group;
                    if (adjacency.TryGetValue(cur, out var neighbors))
                    {
                        for (int j = 0; j < neighbors.Count; j++)
                        {
                            var nb = neighbors[j];
                            if (visited.Add(nb))
                                queue.Enqueue(nb);
                        }
                    }
                }
            }
        }
    }
}
