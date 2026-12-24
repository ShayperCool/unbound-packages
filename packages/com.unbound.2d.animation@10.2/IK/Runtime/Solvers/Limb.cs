using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace UnityEngine.U2D.IK
{
    [MovedFrom("UnityEngine.Experimental.U2D.IK")]
    public static class Limb
    {
        public static bool Solve(Vector3 targetPosition, float[] lengths, Vector3[] positions, ref float[] outAngles)
        {
            if (lengths == null || lengths.Length < 2 ||
                positions == null || positions.Length < 3 ||
                outAngles == null || outAngles.Length < 2)
            {
                return false;
            }

            float l0 = lengths[0];
            float l1 = lengths[1];
            if (!float.IsFinite(l0) || !float.IsFinite(l1) || l0 <= 0f || l1 <= 0f)
                return false;

            float dx = targetPosition.x - positions[0].x;
            float dy = targetPosition.y - positions[0].y;
            float dz = targetPosition.z - positions[0].z;
            float distSq = dx * dx + dy * dy + dz * dz;
            if (!float.IsFinite(distSq))
            {
                outAngles[0] = 0f;
                outAngles[1] = 0f;
                return false;
            }
            float dist = MathF.Sqrt(distSq);

            float maxReach = l0 + l1;
            float minReach = MathF.Abs(l0 - l1);

            if (dist >= maxReach || dist < minReach || dist <= 1e-6f)
            {
                outAngles[0] = 0f;
                outAngles[1] = 0f;
                return true;
            }

            float l0Sq = l0 * l0;
            float l1Sq = l1 * l1;

            float cosAlpha = (l0Sq + distSq - l1Sq) / (2f * l0 * dist);
            if (cosAlpha > 1f) cosAlpha = 1f;
            else if (cosAlpha < -1f) cosAlpha = -1f;

            float cosBeta = (distSq - l0Sq - l1Sq) / (2f * l0 * l1);
            if (cosBeta > 1f) cosBeta = 1f;
            else if (cosBeta < -1f) cosBeta = -1f;

            const float radToDeg = 57.295779513f;
            outAngles[0] = Mathf.Acos(cosAlpha) * radToDeg;
            outAngles[1] = Mathf.Acos(cosBeta) * radToDeg;
            return true;
        }
    }
}
