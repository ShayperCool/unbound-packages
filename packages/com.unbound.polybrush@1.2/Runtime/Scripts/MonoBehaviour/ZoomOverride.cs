// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEngine.Polybrush
{
    internal class ZoomOverride : MonoBehaviour
    {
        protected PolyMesh mesh;
        protected float[] weights;
        protected float normalizedStrength;

        internal virtual void OnEnable()
        {
            hideFlags = HideFlags.HideAndDontSave | HideFlags.HideInInspector;

            var existing = GetComponents<ZoomOverride>();
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null && existing[i] != this)
                {
                    if (Application.isPlaying)
                        Destroy(existing[i]);
                    else
                        DestroyImmediate(existing[i]);
                }
            }
        }

        internal virtual void SetMesh(PolyMesh polyMesh)
        {
            if (ReferenceEquals(mesh, polyMesh))
                return;
            mesh = polyMesh;
        }

        internal virtual void SetWeights(float[] vertexWeights, float strength)
        {
            weights = vertexWeights;
            normalizedStrength = strength;
        }

        internal bool HasFrameBounds()
        {
            return mesh != null && mesh.vertices != null && mesh.vertices.Length > 0;
        }

        internal Bounds OnGetFrameBounds()
        {
            if (mesh == null || mesh.vertices == null || mesh.vertices.Length == 0)
                return new Bounds(transform.position, Vector3.one);

            var verts = mesh.vertices;
            bool hasWeighted = false;
            Bounds bounds = default;

            if (weights != null && weights.Length == verts.Length)
            {
                for (int i = 0; i < verts.Length; i++)
                {
                    if (weights[i] > 0.0001f)
                    {
                        Vector3 wp = transform.TransformPoint(verts[i]);
                        if (!hasWeighted)
                        {
                            bounds = new Bounds(wp, Vector3.zero);
                            hasWeighted = true;
                        }
                        else
                        {
                            bounds.Encapsulate(wp);
                        }
                    }
                }
            }

            if (!hasWeighted)
            {
                bounds = new Bounds(transform.TransformPoint(verts[0]), Vector3.zero);
                for (int i = 1; i < verts.Length; i++)
                    bounds.Encapsulate(transform.TransformPoint(verts[i]));
            }

            if (bounds.size.sqrMagnitude < 1e-4f)
                bounds.Expand(0.25f);

            return bounds;
        }
    }
}
