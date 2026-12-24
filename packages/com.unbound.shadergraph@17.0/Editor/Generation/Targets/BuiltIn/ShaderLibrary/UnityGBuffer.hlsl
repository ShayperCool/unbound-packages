#ifndef BUILTIN_UNITY_GBUFFER_INCLUDED
#define BUILTIN_UNITY_GBUFFER_INCLUDED

#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/SurfaceData.hlsl"

struct FragmentOutput
{
    half4 GBuffer0 : SV_Target0;
    half4 GBuffer1 : SV_Target1;
    half4 GBuffer2 : SV_Target2;
    half4 GBuffer3 : SV_Target3;
};

FragmentOutput SurfaceDataToGBuffer(SurfaceData surfaceData, half3 normalWS)
{
    FragmentOutput o;
    o.GBuffer0 = half4(surfaceData.albedo, surfaceData.occlusion);
    o.GBuffer1 = half4(surfaceData.specular, surfaceData.smoothness);
    o.GBuffer2 = half4(normalWS * 0.5h + 0.5h, 1.0h);
    o.GBuffer3 = half4(surfaceData.emission, 1.0h);
    return o;
}

#endif // BUILTIN_UNITY_GBUFFER_INCLUDED
