// Clean-room HLSL/CG Spline evaluation shader library for com.unbound.splines.
#ifndef UNBOUND_SPLINE_CGINC
#define UNBOUND_SPLINE_CGINC

struct BezierCurve
{
    float3 P0;
    float3 P1;
    float3 P2;
    float3 P3;
};

struct BezierKnot
{
    float3 Position;
    float3 TangentIn;
    float3 TangentOut;
    float3x3 Rotation;
};

// x = knot count, y = closed (1 if closed, 0 if open), z = total length, w = reserved
typedef float4 SplineInfo;

uint GetKnotCount(SplineInfo info)
{
    return (uint)info.x;
}

float GetSplineLength(SplineInfo info)
{
    return info.z;
}

BezierCurve GetCurve(SplineInfo info, StructuredBuffer<BezierKnot> knots, uint index)
{
    uint count = GetKnotCount(info);
    uint nextIdx = (index + 1u) % max(count, 1u);
    BezierKnot a = knots[index];
    BezierKnot b = knots[nextIdx];

    BezierCurve curve;
    curve.P0 = a.Position;
    curve.P1 = a.Position + mul(a.Rotation, a.TangentOut);
    curve.P2 = b.Position + mul(b.Rotation, b.TangentIn);
    curve.P3 = b.Position;
    return curve;
}

// Maps normalized spline parameter t in [0, 1] to (curveIndex + localT).
float SplineToCurveT(SplineInfo info, StructuredBuffer<float> curveLengths, float splineT)
{
    uint knotCount = GetKnotCount(info);
    if (knotCount < 2u)
        return 0.0;

    bool closed = info.y > 0.5;
    uint curveCount = closed ? knotCount : (knotCount - 1u);
    float totalLength = GetSplineLength(info);
    if (totalLength <= 1e-6)
        return 0.0;

    float targetDist = saturate(splineT) * totalLength;
    float accumulated = 0.0;

    for (uint i = 0u; i < curveCount; i++)
    {
        float segLen = curveLengths[i];
        if (targetDist <= accumulated + segLen || i == curveCount - 1u)
        {
            float localT = segLen > 1e-6 ? saturate((targetDist - accumulated) / segLen) : 0.0;
            return (float)i + localT;
        }
        accumulated += segLen;
    }

    return (float)curveCount;
}

float3 EvaluatePosition(BezierCurve curve, float t)
{
    t = saturate(t);
    float u = 1.0 - t;
    float u2 = u * u;
    float t2 = t * t;
    return (u2 * u) * curve.P0
         + (3.0 * u2 * t) * curve.P1
         + (3.0 * u * t2) * curve.P2
         + (t2 * t) * curve.P3;
}

float3 EvaluatePosition(SplineInfo info, StructuredBuffer<BezierKnot> knots, StructuredBuffer<float> curveLengths, float t)
{
    uint knotCount = GetKnotCount(info);
    if (knotCount == 0u)
        return float3(0.0, 0.0, 0.0);
    if (knotCount == 1u)
        return knots[0].Position;

    float curvePos = SplineToCurveT(info, curveLengths, t);
    bool closed = info.y > 0.5;
    uint maxCurve = closed ? (knotCount - 1u) : (knotCount - 2u);
    uint idx = min((uint)floor(curvePos), maxCurve);
    float localT = saturate(curvePos - (float)idx);
    BezierCurve curve = GetCurve(info, knots, idx);
    return EvaluatePosition(curve, localT);
}

float3 EvaluateTangent(BezierCurve curve, float t)
{
    t = saturate(t);
    float u = 1.0 - t;
    return 3.0 * u * u * (curve.P1 - curve.P0)
         + 6.0 * u * t * (curve.P2 - curve.P1)
         + 3.0 * t * t * (curve.P3 - curve.P2);
}

float3 EvaluateTangent(SplineInfo info, StructuredBuffer<BezierKnot> knots, StructuredBuffer<float> curveLengths, float t)
{
    uint knotCount = GetKnotCount(info);
    if (knotCount < 2u)
        return float3(0.0, 0.0, 0.0);

    float curvePos = SplineToCurveT(info, curveLengths, t);
    bool closed = info.y > 0.5;
    uint maxCurve = closed ? (knotCount - 1u) : (knotCount - 2u);
    uint idx = min((uint)floor(curvePos), maxCurve);
    float localT = saturate(curvePos - (float)idx);
    BezierCurve curve = GetCurve(info, knots, idx);
    return EvaluateTangent(curve, localT);
}

#endif // UNBOUND_SPLINE_CGINC
