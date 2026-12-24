using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    public static class SplineUtility
    {
        public const float DefaultTension = 1f / 3f;
        public const float CatmullRomTension = 0.5f;
        public const int PickResolutionMin = 2;
        public const int PickResolutionDefault = 4;
        public const int PickResolutionMax = 64;
        public const int DrawResolutionDefault = 10;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetCurveCount<T>(this T spline) where T : ISpline
        {
            if (spline == null)
                return 0;
            int count = spline.Count;
            if (count <= 1)
                return 0;
            return spline.Closed ? count : count - 1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsCurveEmpty<T>(T spline, int curveIndex) where T : ISpline
        {
            if (spline is Spline || spline is NativeSpline)
                return false;
            if (spline is IHasEmptyCurves empty && empty.EmptyCurves != null)
            {
                var list = empty.EmptyCurves;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] == curveIndex)
                        return true;
                }
            }
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int SplineToCurveT<T>(this T spline, float splineT, out float curveT) where T : ISpline
        {
            if (spline is Spline managedSpline)
                return managedSpline.SplineToCurveTFast(splineT, out curveT);

            if (spline is NativeSpline nativeSpline)
                return nativeSpline.SplineToCurveTFast(splineT, out curveT);

            if (spline == null || spline.Count <= 1)
            {
                curveT = 0f;
                return 0;
            }

            int curveCount = spline.GetCurveCount();
            float totalLength = spline.GetLength();
            float targetDistance = math.clamp(splineT, 0f, 1f) * totalLength;

            if (targetDistance <= 0f || totalLength <= 1e-12f)
            {
                curveT = 0f;
                for (int i = 0; i < curveCount; i++)
                {
                    if (!IsCurveEmpty(spline, i))
                        return i;
                }
                return 0;
            }

            float accumulated = 0f;
            int lastNonEmpty = 0;

            for (int i = 0; i < curveCount; i++)
            {
                if (IsCurveEmpty(spline, i))
                    continue;

                lastNonEmpty = i;
                float segLen = spline.GetCurveLength(i);
                if (targetDistance <= accumulated + segLen)
                {
                    curveT = spline.GetCurveInterpolation(i, targetDistance - accumulated);
                    return i;
                }
                accumulated += segLen;
            }

            curveT = 1f;
            return lastNonEmpty;
        }

        public static float CurveToSplineT<T>(this T spline, float curve) where T : ISpline
        {
            if (spline == null || spline.Count <= 1)
                return 0f;

            int curveCount = spline.GetCurveCount();
            if (curve <= 0f)
                return 0f;
            if (curve >= curveCount)
                return 1f;

            int wholeIndex = math.clamp((int)math.floor(curve), 0, curveCount - 1);
            float localT = math.clamp(curve - wholeIndex, 0f, 1f);

            if (spline is NativeSpline nativeSpline)
                return nativeSpline.CurveToSplineTFast(wholeIndex, localT);
            if (spline is Spline managedSpline)
                return managedSpline.CurveToSplineTFast(wholeIndex, localT);

            float totalLength = spline.GetLength();
            if (totalLength <= 1e-12f)
                return 0f;

            float dist = 0f;
            for (int i = 0; i < wholeIndex; i++)
            {
                if (!IsCurveEmpty(spline, i))
                    dist += spline.GetCurveLength(i);
            }

            if (!IsCurveEmpty(spline, wholeIndex) && localT > 0f)
            {
                BezierCurve c = spline.GetCurve(wholeIndex);
                CurveUtility.Split(c, localT, out BezierCurve left, out _);
                dist += CurveUtility.CalculateLength(left, 16);
            }

            return math.clamp(dist / totalLength, 0f, 1f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Evaluate<T>(
            this T spline,
            float t,
            out float3 position,
            out float3 tangent,
            out float3 upVector) where T : ISpline
        {
            if (spline is Spline managedSpline)
                return managedSpline.EvaluateFast(t, out position, out tangent, out upVector);
            if (spline is NativeSpline nativeSpline)
                return nativeSpline.EvaluateFast(t, out position, out tangent, out upVector);

            if (spline == null || spline.Count < 1)
            {
                position = float3.zero;
                tangent = float3.zero;
                upVector = new float3(0f, 1f, 0f);
                return false;
            }

            if (spline.Count == 1)
            {
                BezierKnot k0 = spline[0];
                position = k0.Position;
                tangent = float3.zero;
                upVector = math.rotate(k0.Rotation, new float3(0f, 1f, 0f));
                return true;
            }

            int curveIndex = SplineToCurveT(spline, t, out float curveT);
            BezierCurve curve = spline.GetCurve(curveIndex);
            position = CurveUtility.EvaluatePosition(curve, curveT);
            tangent = CurveUtility.EvaluateTangent(curve, curveT);
            upVector = spline.GetCurveUpVector(curveIndex, curveT);
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 EvaluatePosition<T>(this T spline, float t) where T : ISpline
        {
            if (spline == null || spline.Count < 1)
                return float3.zero;
            if (spline.Count == 1)
                return spline[0].Position;

            int curveIndex = SplineToCurveT(spline, t, out float curveT);
            return CurveUtility.EvaluatePosition(spline.GetCurve(curveIndex), curveT);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 EvaluateTangent<T>(this T spline, float t) where T : ISpline
        {
            if (spline == null || spline.Count < 2)
                return float3.zero;

            int curveIndex = SplineToCurveT(spline, t, out float curveT);
            return CurveUtility.EvaluateTangent(spline.GetCurve(curveIndex), curveT);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 EvaluateAcceleration<T>(this T spline, float t) where T : ISpline
        {
            if (spline == null || spline.Count < 2)
                return float3.zero;

            int curveIndex = SplineToCurveT(spline, t, out float curveT);
            return CurveUtility.EvaluateAcceleration(spline.GetCurve(curveIndex), curveT);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float EvaluateCurvature<T>(this T spline, float t) where T : ISpline
        {
            if (spline == null || spline.Count < 2)
                return 0f;

            int curveIndex = SplineToCurveT(spline, t, out float curveT);
            return CurveUtility.EvaluateCurvature(spline.GetCurve(curveIndex), curveT);
        }

        public static float3 EvaluateCurvatureCenter<T>(this T spline, float t) where T : ISpline
        {
            if (spline == null || spline.Count < 2)
                return float3.zero;

            int curveIndex = SplineToCurveT(spline, t, out float curveT);
            BezierCurve curve = spline.GetCurve(curveIndex);
            float3 pos = CurveUtility.EvaluatePosition(curve, curveT);
            float3 vel = CurveUtility.EvaluateTangent(curve, curveT);
            float3 acc = CurveUtility.EvaluateAcceleration(curve, curveT);

            float speedSq = math.lengthsq(vel);
            if (speedSq <= 1e-12f)
                return pos;

            float3 binormal = math.cross(vel, acc);
            float crossMag = math.length(binormal);
            if (crossMag <= 1e-12f)
                return pos;

            float curvature = crossMag / (speedSq * math.sqrt(speedSq));
            if (curvature <= 1e-8f)
                return pos;

            float3 principalNormal = math.normalize(math.cross(binormal, vel));
            return pos + principalNormal * (1f / curvature);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 EvaluateUpVector<T>(this T spline, float t) where T : ISpline
        {
            if (spline == null || spline.Count < 1)
                return new float3(0f, 1f, 0f);
            if (spline.Count == 1)
                return math.rotate(spline[0].Rotation, new float3(0f, 1f, 0f));

            int curveIndex = SplineToCurveT(spline, t, out float curveT);
            return spline.GetCurveUpVector(curveIndex, curveT);
        }

        public static float3 CalculateUpVector<T>(this T spline, float t) where T : ISpline
        {
            if (spline == null || spline.Count < 1)
                return new float3(0f, 1f, 0f);
            if (spline.Count == 1)
                return math.rotate(spline[0].Rotation, new float3(0f, 1f, 0f));

            int curveIndex = SplineToCurveT(spline, t, out float curveT);
            int nextIndex = (curveIndex + 1) % spline.Count;
            BezierKnot a = spline[curveIndex];
            BezierKnot b = spline[nextIndex];
            float3 startUp = math.rotate(a.Rotation, new float3(0f, 1f, 0f));
            float3 endUp = math.rotate(b.Rotation, new float3(0f, 1f, 0f));
            return CurveUtility.EvaluateUpVector(spline.GetCurve(curveIndex), curveT, startUp, endUp);
        }

        public static float CalculateLength<T>(this T spline, float4x4 transform) where T : ISpline
        {
            if (spline == null || spline.Count < 2)
                return 0f;

            if (MathUtility.All(transform, float4x4.identity))
                return spline.GetLength();

            int curveCount = spline.GetCurveCount();
            float total = 0f;
            for (int i = 0; i < curveCount; i++)
            {
                if (IsCurveEmpty(spline, i))
                    continue;
                total += CurveUtility.CalculateLength(spline.GetCurve(i).Transform(transform));
            }
            return total;
        }

        public static Bounds GetBounds<T>(this T spline) where T : ISpline
        {
            return GetBounds(spline, float4x4.identity);
        }

        public static Bounds GetBounds<T>(this T spline, float4x4 transform) where T : ISpline
        {
            if (spline == null || spline.Count == 0)
                return new Bounds(Vector3.zero, Vector3.zero);

            bool isIdentity = MathUtility.All(transform, float4x4.identity);
            float3 firstPos = isIdentity ? spline[0].Position : math.transform(transform, spline[0].Position);
            float3 minPt = firstPos;
            float3 maxPt = firstPos;

            int curveCount = spline.GetCurveCount();
            if (curveCount == 0)
                return new Bounds((Vector3)firstPos, Vector3.zero);

            const int samplesPerCurve = 16;
            const float inv = 1f / samplesPerCurve;

            for (int i = 0; i < curveCount; i++)
            {
                if (IsCurveEmpty(spline, i))
                    continue;

                BezierCurve curve = spline.GetCurve(i);
                if (!isIdentity)
                    curve = curve.Transform(transform);

                minPt = math.min(minPt, curve.P0);
                maxPt = math.max(maxPt, curve.P0);
                minPt = math.min(minPt, curve.P3);
                maxPt = math.max(maxPt, curve.P3);

                for (int s = 1; s < samplesPerCurve; s++)
                {
                    float3 p = CurveUtility.EvaluatePosition(curve, s * inv);
                    minPt = math.min(minPt, p);
                    maxPt = math.max(maxPt, p);
                }
            }

            float3 center = 0.5f * (minPt + maxPt);
            float3 size = maxPt - minPt;
            return new Bounds((Vector3)center, (Vector3)size);
        }

        public static float GetNormalizedInterpolation<T>(T spline, float t, PathIndexUnit originalPathUnit)
            where T : ISpline
        {
            return ConvertIndexUnit(spline, t, originalPathUnit, PathIndexUnit.Normalized);
        }

        public static float ConvertIndexUnit<T>(this T spline, float t, PathIndexUnit targetPathUnit)
            where T : ISpline
        {
            return ConvertIndexUnit(spline, t, PathIndexUnit.Normalized, targetPathUnit);
        }

        public static float ConvertIndexUnit<T>(
            this T spline,
            float value,
            PathIndexUnit fromPathUnit,
            PathIndexUnit targetPathUnit) where T : ISpline
        {
            if (fromPathUnit == targetPathUnit || spline == null || spline.Count <= 1)
                return value;

            // Step 1: convert fromPathUnit -> Normalized
            float normalized;
            switch (fromPathUnit)
            {
                case PathIndexUnit.Normalized:
                    normalized = value;
                    break;
                case PathIndexUnit.Distance:
                {
                    float len = spline.GetLength();
                    normalized = len > 1e-12f ? value / len : 0f;
                    break;
                }
                case PathIndexUnit.Knot:
                {
                    int curveCount = spline.GetCurveCount();
                    if (spline.Closed && curveCount > 0)
                    {
                        float rev = math.floor(value / curveCount);
                        float rem = value - rev * curveCount;
                        normalized = rev + CurveToSplineT(spline, rem);
                    }
                    else
                    {
                        normalized = CurveToSplineT(spline, value);
                    }
                    break;
                }
                default:
                    normalized = value;
                    break;
            }

            // Step 2: convert Normalized -> targetPathUnit
            switch (targetPathUnit)
            {
                case PathIndexUnit.Normalized:
                    return normalized;
                case PathIndexUnit.Distance:
                    return normalized * spline.GetLength();
                case PathIndexUnit.Knot:
                {
                    int curveCount = spline.GetCurveCount();
                    if (spline.Closed && curveCount > 0)
                    {
                        float rev = math.floor(normalized);
                        float rem = normalized - rev;
                        int ci = SplineToCurveT(spline, rem, out float ct);
                        return rev * curveCount + ci + ct;
                    }
                    else
                    {
                        int ci = SplineToCurveT(spline, math.clamp(normalized, 0f, 1f), out float ct);
                        return ci + ct;
                    }
                }
                default:
                    return normalized;
            }
        }

        public static float GetNearestPoint<T>(
            T spline,
            float3 point,
            out float3 nearest,
            out float t,
            int resolution = PickResolutionDefault,
            int iterations = 2) where T : ISpline
        {
            nearest = float3.zero;
            t = 0f;
            if (spline == null || spline.Count == 0)
                return float.PositiveInfinity;

            if (spline.Count == 1)
            {
                nearest = spline[0].Position;
                t = 0f;
                return math.distance(point, nearest);
            }

            int res = math.clamp(resolution, 1, PickResolutionMax);
            int iters = math.clamp(iterations, 1, 8);
            int curveCount = spline.GetCurveCount();

            float bestDistSq = float.PositiveInfinity;
            float3 bestPos = spline[0].Position;
            int bestCurve = 0;
            float bestCurveT = 0f;

            // Seed bestDistSq from curve endpoints so AABB pruning immediately rejects distant curves
            for (int i = 0; i < curveCount; i++)
            {
                if (IsCurveEmpty(spline, i))
                    continue;

                BezierCurve curve = spline.GetCurve(i);
                float d0Sq = math.distancesq(point, curve.P0);
                if (d0Sq < bestDistSq)
                {
                    bestDistSq = d0Sq;
                    bestPos = curve.P0;
                    bestCurve = i;
                    bestCurveT = 0f;
                }
                float d3Sq = math.distancesq(point, curve.P3);
                if (d3Sq < bestDistSq)
                {
                    bestDistSq = d3Sq;
                    bestPos = curve.P3;
                    bestCurve = i;
                    bestCurveT = 1f;
                }
            }

            for (int i = 0; i < curveCount; i++)
            {
                if (IsCurveEmpty(spline, i))
                    continue;

                BezierCurve curve = spline.GetCurve(i);

                // Exact convex-hull AABB lower bound: any point on cubic Bezier lies inside AABB(P0..P3)
                float3 bMin = math.min(math.min(curve.P0, curve.P1), math.min(curve.P2, curve.P3));
                float3 bMax = math.max(math.max(curve.P0, curve.P1), math.max(curve.P2, curve.P3));
                float3 closestBoxPt = math.clamp(point, bMin, bMax);
                if (math.distancesq(point, closestBoxPt) >= bestDistSq)
                    continue;

                float dist = CurveUtility.GetNearestPointToPoint(curve, point, out float3 candPos, out float candT, res, iters);
                float distSq = dist * dist;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestPos = candPos;
                    bestCurve = i;
                    bestCurveT = candT;
                }
            }

            nearest = bestPos;
            t = CurveToSplineT(spline, bestCurve + bestCurveT);
            return math.sqrt(bestDistSq);
        }

        public static float GetNearestPoint<T>(
            T spline,
            Ray ray,
            out float3 nearest,
            out float t,
            int resolution = PickResolutionDefault,
            int iterations = 2) where T : ISpline
        {
            nearest = float3.zero;
            t = 0f;
            if (spline == null || spline.Count == 0)
                return float.PositiveInfinity;

            if (spline.Count == 1)
            {
                nearest = spline[0].Position;
                t = 0f;
                float3 ro = ray.origin;
                float3 rd = ray.direction;
                float rdLenSq = math.lengthsq(rd);
                float param = rdLenSq > 1e-12f ? math.max(0f, math.dot(nearest - ro, rd) / rdLenSq) : 0f;
                return math.distance(nearest, ro + rd * param);
            }

            int res = math.clamp(resolution, 1, PickResolutionMax);
            int curveCount = spline.GetCurveCount();

            float bestDist = float.PositiveInfinity;
            float3 bestPos = spline[0].Position;
            int bestCurve = 0;
            float bestCurveT = 0f;

            for (int i = 0; i < curveCount; i++)
            {
                if (IsCurveEmpty(spline, i))
                    continue;

                BezierCurve curve = spline.GetCurve(i);
                float dist = CurveUtility.GetNearestPoint(curve, ray, out float3 candPos, out float candT, res);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestPos = candPos;
                    bestCurve = i;
                    bestCurveT = candT;
                }
            }

            nearest = bestPos;
            t = CurveToSplineT(spline, bestCurve + bestCurveT);
            return bestDist;
        }

        public static float3 GetPointAtLinearDistance<T>(
            this T spline,
            float fromT,
            float relativeDistance,
            out float resultPointT) where T : ISpline
        {
            if (spline == null || spline.Count == 0)
            {
                resultPointT = 0f;
                return float3.zero;
            }

            bool closed = spline.Closed;
            float startT = closed ? (fromT - math.floor(fromT)) : math.clamp(fromT, 0f, 1f);
            float3 startPos = EvaluatePosition(spline, startT);
            if (math.abs(relativeDistance) <= 1e-6f || spline.Count == 1)
            {
                resultPointT = startT;
                return startPos;
            }

            float targetDist = math.abs(relativeDistance);
            float dir = math.sign(relativeDistance);
            float totalLen = spline.GetLength();
            if (totalLen <= 1e-8f)
            {
                resultPointT = startT;
                return startPos;
            }

            float stepT = math.max(0.002f, math.min(0.05f, targetDist / (totalLen * 4f)));
            float curT = startT;
            float3 prevPos = startPos;
            float maxTravel = closed ? 1f : 1f;
            float traveled = 0f;

            for (int step = 0; step < 512; step++)
            {
                float nextT = curT + dir * stepT;
                if (!closed)
                {
                    if (nextT >= 1f)
                    {
                        float3 endPos = EvaluatePosition(spline, 1f);
                        if (math.distance(startPos, endPos) < targetDist)
                        {
                            resultPointT = 1f;
                            return endPos;
                        }
                        nextT = 1f;
                    }
                    else if (nextT <= 0f)
                    {
                        float3 beginPos = EvaluatePosition(spline, 0f);
                        if (math.distance(startPos, beginPos) < targetDist)
                        {
                            resultPointT = 0f;
                            return beginPos;
                        }
                        nextT = 0f;
                    }
                }
                else
                {
                    traveled += stepT;
                    if (traveled > maxTravel)
                        break;
                }

                float evalNextT = closed ? (nextT - math.floor(nextT)) : nextT;
                float3 nextPos = EvaluatePosition(spline, evalNextT);
                float d = math.distance(startPos, nextPos);
                if (d >= targetDist)
                {
                    // Bisect in unwrapped parameter space so seam crossings stay continuous
                    float lo = curT;
                    float hi = nextT;
                    for (int b = 0; b < 14; b++)
                    {
                        float mid = 0.5f * (lo + hi);
                        float evalMid = closed ? (mid - math.floor(mid)) : mid;
                        float3 midPos = EvaluatePosition(spline, evalMid);
                        if (math.distance(startPos, midPos) < targetDist)
                            lo = mid;
                        else
                            hi = mid;
                    }
                    float finalUnwrapped = 0.5f * (lo + hi);
                    resultPointT = closed ? (finalUnwrapped - math.floor(finalUnwrapped)) : math.clamp(finalUnwrapped, 0f, 1f);
                    return EvaluatePosition(spline, resultPointT);
                }

                prevPos = nextPos;
                curT = nextT;
                if (!closed && (curT <= 0f || curT >= 1f))
                    break;
            }

            resultPointT = closed ? (curT - math.floor(curT)) : math.clamp(curT, 0f, 1f);
            return prevPos;
        }

        [Obsolete("Use GetSubdivisionCount instead.", false)]
        public static int GetSegmentCount(float length, int resolution)
        {
            return GetSubdivisionCount(length, resolution);
        }

        public static int GetSubdivisionCount(float length, int resolution)
        {
            return math.max(1, (int)math.ceil(math.sqrt(math.max(0f, length)) * math.max(1, resolution)));
        }

        public static float3 GetCatmullRomTangent(float3 previous, float3 next)
        {
            return GetAutoSmoothTangent(previous, next, CatmullRomTension);
        }

        public static float3 GetAutoSmoothTangent(float3 previous, float3 next, float tension = DefaultTension)
        {
            return (next - previous) * (0.5f * tension);
        }

        public static float3 GetAutoSmoothTangent(
            float3 previous,
            float3 current,
            float3 next,
            float tension = DefaultTension)
        {
            float dPrev = math.distance(current, previous);
            float dNext = math.distance(next, current);

            if (dNext <= 1e-6f)
                return float3.zero;
            if (dPrev <= 1e-6f)
                return (next - current) * (tension / 3f);

            float t1 = math.pow(dPrev, tension);
            float t2 = math.pow(dNext, tension);
            float denom = 3f * t1 * (t1 + t2);
            if (denom <= 1e-10f)
                return float3.zero;

            float3 v1 = current - previous;
            float3 v2 = next - current;
            return (t1 * t1 * v2 + t2 * t2 * v1) / denom;
        }

        public static BezierKnot GetAutoSmoothKnot(float3 position, float3 previous, float3 next)
        {
            return GetAutoSmoothKnot(position, previous, next, new float3(0f, 1f, 0f), DefaultTension);
        }

        public static BezierKnot GetAutoSmoothKnot(float3 position, float3 previous, float3 next, float3 normal)
        {
            return GetAutoSmoothKnot(position, previous, next, normal, DefaultTension);
        }

        public static BezierKnot GetAutoSmoothKnot(
            float3 position,
            float3 previous,
            float3 next,
            float3 normal,
            float tension = DefaultTension)
        {
            float3 worldTanOut = GetAutoSmoothTangent(previous, position, next, tension);
            float3 worldTanIn = GetAutoSmoothTangent(next, position, previous, tension);

            float outLen = math.length(worldTanOut);
            float inLen = math.length(worldTanIn);

            float3 forward;
            if (outLen > 1e-6f)
                forward = worldTanOut / outLen;
            else if (inLen > 1e-6f)
                forward = -(worldTanIn / inLen);
            else
                return new BezierKnot(position, float3.zero, float3.zero, quaternion.identity);

            float3 safeUp = MathUtility.Orthogonalize(normal, forward);
            quaternion rot = quaternion.LookRotationSafe(forward, safeUp);
            if (math.lengthsq(rot.value) <= 1e-12f || math.any(math.isnan(rot.value)))
                rot = quaternion.identity;

            quaternion invRot = math.inverse(rot);
            return new BezierKnot(
                position,
                math.rotate(invRot, worldTanIn),
                math.rotate(invRot, worldTanOut),
                rot);
        }

        public static int PreviousIndex<T>(this T spline, int index) where T : ISpline
        {
            if (spline == null || spline.Count == 0)
                return -1;
            int prev = index - 1;
            if (prev < 0)
                return spline.Closed ? spline.Count - 1 : 0;
            return prev;
        }

        public static int NextIndex<T>(this T spline, int index) where T : ISpline
        {
            if (spline == null || spline.Count == 0)
                return -1;
            int next = index + 1;
            if (next >= spline.Count)
                return spline.Closed ? 0 : spline.Count - 1;
            return next;
        }

        public static BezierKnot Previous<T>(this T spline, int index) where T : ISpline
        {
            return spline[PreviousIndex(spline, index)];
        }

        public static BezierKnot Next<T>(this T spline, int index) where T : ISpline
        {
            return spline[NextIndex(spline, index)];
        }

        public static Spline AddSpline<T>(this T container) where T : ISplineContainer
        {
            var spline = new Spline();
            AddSpline(container, spline);
            return spline;
        }

        public static void AddSpline<T>(this T container, Spline spline) where T : ISplineContainer
        {
            if (container == null)
                throw new ArgumentNullException(nameof(container));
            var list = new List<Spline>(container.Splines ?? Array.Empty<Spline>()) { spline ?? new Spline() };
            if (container is SplineContainer sc)
            {
                sc.SetSplinesSilent(list);
                SplineContainer.RaiseSplineAdded(sc, list.Count - 1);
            }
            else
            {
                container.Splines = list;
            }
        }

        public static bool RemoveSpline<T>(this T container, Spline spline) where T : ISplineContainer
        {
            if (container == null || container.Splines == null)
                return false;
            for (int i = 0; i < container.Splines.Count; i++)
            {
                if (ReferenceEquals(container.Splines[i], spline))
                    return RemoveSplineAt(container, i);
            }
            return false;
        }

        public static bool RemoveSplineAt<T>(this T container, int splineIndex) where T : ISplineContainer
        {
            if (container == null || container.Splines == null || splineIndex < 0 || splineIndex >= container.Splines.Count)
                return false;

            var list = new List<Spline>(container.Splines);
            list.RemoveAt(splineIndex);
            container.KnotLinkCollection?.SplineRemoved(splineIndex);
            if (container is SplineContainer sc)
            {
                sc.SetSplinesSilent(list);
                SplineContainer.RaiseSplineRemoved(sc, splineIndex);
            }
            else
            {
                container.Splines = list;
            }
            return true;
        }

        public static bool ReorderSpline<T>(this T container, int previousSplineIndex, int newSplineIndex)
            where T : ISplineContainer
        {
            if (container == null || container.Splines == null)
                return false;
            int count = container.Splines.Count;
            if (previousSplineIndex < 0 || previousSplineIndex >= count || newSplineIndex < 0 || newSplineIndex >= count)
                return false;
            if (previousSplineIndex == newSplineIndex)
                return true;

            var list = new List<Spline>(container.Splines);
            var moving = list[previousSplineIndex];
            list.RemoveAt(previousSplineIndex);
            list.Insert(newSplineIndex, moving);
            container.KnotLinkCollection?.SplineIndexChanged(previousSplineIndex, newSplineIndex);
            if (container is SplineContainer sc)
            {
                sc.SetSplinesSilent(list);
                SplineContainer.RaiseSplineReordered(sc, previousSplineIndex, newSplineIndex);
            }
            else
            {
                container.Splines = list;
            }
            return true;
        }

        public static bool AreKnotLinked(this ISplineContainer container, SplineKnotIndex knotA, SplineKnotIndex knotB)
        {
            if (container?.KnotLinkCollection == null)
                return false;
            if (!container.KnotLinkCollection.TryGetKnotLinks(knotA, out var links))
                return false;
            for (int i = 0; i < links.Count; i++)
            {
                if (links[i] == knotB)
                    return true;
            }
            return false;
        }

        public static void LinkKnots<T>(this T container, SplineKnotIndex knotA, SplineKnotIndex knotB)
            where T : ISplineContainer
        {
            if (container?.KnotLinkCollection == null)
                return;
            container.KnotLinkCollection.Link(knotA, knotB);
            SetLinkedKnotPosition(container, knotA);
        }

        public static void UnlinkKnots<T>(this T container, IReadOnlyList<SplineKnotIndex> knots)
            where T : ISplineContainer
        {
            if (container?.KnotLinkCollection == null || knots == null)
                return;
            for (int i = 0; i < knots.Count; i++)
                container.KnotLinkCollection.Unlink(knots[i]);
        }

        public static void CopyKnotLinks<T>(this T container, int srcSplineIndex, int destSplineIndex)
            where T : ISplineContainer
        {
            if (container?.KnotLinkCollection == null || container.Splines == null)
                return;
            if (srcSplineIndex < 0 || srcSplineIndex >= container.Splines.Count)
                return;
            if (destSplineIndex < 0 || destSplineIndex >= container.Splines.Count)
                return;

            int srcCount = container.Splines[srcSplineIndex].Count;
            int dstCount = container.Splines[destSplineIndex].Count;
            int n = math.min(srcCount, dstCount);
            for (int k = 0; k < n; k++)
            {
                var srcIdx = new SplineKnotIndex(srcSplineIndex, k);
                if (container.KnotLinkCollection.TryGetKnotLinks(srcIdx, out _))
                    container.KnotLinkCollection.Link(srcIdx, new SplineKnotIndex(destSplineIndex, k));
            }
        }

        public static void SetLinkedKnotPosition<T>(this T container, SplineKnotIndex index)
            where T : ISplineContainer
        {
            if (container?.KnotLinkCollection == null || container.Splines == null)
                return;
            if (index.Spline < 0 || index.Spline >= container.Splines.Count)
                return;
            var srcSpline = container.Splines[index.Spline];
            if (index.Knot < 0 || index.Knot >= srcSpline.Count)
                return;

            if (!container.KnotLinkCollection.TryGetKnotLinks(index, out var links))
                return;

            float3 targetPos = srcSpline[index.Knot].Position;
            for (int i = 0; i < links.Count; i++)
            {
                var lk = links[i];
                if (lk == index)
                    continue;
                if (lk.Spline < 0 || lk.Spline >= container.Splines.Count)
                    continue;
                var sp = container.Splines[lk.Spline];
                if (lk.Knot < 0 || lk.Knot >= sp.Count)
                    continue;
                var knot = sp[lk.Knot];
                knot.Position = targetPos;
                sp.SetKnot(lk.Knot, knot);
            }
        }

        public static void ReverseFlow(Spline spline)
        {
            if (spline == null || spline.Count <= 1)
                return;

            int count = spline.Count;
            var reversedKnots = new BezierKnot[count];
            var reversedModes = new TangentMode[count];
            var reversedTensions = new float[count];

            for (int i = 0; i < count; i++)
            {
                int src = count - 1 - i;
                BezierKnot k = spline[src];
                reversedKnots[i] = new BezierKnot(k.Position, k.TangentOut, k.TangentIn, k.Rotation);
                reversedModes[i] = spline.GetTangentMode(src);
                reversedTensions[i] = spline.GetAutoSmoothTension(src);
            }

            for (int i = 0; i < count; i++)
            {
                spline.SetTangentModeNoNotify(i, TangentMode.Broken);
                spline.SetKnotNoNotify(i, reversedKnots[i]);
            }

            for (int i = 0; i < count; i++)
            {
                spline.SetAutoSmoothTensionNoNotify(i, reversedTensions[i]);
                spline.SetTangentModeNoNotify(i, reversedModes[i]);
            }

            spline.SetDirty(SplineModification.KnotReordered);
        }

        public static void ReverseFlow(this ISplineContainer container, int splineIndex)
        {
            if (container == null || container.Splines == null || splineIndex < 0 || splineIndex >= container.Splines.Count)
                throw new IndexOutOfRangeException($"Spline index {splineIndex} is out of range.");

            Spline spline = container.Splines[splineIndex];
            int count = spline.Count;
            ReverseFlow(spline);

            if (container.KnotLinkCollection != null && count > 1)
            {
                // Remap knot link indices cleanly via temporary negative offset
                for (int i = 0; i < count; i++)
                    container.KnotLinkCollection.KnotIndexChanged(splineIndex, i, -(i + 1));
                for (int i = 0; i < count; i++)
                    container.KnotLinkCollection.KnotIndexChanged(splineIndex, -(i + 1), count - 1 - i);
            }
        }

        public static void ReverseFlow(SplineInfo splineInfo)
        {
            if (splineInfo.Container != null)
                ReverseFlow(splineInfo.Container, splineInfo.Index);
            else if (splineInfo.Spline != null)
                ReverseFlow(splineInfo.Spline);
        }

        public static SplineKnotIndex SplitSplineOnKnot(this ISplineContainer container, SplineKnotIndex knotInfo)
        {
            if (container == null || container.Splines == null)
                throw new IndexOutOfRangeException("SplineContainer is null.");
            if (knotInfo.Spline < 0 || knotInfo.Spline >= container.Splines.Count)
                throw new IndexOutOfRangeException($"Spline index {knotInfo.Spline} is out of range.");

            Spline source = container.Splines[knotInfo.Spline];
            if (source == null || knotInfo.Knot < 0 || knotInfo.Knot >= source.Count)
                throw new IndexOutOfRangeException($"Knot index {knotInfo.Knot} is out of range for spline of count {source?.Count ?? 0}.");

            int splitAt = knotInfo.Knot;
            if (source.Closed)
            {
                // Opening a closed spline at splitAt reorders knots starting at splitAt and duplicating the split knot at the end,
                // preserving any embedded SplineData dictionaries stored on source and remapping knot links.
                int oldCount = source.Count;
                int newCount = oldCount + 1;
                var newKnots = new BezierKnot[newCount];
                var newModes = new TangentMode[newCount];
                var newTensions = new float[newCount];
                for (int i = 0; i < newCount; i++)
                {
                    int srcIdx = (splitAt + i) % oldCount;
                    newKnots[i] = source[srcIdx];
                    newModes[i] = source.GetTangentMode(srcIdx);
                    newTensions[i] = source.GetAutoSmoothTension(srcIdx);
                }
                source.ReplaceKnotsPreserveData(newKnots, newModes, newTensions, false);
                if (container.KnotLinkCollection != null && oldCount > 0 && splitAt != 0)
                {
                    for (int i = 0; i < oldCount; i++)
                        container.KnotLinkCollection.KnotIndexChanged(knotInfo.Spline, i, -(i + 1));
                    for (int i = 0; i < oldCount; i++)
                        container.KnotLinkCollection.KnotIndexChanged(knotInfo.Spline, -(i + 1), (i - splitAt + oldCount) % oldCount);
                }
                return new SplineKnotIndex(knotInfo.Spline, 0);
            }

            if (splitAt == 0 || splitAt == source.Count - 1)
                return knotInfo;

            var second = new Spline(source.Count - splitAt, false);
            for (int i = splitAt; i < source.Count; i++)
                second.Add(source[i], source.GetTangentMode(i), source.GetAutoSmoothTension(i));

            int newSplineIndex = container.Splines.Count;
            container.AddSpline(second);

            // Remap knot links for moved knots
            if (container.KnotLinkCollection != null)
            {
                for (int i = splitAt + 1; i < source.Count; i++)
                {
                    container.KnotLinkCollection.KnotIndexChanged(
                        new SplineKnotIndex(knotInfo.Spline, i),
                        new SplineKnotIndex(newSplineIndex, i - splitAt));
                }
            }

            for (int i = source.Count - 1; i > splitAt; i--)
                source.RemoveAt(i);

            return new SplineKnotIndex(newSplineIndex, 0);
        }

        public static SplineKnotIndex JoinSplinesOnKnots(
            this ISplineContainer container,
            SplineKnotIndex mainKnot,
            SplineKnotIndex otherKnot)
        {
            if (container == null || container.Splines == null)
                throw new ArgumentException("SplineContainer is null.");

            int splineCount = container.Splines.Count;
            if (mainKnot.Spline < 0 || mainKnot.Spline >= splineCount || otherKnot.Spline < 0 || otherKnot.Spline >= splineCount)
                throw new ArgumentException("Spline index out of range.");

            if (mainKnot.Spline == otherKnot.Spline)
                throw new ArgumentException("Cannot join knots belonging to the same spline.");

            Spline mainSpline = container.Splines[mainKnot.Spline];
            Spline otherSpline = container.Splines[otherKnot.Spline];

            if (mainSpline.Closed || otherSpline.Closed)
                throw new ArgumentException("Cannot join closed splines.");

            if (mainKnot.Knot < 0 || mainKnot.Knot >= mainSpline.Count || otherKnot.Knot < 0 || otherKnot.Knot >= otherSpline.Count)
                throw new ArgumentException("Knot index out of range.");

            bool mainIsExtremity = mainKnot.Knot == 0 || mainKnot.Knot == mainSpline.Count - 1;
            bool otherIsExtremity = otherKnot.Knot == 0 || otherKnot.Knot == otherSpline.Count - 1;
            if (!mainIsExtremity || !otherIsExtremity)
                throw new ArgumentException("Knots must be extremities of their splines to be joined.");

            // Orient mainSpline so mainKnot is at its end, and otherSpline so otherKnot is at its start
            if (mainKnot.Knot == 0 && mainSpline.Count > 1)
                ReverseFlow(container, mainKnot.Spline);
            if (otherKnot.Knot == otherSpline.Count - 1 && otherSpline.Count > 1)
                ReverseFlow(container, otherKnot.Spline);

            int joinIndex = mainSpline.Count - 1;
            // Merge tangentOut of otherSpline[0] onto mainSpline[joinIndex] when knots are coincident
            if (otherSpline.Count > 0)
            {
                var mainEnd = mainSpline[joinIndex];
                var otherStart = otherSpline[0];
                if (math.distancesq(mainEnd.Position, otherStart.Position) <= 1e-4f)
                {
                    float3 worldOut = math.rotate(otherStart.Rotation, otherStart.TangentOut);
                    quaternion invMainRot = math.inverse(math.lengthsq(mainEnd.Rotation.value) > 1e-12f ? mainEnd.Rotation : quaternion.identity);
                    mainEnd.TangentOut = math.rotate(invMainRot, worldOut);
                    mainSpline.SetTangentModeNoNotify(joinIndex, TangentMode.Broken);
                    mainSpline.SetKnot(joinIndex, mainEnd);

                    for (int i = 1; i < otherSpline.Count; i++)
                        mainSpline.Add(otherSpline[i], otherSpline.GetTangentMode(i), otherSpline.GetAutoSmoothTension(i));
                }
                else
                {
                    for (int i = 0; i < otherSpline.Count; i++)
                        mainSpline.Add(otherSpline[i], otherSpline.GetTangentMode(i), otherSpline.GetAutoSmoothTension(i));
                }
            }

            int finalMainSplineIndex = mainKnot.Spline > otherKnot.Spline ? mainKnot.Spline - 1 : mainKnot.Spline;
            RemoveSplineAt(container, otherKnot.Spline);
            return new SplineKnotIndex(finalMainSplineIndex, joinIndex);
        }

        public static void DuplicateSpline(
            this ISplineContainer container,
            SplineKnotIndex fromKnot,
            SplineKnotIndex toKnot,
            out int newSplineIndex)
        {
            if (container == null || container.Splines == null)
                throw new ArgumentNullException(nameof(container));
            if (fromKnot.Spline != toKnot.Spline || fromKnot.Spline < 0 || fromKnot.Spline >= container.Splines.Count)
                throw new ArgumentException("fromKnot and toKnot must belong to the same valid spline.");

            Spline src = container.Splines[fromKnot.Spline];
            int start = math.clamp(math.min(fromKnot.Knot, toKnot.Knot), 0, math.max(0, src.Count - 1));
            int end = math.clamp(math.max(fromKnot.Knot, toKnot.Knot), 0, math.max(0, src.Count - 1));

            var dup = new Spline(end - start + 1, false);
            for (int i = start; i <= end; i++)
                dup.Add(src[i], src.GetTangentMode(i), src.GetAutoSmoothTension(i));

            newSplineIndex = container.Splines.Count;
            container.AddSpline(dup);
        }

        public static void SetPivot(SplineContainer container, Vector3 position)
        {
            if (container == null)
                return;

            float4x4 oldLocalToWorld = container.transform.localToWorldMatrix;
            container.transform.position = position;
            float4x4 delta = math.mul((float4x4)container.transform.worldToLocalMatrix, oldLocalToWorld);

            var splines = container.Splines;
            if (splines == null)
                return;

            for (int s = 0; s < splines.Count; s++)
            {
                var spline = splines[s];
                if (spline == null || spline.Count == 0)
                    continue;
                int count = spline.Count;
                var savedModes = new TangentMode[count];
                var transformedKnots = new BezierKnot[count];
                for (int k = 0; k < count; k++)
                {
                    savedModes[k] = spline.GetTangentMode(k);
                    transformedKnots[k] = spline[k].Transform(delta);
                }
                // Pass 1: temporarily switch all knots to Broken so neighbor AutoSmooth doesn't run on half-shifted knots
                for (int k = 0; k < count; k++)
                    spline.SetTangentModeNoNotify(k, TangentMode.Broken);
                // Pass 2: write all transformed knots
                for (int k = 0; k < count; k++)
                    spline.SetKnotNoNotify(k, transformedKnots[k]);
                // Pass 3: restore saved tangent modes after all knots are shifted
                for (int k = 0; k < count; k++)
                    spline.SetTangentModeNoNotify(k, savedModes[k]);
                spline.SetDirty(SplineModification.Default);
            }
        }

        public static void ReducePoints<T>(T line, List<float3> results, float epsilon = 0.15f)
            where T : IList<float3>
        {
            if (results == null)
                throw new ArgumentNullException(nameof(results));
            var rdp = new RamerDouglasPeucker<T>(line);
            rdp.Reduce(results, epsilon);
        }

        public static List<float3> ReducePoints<T>(T line, float epsilon = 0.15f)
            where T : IList<float3>
        {
            var results = new List<float3>();
            ReducePoints(line, results, epsilon);
            return results;
        }

        /// <summary>
        /// Clean-room implementation of Schneider's (Graphics Gems, 1990) iterative cubic Bezier curve fitter.
        /// </summary>
        public static bool FitSplineToPoints(
            List<float3> points,
            float errorThreshold,
            bool closed,
            out Spline spline)
        {
            spline = new Spline();
            if (points == null || points.Count < 2)
                return false;

            float eps = math.max(1e-4f, errorThreshold);

            // Deduplicate consecutive coincident points
            var clean = new List<float3>(points.Count + (closed ? 1 : 0));
            clean.Add(points[0]);
            for (int i = 1; i < points.Count; i++)
            {
                if (math.distancesq(points[i], clean[clean.Count - 1]) > 1e-10f)
                    clean.Add(points[i]);
            }

            if (closed && clean.Count >= 2 && math.distancesq(clean[0], clean[clean.Count - 1]) > 1e-10f)
                clean.Add(clean[0]);

            if (clean.Count < 2)
                return false;

            var curves = new List<BezierCurve>();
            float3 leftTan = ComputeLeftTangent(clean, 0);
            float3 rightTan = ComputeRightTangent(clean, clean.Count - 1);
            FitCubicRecursive(clean, 0, clean.Count - 1, leftTan, rightTan, eps * eps, curves, 0);

            if (curves.Count == 0)
                return false;

            spline.Closed = closed;
            int knotCount = closed ? curves.Count : curves.Count + 1;
            for (int i = 0; i < knotCount; i++)
            {
                float3 pos;
                float3 tanIn;
                float3 tanOut;

                if (closed)
                {
                    BezierCurve prevC = curves[(i - 1 + curves.Count) % curves.Count];
                    BezierCurve nextC = curves[i];
                    pos = nextC.P0;
                    tanIn = prevC.P2 - prevC.P3;
                    tanOut = nextC.P1 - nextC.P0;
                }
                else
                {
                    pos = i < curves.Count ? curves[i].P0 : curves[curves.Count - 1].P3;
                    tanIn = i > 0 ? curves[i - 1].P2 - curves[i - 1].P3 : float3.zero;
                    tanOut = i < curves.Count ? curves[i].P1 - curves[i].P0 : float3.zero;
                }

                // Store tangents directly in world-aligned knot frame (Rotation = identity) so no gimbal singularity on +Z
                spline.Add(new BezierKnot(pos, tanIn, tanOut, quaternion.identity), TangentMode.Broken);
            }

            return true;
        }

        private static float3 ComputeLeftTangent(List<float3> pts, int idx)
        {
            return MathUtility.SafeNormalize(pts[idx + 1] - pts[idx], new float3(1f, 0f, 0f));
        }

        private static float3 ComputeRightTangent(List<float3> pts, int idx)
        {
            return MathUtility.SafeNormalize(pts[idx - 1] - pts[idx], new float3(-1f, 0f, 0f));
        }

        private static float3 ComputeCenterTangent(List<float3> pts, int idx)
        {
            float3 v1 = pts[idx - 1] - pts[idx];
            float3 v2 = pts[idx] - pts[idx + 1];
            float3 avg = 0.5f * (v1 + v2);
            if (math.lengthsq(avg) > 1e-12f)
                return math.normalize(avg);
            return MathUtility.SafeNormalize(v1, new float3(1f, 0f, 0f));
        }

        private static void FitCubicRecursive(
            List<float3> pts,
            int first,
            int last,
            float3 tHat1,
            float3 tHat2,
            float errorSq,
            List<BezierCurve> output,
            int depth)
        {
            int nPts = last - first + 1;
            if (nPts == 2)
            {
                float dist = math.distance(pts[last], pts[first]) / 3f;
                output.Add(new BezierCurve(
                    pts[first],
                    pts[first] + tHat1 * dist,
                    pts[last] + tHat2 * dist,
                    pts[last]));
                return;
            }

            var u = ChordLengthParameterize(pts, first, last);
            BezierCurve bez = GenerateBezier(pts, first, last, u, tHat1, tHat2);
            float maxErrSq = ComputeMaxErrorSq(pts, first, last, bez, u, out int splitIdx);

            if (maxErrSq < errorSq || depth >= 14)
            {
                output.Add(bez);
                return;
            }

            if (maxErrSq < errorSq * 4f)
            {
                for (int iter = 0; iter < 4; iter++)
                {
                    Reparameterize(pts, first, last, u, bez);
                    bez = GenerateBezier(pts, first, last, u, tHat1, tHat2);
                    maxErrSq = ComputeMaxErrorSq(pts, first, last, bez, u, out splitIdx);
                    if (maxErrSq < errorSq)
                    {
                        output.Add(bez);
                        return;
                    }
                }
            }

            splitIdx = math.clamp(splitIdx, first + 1, last - 1);
            float3 tHatCenter = ComputeCenterTangent(pts, splitIdx);
            FitCubicRecursive(pts, first, splitIdx, tHat1, tHatCenter, errorSq, output, depth + 1);
            FitCubicRecursive(pts, splitIdx, last, -tHatCenter, tHat2, errorSq, output, depth + 1);
        }

        private static float[] ChordLengthParameterize(List<float3> pts, int first, int last)
        {
            int n = last - first + 1;
            var u = new float[n];
            u[0] = 0f;
            for (int i = 1; i < n; i++)
                u[i] = u[i - 1] + math.distance(pts[first + i], pts[first + i - 1]);

            float total = u[n - 1];
            if (total > 1e-10f)
            {
                for (int i = 1; i < n; i++)
                    u[i] /= total;
            }
            else
            {
                for (int i = 1; i < n; i++)
                    u[i] = i / (float)(n - 1);
            }
            u[n - 1] = 1f;
            return u;
        }

        private static BezierCurve GenerateBezier(
            List<float3> pts,
            int first,
            int last,
            float[] u,
            float3 tHat1,
            float3 tHat2)
        {
            int n = last - first + 1;
            float3 p0 = pts[first];
            float3 p3 = pts[last];

            float c00 = 0f, c01 = 0f, c11 = 0f;
            float x0 = 0f, x1 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = u[i];
                float oneMinusT = 1f - t;
                float b0 = oneMinusT * oneMinusT * oneMinusT;
                float b1 = 3f * oneMinusT * oneMinusT * t;
                float b2 = 3f * oneMinusT * t * t;
                float b3 = t * t * t;

                float3 a1 = tHat1 * b1;
                float3 a2 = tHat2 * b2;

                c00 += math.dot(a1, a1);
                c01 += math.dot(a1, a2);
                c11 += math.dot(a2, a2);

                float3 tmp = pts[first + i] - (p0 * (b0 + b1) + p3 * (b2 + b3));
                x0 += math.dot(a1, tmp);
                x1 += math.dot(a2, tmp);
            }

            float detC0C1 = c00 * c11 - c01 * c01;
            float detC0X = c00 * x1 - c01 * x0;
            float detXC1 = x0 * c11 - x1 * c01;

            float alphaL = math.abs(detC0C1) > 1e-10f ? detXC1 / detC0C1 : 0f;
            float alphaR = math.abs(detC0C1) > 1e-10f ? detC0X / detC0C1 : 0f;

            float segLen = math.distance(p3, p0);
            float eps = 1e-6f * segLen;
            if (alphaL < eps || alphaR < eps)
            {
                float dist = segLen / 3f;
                return new BezierCurve(p0, p0 + tHat1 * dist, p3 + tHat2 * dist, p3);
            }

            return new BezierCurve(p0, p0 + tHat1 * alphaL, p3 + tHat2 * alphaR, p3);
        }

        private static void Reparameterize(List<float3> pts, int first, int last, float[] u, BezierCurve bez)
        {
            int n = last - first + 1;
            for (int i = 1; i < n - 1; i++)
            {
                float t = u[i];
                float3 q = CurveUtility.EvaluatePosition(bez, t);
                float3 q1 = CurveUtility.EvaluateTangent(bez, t);
                float3 q2 = CurveUtility.EvaluateAcceleration(bez, t);
                float3 diff = q - pts[first + i];
                float num = math.dot(diff, q1);
                float den = math.dot(q1, q1) + math.dot(diff, q2);
                if (math.abs(den) > 1e-10f)
                    u[i] = math.clamp(t - num / den, 0f, 1f);
            }
        }

        private static float ComputeMaxErrorSq(
            List<float3> pts,
            int first,
            int last,
            BezierCurve bez,
            float[] u,
            out int splitPoint)
        {
            splitPoint = (first + last) / 2;
            float maxDistSq = 0f;
            for (int i = first + 1; i < last; i++)
            {
                float3 p = CurveUtility.EvaluatePosition(bez, u[i - first]);
                float dSq = math.lengthsq(p - pts[i]);
                if (dSq >= maxDistSq)
                {
                    maxDistSq = dSq;
                    splitPoint = i;
                }
            }
            return maxDistSq;
        }

        /// <summary>
        /// Evaluates a B-spline / NURBS curve using the Cox-de Boor recursion formula.
        /// Supports both clamped and unclamped/uniform knot vectors continuously over t in [0, 1].
        /// </summary>
        public static bool EvaluateNurbs(
            float t,
            List<float3> controlPoints,
            List<double> knotVector,
            int order,
            out float3 position)
        {
            position = float3.zero;
            if (controlPoints == null || knotVector == null || order < 1)
                return false;

            int n = controlPoints.Count;
            if (n < order || knotVector.Count != n + order)
                return false;

            int degree = order - 1;
            double uMin = knotVector[degree];
            double uMax = knotVector[n];
            double clampedT = math.clamp(t, 0f, 1f);
            double u = uMin + clampedT * (uMax - uMin);

            // Order-0 basis over all knot spans (n + degree spans = knotVector.Count - 1)
            int spanCount = knotVector.Count - 1;
            var basis = new double[spanCount];

            if (u >= uMax)
            {
                // Rightmost non-empty knot span covering uMax
                for (int i = n - 1; i >= 0; i--)
                {
                    if (knotVector[i] < knotVector[i + 1] && u >= knotVector[i] && u <= knotVector[i + 1])
                    {
                        basis[i] = 1.0;
                        break;
                    }
                }
            }
            else
            {
                for (int i = 0; i < spanCount; i++)
                {
                    if (knotVector[i] < knotVector[i + 1] && u >= knotVector[i] && u < knotVector[i + 1])
                    {
                        basis[i] = 1.0;
                        break;
                    }
                }
            }

            // Cox-de Boor degree elevation recursion
            for (int p = 1; p <= degree; p++)
            {
                int limit = spanCount - p;
                for (int i = 0; i < limit; i++)
                {
                    double left = 0.0;
                    double denomLeft = knotVector[i + p] - knotVector[i];
                    if (denomLeft > 1e-12 && basis[i] != 0.0)
                        left = ((u - knotVector[i]) / denomLeft) * basis[i];

                    double right = 0.0;
                    double denomRight = knotVector[i + p + 1] - knotVector[i + 1];
                    if (denomRight > 1e-12 && basis[i + 1] != 0.0)
                        right = ((knotVector[i + p + 1] - u) / denomRight) * basis[i + 1];

                    basis[i] = left + right;
                }
            }

            double3 accum = double3.zero;
            for (int i = 0; i < n; i++)
                accum += (double3)controlPoints[i] * basis[i];

            position = (float3)accum;
            return true;
        }
    }
}
