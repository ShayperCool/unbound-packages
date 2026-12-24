using System;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    public static class SplineMath
    {
        public static float3 PointLineNearestPoint(float3 p, float3 a, float3 b, out float lineParam)
        {
            float3 ab = b - a;
            float lenSq = math.lengthsq(ab);
            if (lenSq <= 1e-12f)
            {
                lineParam = 0f;
                return a;
            }
            lineParam = math.saturate(math.dot(p - a, ab) / lenSq);
            return a + ab * lineParam;
        }

        public static float DistancePointLine(float3 p, float3 a, float3 b)
        {
            float3 nearest = PointLineNearestPoint(p, a, b, out _);
            return math.distance(p, nearest);
        }

        public static float RayLineParameter(float3 ro, float3 rd, float3 lineOrigin, float3 lineDir)
        {
            float3 w0 = ro - lineOrigin;
            float a = math.dot(rd, rd);
            float b = math.dot(rd, lineDir);
            float c = math.dot(lineDir, lineDir);
            float d = math.dot(rd, w0);
            float e = math.dot(lineDir, w0);
            float denom = a * c - b * b;
            if (math.abs(denom) <= 1e-12f)
                return 0f;
            return (a * e - b * d) / denom;
        }

        public static float3 RayLineDistance(float3 ro, float3 rd, float3 a, float3 b)
        {
            var (rayPt, linePt) = RayLineNearestPoint(ro, rd, a, b, out _, out _);
            return linePt - rayPt;
        }

        public static (float3, float3) RayLineNearestPoint(float3 ro, float3 rd, float3 a, float3 b)
        {
            return RayLineNearestPoint(ro, rd, a, b, out _, out _);
        }

        public static (float3, float3) RayLineNearestPoint(
            float3 ro,
            float3 rd,
            float3 a,
            float3 b,
            out float rayParam,
            out float lineParam)
        {
            float3 ab = b - a;
            float rLenSq = math.dot(rd, rd);
            float sLenSq = math.dot(ab, ab);
            float3 w0 = ro - a;

            if (sLenSq <= 1e-12f)
            {
                lineParam = 0f;
                rayParam = rLenSq > 1e-12f ? math.max(0f, math.dot(a - ro, rd) / rLenSq) : 0f;
                return (ro + rd * rayParam, a);
            }

            if (rLenSq <= 1e-12f)
            {
                rayParam = 0f;
                lineParam = math.saturate(math.dot(ro - a, ab) / sLenSq);
                return (ro, a + ab * lineParam);
            }

            float dotRS = math.dot(rd, ab);
            float dotRW = math.dot(rd, w0);
            float dotSW = math.dot(ab, w0);
            float denom = rLenSq * sLenSq - dotRS * dotRS;

            float sN, sD = denom;
            float tN, tD = denom;

            if (math.abs(denom) <= 1e-10f)
            {
                sN = 0f;
                sD = 1f;
                tN = dotSW;
                tD = sLenSq;
            }
            else
            {
                sN = dotRS * dotSW - sLenSq * dotRW;
                tN = rLenSq * dotSW - dotRS * dotRW;
                if (sN < 0f)
                {
                    sN = 0f;
                    tN = dotSW;
                    tD = sLenSq;
                }
            }

            if (tN < 0f)
            {
                tN = 0f;
                if (-dotRW < 0f)
                {
                    sN = 0f;
                }
                else
                {
                    sN = -dotRW;
                    sD = rLenSq;
                }
            }
            else if (tN > tD)
            {
                tN = tD;
                float num = -dotRW + dotRS;
                if (num < 0f)
                {
                    sN = 0f;
                }
                else
                {
                    sN = num;
                    sD = rLenSq;
                }
            }

            rayParam = math.abs(sN) < 1e-12f ? 0f : sN / sD;
            lineParam = math.abs(tN) < 1e-12f ? 0f : math.saturate(tN / tD);

            if (rayParam < 0f)
                rayParam = 0f;

            return (ro + rd * rayParam, a + ab * lineParam);
        }
    }
}
