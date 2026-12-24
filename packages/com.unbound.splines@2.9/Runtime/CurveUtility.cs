using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    [Serializable]
    public struct DistanceToInterpolation
    {
        public float Distance;
        public float T;

        internal static readonly DistanceToInterpolation Invalid = new DistanceToInterpolation { Distance = -1f, T = -1f };
    }

    public static class CurveUtility
    {
        internal const int DefaultLutResolution = 30;
        private const int TempLutResolution = 24;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 EvaluatePosition(BezierCurve curve, float t)
        {
            t = math.clamp(t, 0f, 1f);
            float u = 1f - t;
            float u2 = u * u;
            float t2 = t * t;
            return (u2 * u) * curve.P0
                 + (3f * u2 * t) * curve.P1
                 + (3f * u * t2) * curve.P2
                 + (t2 * t) * curve.P3;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 EvaluateTangent(BezierCurve curve, float t)
        {
            t = math.clamp(t, 0f, 1f);
            float u = 1f - t;
            return (3f * u * u) * (curve.P1 - curve.P0)
                 + (6f * u * t) * (curve.P2 - curve.P1)
                 + (3f * t * t) * (curve.P3 - curve.P2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 EvaluateAcceleration(BezierCurve curve, float t)
        {
            t = math.clamp(t, 0f, 1f);
            float u = 1f - t;
            return (6f * u) * (curve.P2 - 2f * curve.P1 + curve.P0)
                 + (6f * t) * (curve.P3 - 2f * curve.P2 + curve.P1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float EvaluateCurvature(BezierCurve curve, float t)
        {
            t = math.clamp(t, 0f, 1f);
            float3 first = EvaluateTangent(curve, t);
            float speedSq = math.lengthsq(first);
            if (speedSq <= 1e-12f)
                return 0f;

            float3 second = EvaluateAcceleration(curve, t);
            float crossMag = math.length(math.cross(first, second));
            float denom = speedSq * math.sqrt(speedSq);
            if (denom <= 1e-12f || float.IsNaN(crossMag) || float.IsNaN(denom))
                return 0f;

            return crossMag / denom;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float ApproximateLength(BezierCurve curve)
        {
            float chord = math.distance(curve.P0, curve.P3);
            float poly = math.distance(curve.P0, curve.P1)
                       + math.distance(curve.P1, curve.P2)
                       + math.distance(curve.P2, curve.P3);
            return 0.5f * (chord + poly);
        }

        public static float CalculateLength(BezierCurve curve, int resolution = 30)
        {
            int steps = math.max(1, resolution);
            float length = 0f;
            float3 prev = curve.P0;
            float inv = 1f / steps;

            for (int i = 1; i <= steps; i++)
            {
                float3 cur = EvaluatePosition(curve, i * inv);
                length += math.distance(prev, cur);
                prev = cur;
            }

            return length;
        }

        public static void CalculateCurveLengths(BezierCurve curve, DistanceToInterpolation[] lookupTable)
        {
            if (lookupTable == null || lookupTable.Length == 0)
                return;

            int count = lookupTable.Length;
            lookupTable[0] = new DistanceToInterpolation { Distance = 0f, T = 0f };
            if (count == 1)
                return;

            float inv = 1f / (count - 1);
            float3 prev = curve.P0;
            float total = 0f;

            for (int i = 1; i < count; i++)
            {
                float t = i * inv;
                float3 cur = EvaluatePosition(curve, t);
                total += math.distance(prev, cur);
                lookupTable[i] = new DistanceToInterpolation { Distance = total, T = t };
                prev = cur;
            }
        }

        public static void CalculateCurveLengths(BezierCurve curve, NativeArray<DistanceToInterpolation> lookupTable)
        {
            int count = lookupTable.Length;
            if (count == 0)
                return;

            lookupTable[0] = new DistanceToInterpolation { Distance = 0f, T = 0f };
            if (count == 1)
                return;

            float inv = 1f / (count - 1);
            float3 prev = curve.P0;
            float total = 0f;

            for (int i = 1; i < count; i++)
            {
                float t = i * inv;
                float3 cur = EvaluatePosition(curve, t);
                total += math.distance(prev, cur);
                lookupTable[i] = new DistanceToInterpolation { Distance = total, T = t };
                prev = cur;
            }
        }

        internal static void CalculateCurveLengthsSlice(
            BezierCurve curve,
            NativeArray<DistanceToInterpolation> buffer,
            int offset,
            int count)
        {
            if (count <= 0)
                return;

            buffer[offset] = new DistanceToInterpolation { Distance = 0f, T = 0f };
            if (count == 1)
                return;

            float inv = 1f / (count - 1);
            float3 prev = curve.P0;
            float total = 0f;

            for (int i = 1; i < count; i++)
            {
                float t = i * inv;
                float3 cur = EvaluatePosition(curve, t);
                total += math.distance(prev, cur);
                buffer[offset + i] = new DistanceToInterpolation { Distance = total, T = t };
                prev = cur;
            }
        }

        public static float GetDistanceToInterpolation(BezierCurve curve, float distance)
        {
            if (distance <= 0f)
                return 0f;

            const int segments = TempLutResolution - 1;
            const float inv = 1f / segments;
            float3 prev = curve.P0;
            float prevDist = 0f;
            float prevT = 0f;

            for (int i = 1; i <= segments; i++)
            {
                float t = i * inv;
                float3 cur = EvaluatePosition(curve, t);
                float nextDist = prevDist + math.distance(prev, cur);
                if (distance <= nextDist)
                {
                    float span = nextDist - prevDist;
                    float alpha = span > 1e-8f ? (distance - prevDist) / span : 0f;
                    return math.lerp(prevT, t, math.saturate(alpha));
                }
                prev = cur;
                prevDist = nextDist;
                prevT = t;
            }

            return 1f;
        }

        public static float GetDistanceToInterpolation<T>(T lut, float distance)
            where T : IReadOnlyList<DistanceToInterpolation>
        {
            if (lut == null)
                return 0f;

            int count = lut.Count;
            if (count <= 1 || distance <= 0f)
                return 0f;

            float total = lut[count - 1].Distance;
            if (distance >= total)
                return 1f;

            int lo = 0;
            int hi = count - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (lut[mid].Distance <= distance)
                    lo = mid;
                else
                    hi = mid;
            }

            var a = lut[lo];
            var b = lut[hi];
            float span = b.Distance - a.Distance;
            if (span <= 1e-8f)
                return a.T;
            return math.lerp(a.T, b.T, math.saturate((distance - a.Distance) / span));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float GetDistanceToInterpolationArray(DistanceToInterpolation[] lut, float distance)
        {
            if (lut == null)
                return 0f;

            int count = lut.Length;
            if (count <= 1 || distance <= 0f)
                return 0f;

            if (distance >= lut[count - 1].Distance)
                return 1f;

            int lo = 0;
            int hi = count - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (lut[mid].Distance <= distance)
                    lo = mid;
                else
                    hi = mid;
            }

            DistanceToInterpolation a = lut[lo];
            DistanceToInterpolation b = lut[hi];
            float span = b.Distance - a.Distance;
            if (span <= 1e-8f)
                return a.T;
            return math.lerp(a.T, b.T, math.saturate((distance - a.Distance) / span));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float GetDistanceToInterpolationNative(
            NativeArray<DistanceToInterpolation> buffer,
            int offset,
            int count,
            float distance)
        {
            if (count <= 1 || distance <= 0f)
                return 0f;

            if (distance >= buffer[offset + count - 1].Distance)
                return 1f;

            int lo = 0;
            int hi = count - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (buffer[offset + mid].Distance <= distance)
                    lo = mid;
                else
                    hi = mid;
            }

            DistanceToInterpolation a = buffer[offset + lo];
            DistanceToInterpolation b = buffer[offset + hi];
            float span = b.Distance - a.Distance;
            if (span <= 1e-8f)
                return a.T;
            return math.lerp(a.T, b.T, math.saturate((distance - a.Distance) / span));
        }

        public static void Split(BezierCurve curve, float t, out BezierCurve left, out BezierCurve right)
        {
            t = math.clamp(t, 0f, 1f);
            float3 a = math.lerp(curve.P0, curve.P1, t);
            float3 b = math.lerp(curve.P1, curve.P2, t);
            float3 c = math.lerp(curve.P2, curve.P3, t);

            float3 d = math.lerp(a, b, t);
            float3 e = math.lerp(b, c, t);
            float3 f = math.lerp(d, e, t);

            left = new BezierCurve(curve.P0, a, d, f);
            right = new BezierCurve(f, e, c, curve.P3);
        }

        public static float3 GetNearestPoint(BezierCurve curve, Ray ray, int resolution = 16)
        {
            GetNearestPoint(curve, ray, out float3 position, out _, resolution);
            return position;
        }

        public static float GetNearestPoint(
            BezierCurve curve,
            Ray ray,
            out float3 position,
            out float interpolation,
            int resolution = 16)
        {
            int steps = math.max(1, resolution);
            float3 ro = ray.origin;
            float3 rd = ray.direction;

            float bestDistSq = float.MaxValue;
            float bestT = 0f;
            float3 bestPos = curve.P0;

            float inv = 1f / steps;
            float3 prev = curve.P0;
            float prevT = 0f;

            for (int i = 1; i <= steps; i++)
            {
                float curT = i * inv;
                float3 cur = EvaluatePosition(curve, curT);
                var (rayPt, segPt) = SplineMath.RayLineNearestPoint(ro, rd, prev, cur, out _, out float segParam);
                float dSq = math.lengthsq(segPt - rayPt);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestT = math.lerp(prevT, curT, segParam);
                    bestPos = segPt;
                }
                prev = cur;
                prevT = curT;
            }

            // Local iterative refinement so even resolution == 1 converges accurately
            float halfWindow = 0.5f * inv;
            for (int iter = 0; iter < 5; iter++)
            {
                float tStart = math.max(0f, bestT - halfWindow);
                float tEnd = math.min(1f, bestT + halfWindow);
                const int subSteps = 4;
                float subStep = (tEnd - tStart) / subSteps;
                if (subStep <= 1e-6f)
                    break;

                float3 pA = EvaluatePosition(curve, tStart);
                float tA = tStart;
                for (int s = 1; s <= subSteps; s++)
                {
                    float tB = s == subSteps ? tEnd : tStart + s * subStep;
                    float3 pB = EvaluatePosition(curve, tB);
                    var (rayPt, segPt) = SplineMath.RayLineNearestPoint(ro, rd, pA, pB, out _, out float segParam);
                    float dSq = math.lengthsq(segPt - rayPt);
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        bestT = math.lerp(tA, tB, segParam);
                        bestPos = segPt;
                    }
                    pA = pB;
                    tA = tB;
                }
                halfWindow *= 0.35f;
            }

            // Re-evaluate exact point on curve at converged parameter
            bestT = math.clamp(bestT, 0f, 1f);
            float3 exactPos = EvaluatePosition(curve, bestT);
            float3 exactDiff = exactPos - ro;
            float rdLenSq = math.lengthsq(rd);
            float rayParam = rdLenSq > 1e-12f ? math.max(0f, math.dot(exactDiff, rd) / rdLenSq) : 0f;
            float exactDist = math.distance(exactPos, ro + rd * rayParam);

            position = exactPos;
            interpolation = bestT;
            return exactDist;
        }

        internal static float GetNearestPointToPoint(
            BezierCurve curve,
            float3 point,
            out float3 position,
            out float interpolation,
            int resolution = 4,
            int iterations = 2)
        {
            int steps = math.max(1, resolution);
            int iters = math.max(1, iterations);

            float bestDistSq = float.MaxValue;
            float bestT = 0f;

            float inv = 1f / steps;
            float3 prev = curve.P0;
            float prevT = 0f;

            for (int i = 1; i <= steps; i++)
            {
                float curT = i * inv;
                float3 cur = EvaluatePosition(curve, curT);
                float3 segPt = SplineMath.PointLineNearestPoint(point, prev, cur, out float segParam);
                float dSq = math.lengthsq(point - segPt);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestT = math.lerp(prevT, curT, segParam);
                }
                prev = cur;
                prevT = curT;
            }

            float halfWindow = inv;
            for (int iter = 0; iter < iters; iter++)
            {
                float tStart = math.max(0f, bestT - halfWindow);
                float tEnd = math.min(1f, bestT + halfWindow);
                const int subSteps = 4;
                float subStep = (tEnd - tStart) / subSteps;
                if (subStep <= 1e-6f)
                    break;

                float3 pA = EvaluatePosition(curve, tStart);
                float tA = tStart;
                for (int s = 1; s <= subSteps; s++)
                {
                    float tB = s == subSteps ? tEnd : tStart + s * subStep;
                    float3 pB = EvaluatePosition(curve, tB);
                    float3 segPt = SplineMath.PointLineNearestPoint(point, pA, pB, out float segParam);
                    float dSq = math.lengthsq(point - segPt);
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        bestT = math.lerp(tA, tB, segParam);
                    }
                    pA = pB;
                    tA = tB;
                }
                halfWindow *= 0.35f;
            }

            // 2 Newton-Raphson polishing steps on f(t) = dot(B(t) - P, B'(t)) = 0
            bestT = math.clamp(bestT, 0f, 1f);
            float3 curPos = EvaluatePosition(curve, bestT);
            bestDistSq = math.lengthsq(curPos - point);
            for (int n = 0; n < 3; n++)
            {
                float3 d = curPos - point;
                float3 v = EvaluateTangent(curve, bestT);
                float3 a = EvaluateAcceleration(curve, bestT);
                float f = math.dot(d, v);
                float df = math.dot(v, v) + math.dot(d, a);
                if (math.abs(df) <= 1e-10f)
                    break;
                float candidateT = math.clamp(bestT - f / df, 0f, 1f);
                float3 candidatePos = EvaluatePosition(curve, candidateT);
                float candidateDistSq = math.lengthsq(candidatePos - point);
                if (candidateDistSq <= bestDistSq)
                {
                    bestT = candidateT;
                    curPos = candidatePos;
                    bestDistSq = candidateDistSq;
                }
                else
                {
                    break;
                }
            }

            position = curPos;
            interpolation = bestT;
            return math.sqrt(bestDistSq);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float3 EvaluateSafeUnitTangent(BezierCurve curve, float t)
        {
            float3 tan = EvaluateTangent(curve, t);
            float lenSq = math.lengthsq(tan);
            if (lenSq > 1e-10f)
                return tan * math.rsqrt(lenSq);

            // Offset slightly away from degenerate endpoint tangent
            float shiftedT = t < 0.5f ? math.min(1f, t + 1e-3f) : math.max(0f, t - 1e-3f);
            tan = EvaluateTangent(curve, shiftedT);
            lenSq = math.lengthsq(tan);
            if (lenSq > 1e-10f)
                return tan * math.rsqrt(lenSq);

            float3 chord = curve.P3 - curve.P0;
            lenSq = math.lengthsq(chord);
            if (lenSq > 1e-10f)
                return chord * math.rsqrt(lenSq);

            return new float3(0f, 0f, 1f);
        }

        /// <summary>
        /// Computes double-reflection Rotation Minimizing Frame (RMF) up-vectors (Wang et al. 2008)
        /// with linear twist distribution so endpoints match startUp and endUp.
        /// </summary>
        internal static void EvaluateUpVectors(BezierCurve curve, float3 startUp, float3 endUp, float3[] upVectors)
        {
            if (upVectors == null || upVectors.Length == 0)
                return;

            int count = upVectors.Length;
            float3 t0 = EvaluateSafeUnitTangent(curve, 0f);
            float3 r = MathUtility.Orthogonalize(startUp, t0);
            upVectors[0] = r;

            if (count == 1)
                return;

            float inv = 1f / (count - 1);
            float3 xPrev = curve.P0;
            float3 tPrev = t0;

            for (int i = 1; i < count; i++)
            {
                float t = i * inv;
                float3 xCur = EvaluatePosition(curve, t);
                float3 tCur = EvaluateSafeUnitTangent(curve, t);

                float3 v1 = xCur - xPrev;
                float c1 = math.dot(v1, v1);
                float3 rL = r;
                float3 tL = tPrev;
                if (c1 > 1e-12f)
                {
                    float invC1 = 2f / c1;
                    rL = r - (invC1 * math.dot(v1, r)) * v1;
                    tL = tPrev - (invC1 * math.dot(v1, tPrev)) * v1;
                }

                float3 v2 = tCur - tL;
                float c2 = math.dot(v2, v2);
                if (c2 > 1e-12f)
                    r = rL - (2f / c2 * math.dot(v2, rL)) * v2;
                else
                    r = rL;

                r = MathUtility.Orthogonalize(r, tCur);
                upVectors[i] = r;

                xPrev = xCur;
                tPrev = tCur;
            }

            // Linearly distribute endpoint twist from RMF end frame to desired endUp
            float3 tEnd = EvaluateSafeUnitTangent(curve, 1f);
            float3 targetEndUp = MathUtility.Orthogonalize(endUp, tEnd);
            float3 rEnd = upVectors[count - 1];
            float cosA = math.clamp(math.dot(rEnd, targetEndUp), -1f, 1f);
            float sinA = math.dot(math.cross(rEnd, targetEndUp), tEnd);
            float twist = math.atan2(sinA, cosA);

            if (math.abs(twist) > 1e-6f)
            {
                for (int i = 1; i < count; i++)
                {
                    float ratio = i * inv;
                    float3 tCur = EvaluateSafeUnitTangent(curve, ratio);
                    upVectors[i] = MathUtility.SafeNormalize(
                        MathUtility.RotateAroundAxis(upVectors[i], tCur, twist * ratio),
                        upVectors[i]);
                }
            }
        }

        internal static void EvaluateUpVectorsNative(
            BezierCurve curve,
            float3 startUp,
            float3 endUp,
            NativeArray<float3> buffer,
            int offset,
            int count)
        {
            if (count <= 0)
                return;

            float3 t0 = EvaluateSafeUnitTangent(curve, 0f);
            float3 r = MathUtility.Orthogonalize(startUp, t0);
            buffer[offset] = r;

            if (count == 1)
                return;

            float inv = 1f / (count - 1);
            float3 xPrev = curve.P0;
            float3 tPrev = t0;

            for (int i = 1; i < count; i++)
            {
                float t = i * inv;
                float3 xCur = EvaluatePosition(curve, t);
                float3 tCur = EvaluateSafeUnitTangent(curve, t);

                float3 v1 = xCur - xPrev;
                float c1 = math.dot(v1, v1);
                float3 rL = r;
                float3 tL = tPrev;
                if (c1 > 1e-12f)
                {
                    float invC1 = 2f / c1;
                    rL = r - (invC1 * math.dot(v1, r)) * v1;
                    tL = tPrev - (invC1 * math.dot(v1, tPrev)) * v1;
                }

                float3 v2 = tCur - tL;
                float c2 = math.dot(v2, v2);
                if (c2 > 1e-12f)
                    r = rL - (2f / c2 * math.dot(v2, rL)) * v2;
                else
                    r = rL;

                r = MathUtility.Orthogonalize(r, tCur);
                buffer[offset + i] = r;

                xPrev = xCur;
                tPrev = tCur;
            }

            float3 tEnd = EvaluateSafeUnitTangent(curve, 1f);
            float3 targetEndUp = MathUtility.Orthogonalize(endUp, tEnd);
            float3 rEnd = buffer[offset + count - 1];
            float cosA = math.clamp(math.dot(rEnd, targetEndUp), -1f, 1f);
            float sinA = math.dot(math.cross(rEnd, targetEndUp), tEnd);
            float twist = math.atan2(sinA, cosA);

            if (math.abs(twist) > 1e-6f)
            {
                for (int i = 1; i < count; i++)
                {
                    float ratio = i * inv;
                    float3 tCur = EvaluateSafeUnitTangent(curve, ratio);
                    float3 curUp = buffer[offset + i];
                    buffer[offset + i] = MathUtility.SafeNormalize(
                        MathUtility.RotateAroundAxis(curUp, tCur, twist * ratio),
                        curUp);
                }
            }
        }

        /// <summary>
        /// Zero-alloc single-point RMF evaluation when up-vector LUT is not cached.
        /// </summary>
        internal static float3 EvaluateUpVector(BezierCurve curve, float t, float3 startUp, float3 endUp)
        {
            t = math.clamp(t, 0f, 1f);
            const int steps = DefaultLutResolution - 1;
            const float inv = 1f / steps;

            float3 t0 = EvaluateSafeUnitTangent(curve, 0f);
            float3 r = MathUtility.Orthogonalize(startUp, t0);
            if (t <= 0f)
                return r;

            float scaled = t * steps;
            int targetIdx = math.min((int)math.floor(scaled), steps - 1);
            float frac = scaled - targetIdx;

            float3 xPrev = curve.P0;
            float3 tPrev = t0;
            float3 upA = r;
            float3 upB = r;
            float3 tanA = t0;
            float3 tanB = t0;

            for (int i = 1; i <= steps; i++)
            {
                float ti = i * inv;
                float3 xCur = EvaluatePosition(curve, ti);
                float3 tCur = EvaluateSafeUnitTangent(curve, ti);

                float3 v1 = xCur - xPrev;
                float c1 = math.dot(v1, v1);
                float3 rL = r;
                float3 tL = tPrev;
                if (c1 > 1e-12f)
                {
                    float invC1 = 2f / c1;
                    rL = r - (invC1 * math.dot(v1, r)) * v1;
                    tL = tPrev - (invC1 * math.dot(v1, tPrev)) * v1;
                }

                float3 v2 = tCur - tL;
                float c2 = math.dot(v2, v2);
                if (c2 > 1e-12f)
                    r = rL - (2f / c2 * math.dot(v2, rL)) * v2;
                else
                    r = rL;

                r = MathUtility.Orthogonalize(r, tCur);

                if (i == targetIdx)
                {
                    upA = r;
                    tanA = tCur;
                }
                if (i == targetIdx + 1)
                {
                    upB = r;
                    tanB = tCur;
                }

                xPrev = xCur;
                tPrev = tCur;
            }

            float3 tEnd = EvaluateSafeUnitTangent(curve, 1f);
            float3 targetEndUp = MathUtility.Orthogonalize(endUp, tEnd);
            float cosA = math.clamp(math.dot(r, targetEndUp), -1f, 1f);
            float sinA = math.dot(math.cross(r, targetEndUp), tEnd);
            float twist = math.atan2(sinA, cosA);

            if (math.abs(twist) > 1e-6f)
            {
                float ratioA = targetIdx * inv;
                float ratioB = (targetIdx + 1) * inv;
                upA = MathUtility.RotateAroundAxis(upA, tanA, twist * ratioA);
                upB = MathUtility.RotateAroundAxis(upB, tanB, twist * ratioB);
            }

            return MathUtility.SafeNormalize(math.lerp(upA, upB, frac), upA);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float3 SampleUpVectorLut(float3[] lut, float t)
        {
            int count = lut.Length;
            if (count == 0)
                return new float3(0f, 1f, 0f);
            if (count == 1 || t <= 0f)
                return lut[0];
            if (t >= 1f)
                return lut[count - 1];

            float scaled = t * (count - 1);
            int idx = (int)scaled;
            if (idx >= count - 1)
                return lut[count - 1];
            float frac = scaled - idx;
            return MathUtility.SafeNormalize(math.lerp(lut[idx], lut[idx + 1], frac), lut[idx]);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float3 SampleUpVectorNativeLut(NativeArray<float3> buffer, int offset, int count, float t)
        {
            if (count <= 0)
                return new float3(0f, 1f, 0f);
            if (count == 1 || t <= 0f)
                return buffer[offset];
            if (t >= 1f)
                return buffer[offset + count - 1];

            float scaled = t * (count - 1);
            int idx = (int)scaled;
            if (idx >= count - 1)
                return buffer[offset + count - 1];
            float frac = scaled - idx;
            float3 a = buffer[offset + idx];
            float3 b = buffer[offset + idx + 1];
            return MathUtility.SafeNormalize(math.lerp(a, b, frac), a);
        }
    }
}
