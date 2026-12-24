using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    public static class HandleUtility
    {
        public static Quaternion GetRotation(ProBuilderMesh mesh, IEnumerable<int> indices)
        {
            if (mesh == null || indices == null) return Quaternion.identity;
            var pos = mesh.positionsInternal;
            var normals = mesh.normalsInternal;
            Vector3 avgN = Vector3.zero;
            int count = 0;
            foreach (int idx in indices)
            {
                if (normals != null && (uint)idx < (uint)normals.Length)
                {
                    avgN += normals[idx];
                    count++;
                }
            }
            if (count == 0 || avgN.sqrMagnitude < 1e-8f)
                return mesh.transform != null ? mesh.transform.rotation : Quaternion.identity;
            avgN = mesh.transform.TransformDirection(avgN.normalized);
            Vector3 up = Mathf.Abs(Vector3.Dot(avgN, Vector3.up)) < 0.99f ? Vector3.up : Vector3.forward;
            return Quaternion.LookRotation(avgN, up);
        }

        public static Quaternion GetFaceRotation(ProBuilderMesh mesh, HandleOrientation orientation, IEnumerable<Face> faces)
        {
            if (mesh == null) return Quaternion.identity;
            if (orientation == HandleOrientation.World) return Quaternion.identity;
            if (orientation == HandleOrientation.ActiveObject) return mesh.transform.rotation;
            if (faces == null) return mesh.transform.rotation;
            Face last = null;
            foreach (var f in faces) last = f;
            return last != null ? GetFaceRotation(mesh, last) : mesh.transform.rotation;
        }

        public static Quaternion GetFaceRotation(ProBuilderMesh mesh, Face face)
        {
            if (mesh == null || face == null) return Quaternion.identity;
            var ntb = Math.NormalTangentBitangent(mesh, face);
            if (ntb.normal.sqrMagnitude < 1e-8f)
                return mesh.transform.rotation;
            Vector3 fwd = mesh.transform.TransformDirection(ntb.normal).normalized;
            Vector3 up = mesh.transform.TransformDirection(ntb.bitangent).normalized;
            if (up.sqrMagnitude < 1e-8f) up = Vector3.up;
            return Quaternion.LookRotation(fwd, up);
        }

        public static Quaternion GetEdgeRotation(ProBuilderMesh mesh, HandleOrientation orientation, IEnumerable<Edge> edges)
        {
            if (mesh == null) return Quaternion.identity;
            if (orientation == HandleOrientation.World) return Quaternion.identity;
            if (orientation == HandleOrientation.ActiveObject) return mesh.transform.rotation;
            if (edges == null) return mesh.transform.rotation;
            Edge last = Edge.Empty;
            foreach (var e in edges) last = e;
            return last.IsValid() ? GetEdgeRotation(mesh, last) : mesh.transform.rotation;
        }

        public static Quaternion GetEdgeRotation(ProBuilderMesh mesh, Edge edge)
        {
            if (mesh == null || !edge.IsValid()) return Quaternion.identity;
            var pos = mesh.positionsInternal;
            if (pos == null || (uint)edge.a >= (uint)pos.Length || (uint)edge.b >= (uint)pos.Length)
                return mesh.transform.rotation;
            Vector3 dir = mesh.transform.TransformDirection(pos[edge.b] - pos[edge.a]);
            if (dir.sqrMagnitude < 1e-8f) return mesh.transform.rotation;
            dir.Normalize();
            Vector3 up = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) < 0.99f ? Vector3.up : Vector3.right;
            return Quaternion.LookRotation(dir, up);
        }

        public static Quaternion GetVertexRotation(ProBuilderMesh mesh, HandleOrientation orientation, IEnumerable<int> vertices)
        {
            if (mesh == null) return Quaternion.identity;
            if (orientation == HandleOrientation.World) return Quaternion.identity;
            if (orientation == HandleOrientation.ActiveObject) return mesh.transform.rotation;
            if (vertices == null) return mesh.transform.rotation;
            int last = -1;
            foreach (var v in vertices) last = v;
            return last >= 0 ? GetVertexRotation(mesh, last) : mesh.transform.rotation;
        }

        public static Quaternion GetVertexRotation(ProBuilderMesh mesh, int vertex)
        {
            if (mesh == null) return Quaternion.identity;
            var normals = mesh.normalsInternal;
            if (normals == null || (uint)vertex >= (uint)normals.Length)
                return mesh.transform.rotation;
            Vector3 n = mesh.transform.TransformDirection(normals[vertex]);
            if (n.sqrMagnitude < 1e-8f) return mesh.transform.rotation;
            n.Normalize();
            Vector3 up = Mathf.Abs(Vector3.Dot(n, Vector3.up)) < 0.99f ? Vector3.up : Vector3.forward;
            return Quaternion.LookRotation(n, up);
        }
    }
}
