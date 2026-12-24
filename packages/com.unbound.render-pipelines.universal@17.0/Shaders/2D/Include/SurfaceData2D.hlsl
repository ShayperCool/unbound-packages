#ifndef UNBOUND_URP_SURFACE_DATA_2D_INCLUDED
#define UNBOUND_URP_SURFACE_DATA_2D_INCLUDED

struct SurfaceData2D
{
    half3 albedo;
    half alpha;
    half4 mask;
    half3 normalTS;
};

void InitializeSurfaceData(half3 albedo, half alpha, half4 mask, half3 normalTS, out SurfaceData2D surfaceData)
{
    surfaceData.albedo = albedo;
    surfaceData.alpha = alpha;
    surfaceData.mask = mask;
    surfaceData.normalTS = normalTS;
}

void InitializeSurfaceData(half3 albedo, half alpha, half4 mask, out SurfaceData2D surfaceData)
{
    InitializeSurfaceData(albedo, alpha, mask, half3(0.0h, 0.0h, 1.0h), surfaceData);
}

void InitializeSurfaceData(half3 albedo, half alpha, out SurfaceData2D surfaceData)
{
    InitializeSurfaceData(albedo, alpha, half4(1.0h, 1.0h, 1.0h, 1.0h), half3(0.0h, 0.0h, 1.0h), surfaceData);
}

#endif
