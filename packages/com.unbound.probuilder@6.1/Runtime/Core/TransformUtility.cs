using System;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    public static class TransformUtility
    {
        public static Vertex TransformVertex(this Transform transform, Vertex vertex)
        {
            if (vertex == null) throw new ArgumentNullException(nameof(vertex));
            var v = new Vertex(vertex);
            if (transform == null) return v;

            if (vertex.HasArrays(MeshArrays.Position))
                v.position = transform.TransformPoint(vertex.position);
            if (vertex.HasArrays(MeshArrays.Normal))
                v.normal = transform.TransformDirection(vertex.normal).normalized;
            if (vertex.HasArrays(MeshArrays.Tangent))
            {
                var t = transform.TransformDirection(new Vector3(vertex.tangent.x, vertex.tangent.y, vertex.tangent.z)).normalized;
                v.tangent = new Vector4(t.x, t.y, t.z, vertex.tangent.w);
            }
            return v;
        }

        public static Vertex InverseTransformVertex(this Transform transform, Vertex vertex)
        {
            if (vertex == null) throw new ArgumentNullException(nameof(vertex));
            var v = new Vertex(vertex);
            if (transform == null) return v;

            if (vertex.HasArrays(MeshArrays.Position))
                v.position = transform.InverseTransformPoint(vertex.position);
            if (vertex.HasArrays(MeshArrays.Normal))
                v.normal = transform.InverseTransformDirection(vertex.normal).normalized;
            if (vertex.HasArrays(MeshArrays.Tangent))
            {
                var t = transform.InverseTransformDirection(new Vector3(vertex.tangent.x, vertex.tangent.y, vertex.tangent.z)).normalized;
                v.tangent = new Vector4(t.x, t.y, t.z, vertex.tangent.w);
            }
            return v;
        }
    }
}
