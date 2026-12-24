// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Globalization;
using UnityEngine;

namespace UnityEngine.Polybrush
{
    public struct RndVec3 : IEquatable<RndVec3>
    {
        const float k_Resolution = 0.0001f;
        const float k_InvResolution = 10000f;

        internal float x;
        internal float y;
        internal float z;

        internal RndVec3(Vector3 vector)
        {
            x = vector.x;
            y = vector.y;
            z = vector.z;
        }

        public bool Equals(RndVec3 p)
        {
            return Mathf.Abs(x - p.x) < k_Resolution &&
                   Mathf.Abs(y - p.y) < k_Resolution &&
                   Mathf.Abs(z - p.z) < k_Resolution;
        }

        public bool Equals(Vector3 p)
        {
            return Mathf.Abs(x - p.x) < k_Resolution &&
                   Mathf.Abs(y - p.y) < k_Resolution &&
                   Mathf.Abs(z - p.z) < k_Resolution;
        }

        public override bool Equals(object b)
        {
            if (b is RndVec3 rv)
                return Equals(rv);
            if (b is Vector3 v3)
                return Equals(v3);
            return false;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hx = Mathf.RoundToInt(x * k_InvResolution);
                int hy = Mathf.RoundToInt(y * k_InvResolution);
                int hz = Mathf.RoundToInt(z * k_InvResolution);
                int hash = 27;
                hash = (hash * 29) + hx;
                hash = (hash * 29) + hy;
                hash = (hash * 29) + hz;
                return hash;
            }
        }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "{{{0:F2}, {1:F2}, {2:F2}}}", x, y, z);
        }

        public static implicit operator Vector3(RndVec3 p)
        {
            return new Vector3(p.x, p.y, p.z);
        }

        public static implicit operator RndVec3(Vector3 p)
        {
            return new RndVec3(p);
        }
    }
}
