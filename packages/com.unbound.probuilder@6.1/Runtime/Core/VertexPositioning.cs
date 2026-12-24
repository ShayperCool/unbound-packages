using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    public static class VertexPositioning
    {
        private static readonly List<int> s_CoincidentScratch = new List<int>(64);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetStaticCaches()
        {
            s_CoincidentScratch.Clear();
        }

        public static Vector3[] VerticesInWorldSpace(this ProBuilderMesh mesh)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            var pos = mesh.positionsInternal;
            if (pos == null) return Array.Empty<Vector3>();
            var res = new Vector3[pos.Length];
            var t = mesh.transform;
            for (int i = 0; i < pos.Length; i++)
                res[i] = t.TransformPoint(pos[i]);
            return res;
        }

        public static void TranslateVerticesInWorldSpace(this ProBuilderMesh mesh, int[] indexes, Vector3 offset)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (indexes == null || indexes.Length == 0) return;
            Vector3 localOffset = mesh.transform.InverseTransformVector(offset);
            TranslateVertices(mesh, (IEnumerable<int>)indexes, localOffset);
        }

        public static void TranslateVertices(this ProBuilderMesh mesh, IEnumerable<int> indexes, Vector3 offset)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (indexes == null) return;
            mesh.GetCoincidentVertices(indexes, s_CoincidentScratch);
            TranslateVerticesInternal(mesh, s_CoincidentScratch, offset);
        }

        public static void TranslateVertices(this ProBuilderMesh mesh, IEnumerable<Edge> edges, Vector3 offset)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (edges == null) return;
            mesh.GetCoincidentVertices(edges, s_CoincidentScratch);
            TranslateVerticesInternal(mesh, s_CoincidentScratch, offset);
        }

        public static void TranslateVertices(this ProBuilderMesh mesh, IEnumerable<Face> faces, Vector3 offset)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (faces == null) return;
            mesh.GetCoincidentVertices(faces, s_CoincidentScratch);
            TranslateVerticesInternal(mesh, s_CoincidentScratch, offset);
        }

        private static void TranslateVerticesInternal(ProBuilderMesh mesh, List<int> indexes, Vector3 offset)
        {
            var pos = mesh.positionsInternal;
            if (pos == null) return;
            for (int i = 0; i < indexes.Count; i++)
            {
                int idx = indexes[i];
                if ((uint)idx < (uint)pos.Length)
                    pos[idx] += offset;
            }
            var m = mesh.mesh;
            if (m != null && m.vertexCount == pos.Length)
            {
                m.vertices = pos;
                m.RecalculateBounds();
            }
        }

        public static void SetSharedVertexPosition(this ProBuilderMesh mesh, int sharedVertexHandle, Vector3 position)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            var shared = mesh.sharedVerticesInternal;
            var pos = mesh.positionsInternal;
            if (shared == null || pos == null || (uint)sharedVertexHandle >= (uint)shared.Length)
                return;

            var group = shared[sharedVertexHandle];
            if (group == null || group.arrayInternal == null) return;
            var arr = group.arrayInternal;
            for (int i = 0; i < arr.Length; i++)
            {
                int idx = arr[i];
                if ((uint)idx < (uint)pos.Length)
                    pos[idx] = position;
            }
            var m = mesh.mesh;
            if (m != null && m.vertexCount == pos.Length)
            {
                m.vertices = pos;
                m.RecalculateBounds();
            }
        }
    }
}
