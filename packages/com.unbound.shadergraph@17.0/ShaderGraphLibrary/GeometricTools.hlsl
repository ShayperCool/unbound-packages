#ifndef UNITY_GEOMETRICTOOLS_INCLUDED
#define UNITY_GEOMETRICTOOLS_INCLUDED

// Clean-room Unbound geometric intersection, projection, distance, and culling routines.

float2 BoxRayIntersect(float3 start, float3 dir, float3 boxMin, float3 boxMax)
{
    float3 invDir = 1.0f / dir;
    float3 t0 = (boxMin - start) * invDir;
    float3 t1 = (boxMax - start) * invDir;
    float3 tMin = min(t0, t1);
    float3 tMax = max(t0, t1);
    float tNear = max(max(tMin.x, tMin.y), tMin.z);
    float tFar = min(min(tMax.x, tMax.y), tMax.z);
    return float2(tNear, tFar);
}

float BoxRayIntersectSimple(float3 start, float3 dir, float3 boxMin, float3 boxMax)
{
    float3 invDir = 1.0f / dir;
    float3 t0 = (boxMin - start) * invDir;
    float3 t1 = (boxMax - start) * invDir;
    float3 tExit = max(t0, t1);
    return min(min(tExit.x, tExit.y), tExit.z);
}

float2 SphereRayIntersect(float3 start, float3 dir, float radius, out bool intersect)
{
    float a = dot(dir, dir);
    if (a == 0.0f)
    {
        intersect = false;
        return float2(0.0f, 0.0f);
    }

    float b = dot(start, dir);
    float c = dot(start, start) - radius * radius;
    float disc = b * b - a * c;
    if (disc < 0.0f)
    {
        intersect = false;
        return float2(0.0f, 0.0f);
    }

    float sqrtDisc = sqrt(disc);
    float invA = 1.0f / a;
    float t0 = (-b - sqrtDisc) * invA;
    float t1 = (-b + sqrtDisc) * invA;
    intersect = true;
    return float2(min(t0, t1), max(t0, t1));
}

float SphereRayIntersectSimple(float3 start, float3 dir, float radius)
{
    float b = 2.0f * dot(start, dir);
    float c = dot(start, start) - radius * radius;
    float disc = max(0.0f, b * b - 4.0f * c);
    return abs(sqrt(disc) - b) * 0.5f;
}

float3 RayPlaneIntersect(in float3 rayOrigin, in float3 rayDirection, in float3 planeOrigin, in float3 planeNormal)
{
    float dist = dot(planeNormal, planeOrigin - rayOrigin) / dot(planeNormal, rayDirection);
    return rayOrigin + rayDirection * dist;
}

float DistancePointBox(float3 position, float3 boxMin, float3 boxMax)
{
    float3 clamped = clamp(position, boxMin, boxMax);
    return length(position - clamped);
}

float3 ProjectPointOnPlane(float3 position, float3 planePosition, float3 planeNormal)
{
    return position - dot(position - planePosition, planeNormal) * planeNormal;
}

float DistanceFromPlane(float3 p, float4 plane)
{
    return dot(float4(p, 1.0f), plane);
}

bool CullTriangleFrustum(float3 p0, float3 p1, float3 p2, float epsilon, float4 frustumPlanes[6], int numPlanes)
{
    bool outside = false;
    for (int i = 0; i < numPlanes; ++i)
    {
        float d0 = DistanceFromPlane(p0, frustumPlanes[i]);
        float d1 = DistanceFromPlane(p1, frustumPlanes[i]);
        float d2 = DistanceFromPlane(p2, frustumPlanes[i]);
        if (Max3(d0, d1, d2) < epsilon)
        {
            outside = true;
        }
    }
    return outside;
}

bool3 CullTriangleEdgesFrustum(float3 p0, float3 p1, float3 p2, float epsilon, float4 frustumPlanes[6], int numPlanes)
{
    bool3 edgeCulled = bool3(false, false, false);
    for (int i = 0; i < numPlanes; ++i)
    {
        float d0 = DistanceFromPlane(p0, frustumPlanes[i]);
        float d1 = DistanceFromPlane(p1, frustumPlanes[i]);
        float d2 = DistanceFromPlane(p2, frustumPlanes[i]);
        // x: opposite p0 -> edge (p1, p2); y: opposite p1 -> edge (p0, p2); z: opposite p2 -> edge (p0, p1)
        if (max(d1, d2) < epsilon) edgeCulled.x = true;
        if (max(d0, d2) < epsilon) edgeCulled.y = true;
        if (max(d0, d1) < epsilon) edgeCulled.z = true;
    }
    return edgeCulled;
}

bool CullTriangleBackFace(float3 p0, float3 p1, float3 p2, float epsilon, float3 viewPos, float winding)
{
    float3 n = cross(p1 - p0, p2 - p0);
    float3 v = viewPos - p0;
    return dot(n, v) * winding < epsilon * sqrt(dot(n, n) * dot(v, v));
}

#endif // UNITY_GEOMETRICTOOLS_INCLUDED
