// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEngine.Polybrush
{
    internal static class BoundsUtility
    {
        internal struct SphereBounds
        {
            internal Vector3 position;
            internal float radius;

            internal SphereBounds(Vector3 p, float r)
            {
                position = p;
                radius = r;
            }

            internal bool Intersects(SphereBounds other)
            {
                float maxDist = radius + other.radius;
                return Math.SqrDistance(position, other.position) <= maxDist * maxDist;
            }
        }

        internal static bool GetSphereBounds(GameObject go, out SphereBounds bounds)
        {
            bounds = default;
            if (go == null)
                return false;

            Bounds combined = default;
            bool hasBounds = false;

            var renderers = go.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null)
                    continue;

                if (!hasBounds)
                {
                    combined = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(r.bounds);
                }
            }

            if (!hasBounds)
            {
                var filters = go.GetComponentsInChildren<MeshFilter>();
                for (int i = 0; i < filters.Length; i++)
                {
                    var mf = filters[i];
                    if (mf == null || mf.sharedMesh == null)
                        continue;

                    Bounds localBounds = mf.sharedMesh.bounds;
                    Vector3 worldCenter = mf.transform.TransformPoint(localBounds.center);
                    Vector3 ext = Vector3.Scale(localBounds.extents, mf.transform.lossyScale);
                    ext = new Vector3(Mathf.Abs(ext.x), Mathf.Abs(ext.y), Mathf.Abs(ext.z));
                    var worldBounds = new Bounds(worldCenter, ext * 2f);

                    if (!hasBounds)
                    {
                        combined = worldBounds;
                        hasBounds = true;
                    }
                    else
                    {
                        combined.Encapsulate(worldBounds);
                    }
                }
            }

            if (!hasBounds)
            {
                bounds = new SphereBounds(go.transform.position, 0.5f);
                return false;
            }

            bounds = new SphereBounds(combined.center, combined.extents.magnitude);
            return true;
        }
    }
}
