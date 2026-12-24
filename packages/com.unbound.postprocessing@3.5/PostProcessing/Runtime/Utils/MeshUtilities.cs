using System;
using System.Collections.Generic;

namespace UnityEngine.Rendering.PostProcessing
{
    static class MeshUtilities
    {
        static readonly Dictionary<PrimitiveType, Mesh> s_Primitives = new Dictionary<PrimitiveType, Mesh>();
        static readonly Dictionary<Type, PrimitiveType> s_ColliderPrimitives = new Dictionary<Type, PrimitiveType>
        {
            { typeof(BoxCollider), PrimitiveType.Cube },
            { typeof(SphereCollider), PrimitiveType.Sphere },
            { typeof(CapsuleCollider), PrimitiveType.Capsule }
        };

        internal static Mesh GetColliderMesh(Collider collider)
        {
            var type = collider.GetType();
            if (type == typeof(MeshCollider))
                return ((MeshCollider)collider).sharedMesh;

            if (s_ColliderPrimitives.TryGetValue(type, out var primType))
                return GetPrimitive(primType);

            return null;
        }

        internal static Mesh GetPrimitive(PrimitiveType primitiveType)
        {
            if (!s_Primitives.TryGetValue(primitiveType, out var mesh) || mesh == null)
            {
                var go = GameObject.CreatePrimitive(primitiveType);
                mesh = go.GetComponent<MeshFilter>().sharedMesh;
                RuntimeUtilities.Destroy(go);
                s_Primitives[primitiveType] = mesh;
            }
            return mesh;
        }
    }
}
