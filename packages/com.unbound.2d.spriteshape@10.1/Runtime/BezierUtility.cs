using UnityEngine;

namespace UnityEngine.U2D
{
    public static class BezierUtility
    {
        public static Vector3 BezierPoint(
            Vector3 startRightTangent,
            Vector3 startPosition,
            Vector3 endPosition,
            Vector3 endLeftTangent,
            float t)
        {
            float s = 1f - t;
            float s2 = s * s;
            float t2 = t * t;
            float b0 = s2 * s;
            float b1 = 3f * s2 * t;
            float b2 = 3f * s * t2;
            float b3 = t2 * t;
            return new Vector3(
                b0 * startPosition.x + b1 * startRightTangent.x + b2 * endLeftTangent.x + b3 * endPosition.x,
                b0 * startPosition.y + b1 * startRightTangent.y + b2 * endLeftTangent.y + b3 * endPosition.y,
                b0 * startPosition.z + b1 * startRightTangent.z + b2 * endLeftTangent.z + b3 * endPosition.z);
        }

        internal static float EstimateCurveLength(
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector3 p3,
            int samples = 16)
        {
            float len = 0f;
            Vector3 prev = p0;
            float inv = 1f / samples;
            for (int i = 1; i <= samples; i++)
            {
                Vector3 cur = BezierPoint(p1, p0, p3, p2, i * inv);
                len += Vector3.Distance(prev, cur);
                prev = cur;
            }
            return len;
        }

        internal static Vector3 ClosestPointOnCurve(
            Vector3 point,
            Vector3 startPosition,
            Vector3 endPosition,
            Vector3 startTangent,
            Vector3 endTangent,
            out float t)
        {
            const int coarseSteps = 24;
            float bestT = 0f;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i <= coarseSteps; i++)
            {
                float candidateT = i / (float)coarseSteps;
                Vector3 sample = BezierPoint(startTangent, startPosition, endPosition, endTangent, candidateT);
                float dSq = (sample - point).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestT = candidateT;
                }
            }

            // Refine around bestT with ternary/golden-like shrinking search (zero-alloc)
            float step = 1f / coarseSteps;
            for (int iter = 0; iter < 12; iter++)
            {
                float tLeft = Mathf.Clamp01(bestT - step * 0.5f);
                float tRight = Mathf.Clamp01(bestT + step * 0.5f);
                float dLeft = (BezierPoint(startTangent, startPosition, endPosition, endTangent, tLeft) - point).sqrMagnitude;
                float dRight = (BezierPoint(startTangent, startPosition, endPosition, endTangent, tRight) - point).sqrMagnitude;

                if (dLeft < bestDistSq)
                {
                    bestDistSq = dLeft;
                    bestT = tLeft;
                }
                if (dRight < bestDistSq)
                {
                    bestDistSq = dRight;
                    bestT = tRight;
                }
                step *= 0.5f;
            }

            t = bestT;
            return BezierPoint(startTangent, startPosition, endPosition, endTangent, bestT);
        }

        internal static Vector3 ClosestPointOnCurveByX(
            float targetX,
            Vector3 startPosition,
            Vector3 endPosition,
            Vector3 startTangent,
            Vector3 endTangent,
            out float t,
            out float distX)
        {
            const int coarseSteps = 32;
            float bestT = 0f;
            float bestDx = float.MaxValue;

            for (int i = 0; i <= coarseSteps; i++)
            {
                float ct = i / (float)coarseSteps;
                Vector3 s = BezierPoint(startTangent, startPosition, endPosition, endTangent, ct);
                float dx = Mathf.Abs(s.x - targetX);
                if (dx < bestDx)
                {
                    bestDx = dx;
                    bestT = ct;
                }
            }

            float step = 1f / coarseSteps;
            for (int iter = 0; iter < 12; iter++)
            {
                float tL = Mathf.Clamp01(bestT - step * 0.5f);
                float tR = Mathf.Clamp01(bestT + step * 0.5f);
                float dxL = Mathf.Abs(BezierPoint(startTangent, startPosition, endPosition, endTangent, tL).x - targetX);
                float dxR = Mathf.Abs(BezierPoint(startTangent, startPosition, endPosition, endTangent, tR).x - targetX);
                if (dxL < bestDx) { bestDx = dxL; bestT = tL; }
                if (dxR < bestDx) { bestDx = dxR; bestT = tR; }
                step *= 0.5f;
            }

            t = bestT;
            distX = bestDx;
            return BezierPoint(startTangent, startPosition, endPosition, endTangent, bestT);
        }
    }
}
