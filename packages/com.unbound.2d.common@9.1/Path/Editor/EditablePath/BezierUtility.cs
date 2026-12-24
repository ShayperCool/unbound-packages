using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal static class BezierUtility
    {
        public static Vector3 BezierPoint(Vector3 startPosition, Vector3 startTangent, Vector3 endTangent, Vector3 endPosition, float t)
        {
            float s = 1f - t;
            float s2 = s * s;
            float t2 = t * t;
            return s2 * s * startPosition
                 + 3f * s2 * t * startTangent
                 + 3f * s * t2 * endTangent
                 + t2 * t * endPosition;
        }

        public static Vector3 ClosestPointOnCurve(
            Vector3 point,
            Vector3 startPosition,
            Vector3 endPosition,
            Vector3 startTangent,
            Vector3 endTangent,
            out float t)
        {
            const int samples = 32;
            float bestT = 0f;
            Vector3 bestPt = startPosition;
            float bestDistSq = (point - startPosition).sqrMagnitude;

            for (int i = 1; i <= samples; i++)
            {
                float curT = i / (float)samples;
                Vector3 curPt = BezierPoint(startPosition, startTangent, endTangent, endPosition, curT);
                float d2 = (point - curPt).sqrMagnitude;
                if (d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    bestT = curT;
                    bestPt = curPt;
                }
            }

            t = bestT;
            return bestPt;
        }
    }
}
