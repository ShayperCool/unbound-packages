#ifndef UNBOUND_VFX_SHAPES_HLSL
#define UNBOUND_VFX_SHAPES_HLSL

float DistanceToBox(float3 pos, float3 halfSize)
{
    float3 q = abs(pos) - halfSize;
    return length(max(q, 0.0f)) + min(max(q.x, max(q.y, q.z)), 0.0f);
}

bool RayBoxIntersection(float3 rayOrigin, float3 rayDir, float3 boxMin, float3 boxMax, out float tNear, out float tFar)
{
    float3 invDir = rcp(abs(rayDir) > 1e-6f ? rayDir : float3(1e-6f, 1e-6f, 1e-6f));
    float3 t0 = (boxMin - rayOrigin) * invDir;
    float3 t1 = (boxMax - rayOrigin) * invDir;
    float3 tmin = min(t0, t1);
    float3 tmax = max(t0, t1);
    tNear = max(max(tmin.x, tmin.y), tmin.z);
    tFar = min(min(tmax.x, tmax.y), tmax.z);
    return tFar >= max(tNear, 0.0f);
}

float3 ProjectOnBox(float3 pos, float3 halfSize)
{
    float3 clamped = clamp(pos, -halfSize, halfSize);
    float3 d = halfSize - abs(pos);
    if (d.x > 0.0f && d.y > 0.0f && d.z > 0.0f)
    {
        if (d.x <= d.y && d.x <= d.z)
            clamped.x = (pos.x >= 0.0f ? halfSize.x : -halfSize.x);
        else if (d.y <= d.z)
            clamped.y = (pos.y >= 0.0f ? halfSize.y : -halfSize.y);
        else
            clamped.z = (pos.z >= 0.0f ? halfSize.z : -halfSize.z);
    }
    return clamped;
}

float3 IterateTowardSDFSurface(VFXSampler3D sdfTex, float3 pos, float3 boxSize, int iterations)
{
    float3 p = pos;
    float3 invBox = rcp(max(boxSize, float3(VFX_EPSILON, VFX_EPSILON, VFX_EPSILON)));
    float eps = 0.005f;
    for (int i = 0; i < iterations; i++)
    {
        float3 uvw = p * invBox + 0.5f;
        float dist = SampleTexture(sdfTex, uvw).r;
        float gx = SampleTexture(sdfTex, uvw + float3(eps, 0, 0)).r - SampleTexture(sdfTex, uvw - float3(eps, 0, 0)).r;
        float gy = SampleTexture(sdfTex, uvw + float3(0, eps, 0)).r - SampleTexture(sdfTex, uvw - float3(0, eps, 0)).r;
        float gz = SampleTexture(sdfTex, uvw + float3(0, 0, eps)).r - SampleTexture(sdfTex, uvw - float3(0, 0, eps)).r;
        float3 g = float3(gx, gy, gz);
        float len = length(g);
        if (len > VFX_EPSILON)
            p -= (g / len) * dist;
    }
    return p;
}

#endif // UNBOUND_VFX_SHAPES_HLSL
