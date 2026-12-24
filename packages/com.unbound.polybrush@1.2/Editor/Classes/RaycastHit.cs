// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEditor.Polybrush
{
    internal class PolyRaycastHit
    {
        internal float distance;
        internal Vector3 position;
        internal Vector3 normal;
        internal int triangle;

        internal PolyRaycastHit(float distance, Vector3 position, Vector3 normal, int triangle)
        {
            this.distance = distance;
            this.position = position;
            this.normal = normal;
            this.triangle = triangle;
        }

        public override string ToString()
        {
            return $"PolyRaycastHit(dist={distance:F3}, pos={position}, normal={normal}, tri={triangle})";
        }
    }
}
