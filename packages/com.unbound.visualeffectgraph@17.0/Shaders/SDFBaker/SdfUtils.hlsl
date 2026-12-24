#ifndef UNBOUND_VFX_SDF_UTILS_HLSL
#define UNBOUND_VFX_SDF_UTILS_HLSL

struct Tri
{
    float3 a;
    float3 b;
    float3 c;
};

float dot2(float3 v)
{
    return dot(v, v);
}

float dot2(float2 v)
{
    return dot(v, v);
}

float3 computeNormalUnnormalized(Tri t)
{
    return cross(t.b - t.a, t.c - t.a);
}

bool IntersectSegmentTriangle(float3 p0, float3 p1, Tri t, out float outT)
{
    outT = 0.0f;
    float3 dir = p1 - p0;
    float3 e1 = t.b - t.a;
    float3 e2 = t.c - t.a;
    float3 h = cross(dir, e2);
    float a = dot(e1, h);
    if (abs(a) < 1e-7f)
        return false;
    float f = 1.0f / a;
    float3 s = p0 - t.a;
    float u = f * dot(s, h);
    if (u < 0.0f || u > 1.0f)
        return false;
    float3 q = cross(s, e1);
    float v = f * dot(dir, q);
    if (v < 0.0f || u + v > 1.0f)
        return false;
    float hitT = f * dot(e2, q);
    if (hitT < 0.0f || hitT > 1.0f)
        return false;
    outT = hitT;
    return true;
}

float ComputeDistancePointTri(float3 p, Tri t)
{
    float3 ba = t.b - t.a; float3 pa = p - t.a;
    float3 cb = t.c - t.b; float3 pb = p - t.b;
    float3 ac = t.a - t.c; float3 pc = p - t.c;
    float3 nor = cross(ba, ac);

    float inside = sign(dot(cross(ba, nor), pa)) + sign(dot(cross(cb, nor), pb)) + sign(dot(cross(ac, nor), pc));
    float d2 = (inside < 2.0f)
        ? min(min(
            dot2(ba * saturate(dot(ba, pa) / max(dot2(ba), 1e-8f)) - pa),
            dot2(cb * saturate(dot(cb, pb) / max(dot2(cb), 1e-8f)) - pb)),
            dot2(ac * saturate(dot(ac, pc) / max(dot2(ac), 1e-8f)) - pc))
        : (dot(nor, pa) * dot(nor, pa) / max(dot2(nor), 1e-8f));
    return sqrt(max(d2, 0.0f));
}

#endif // UNBOUND_VFX_SDF_UTILS_HLSL
