using UnityEngine;

namespace UnityEngine.U2D
{
    public class SplineUtility
    {
        public static float SlopeAngle(Vector2 start, Vector2 end)
        {
            Vector2 dir = start - end;
            dir.Normalize();
            float angle = Vector2.Angle(Vector2.up, dir);
            if (angle == 0f)
                return 0f;
            float sign = dir.x > 0f ? 1f : -1f;
            return angle * sign;
        }

        public static void CalculateTangents(
            Vector3 point,
            Vector3 prevPoint,
            Vector3 nextPoint,
            Vector3 forward,
            float scale,
            out Vector3 rightTangent,
            out Vector3 leftTangent)
        {
            Vector3 v1 = (prevPoint - point).normalized;
            Vector3 v2 = (nextPoint - point).normalized;
            Vector3 v3 = v1 + v2;
            Vector3 cross = forward;

            if (prevPoint != nextPoint)
            {
                float colinear = Mathf.Abs(
                    v1.x * v2.y - v1.y * v2.x +
                    v1.x * v2.z - v1.z * v2.x +
                    v1.y * v2.z - v1.z * v2.y);

                if (colinear < 0.01f)
                {
                    rightTangent = v2 * scale;
                    leftTangent = v1 * scale;
                    return;
                }

                cross = Vector3.Cross(v1, v2);
            }

            rightTangent = Vector3.Cross(cross, v3).normalized * scale;
            leftTangent = -rightTangent;
        }

        internal static int NextIndex(int index, int pointCount)
        {
            return Mod(index + 1, pointCount);
        }

        internal static int PreviousIndex(int index, int pointCount)
        {
            return Mod(index - 1, pointCount);
        }

        internal static int Mod(int x, int m)
        {
            int r = x % m;
            return r < 0 ? r + m : r;
        }
    }
}
