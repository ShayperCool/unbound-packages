#ifndef UNBOUND_URP_VFX_LIT_HLSL
#define UNBOUND_URP_VFX_LIT_HLSL

#include "Packages/com.unity.render-pipelines.universal/Runtime/VFXGraph/Shaders/VFXCommon.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

half4 VFXEvaluateURPLit(float3 posWS, half3 normalWS, half3 albedo, half alpha, half metallic, half smoothness, half3 emission)
{
    SurfaceData s;
    s.albedo = albedo;
    s.specular = half3(0.0h, 0.0h, 0.0h);
    s.metallic = metallic;
    s.smoothness = smoothness;
    s.normalTS = half3(0.0h, 0.0h, 1.0h);
    s.emission = emission;
    s.occlusion = 1.0h;
    s.alpha = alpha;
    s.clearCoatMask = 0.0h;
    s.clearCoatSmoothness = 0.0h;

    InputData id;
    id.positionWS = posWS;
    id.positionCS = float4(0, 0, 0, 1);
    id.normalWS = NormalizeNormalPerPixel(normalWS);
    id.viewDirectionWS = GetWorldSpaceNormalizeViewDir(posWS);
    id.shadowCoord = TransformWorldToShadowCoord(posWS);
    id.fogCoord = (half)ComputeFogFactorZ0ToFar(length(_WorldSpaceCameraPos - posWS));
    id.vertexLighting = half3(0.0h, 0.0h, 0.0h);
    id.bakedGI = SampleSH(id.normalWS);
    id.normalizedScreenSpaceUV = float2(0.0, 0.0);
    id.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);
    id.tangentToWorld = half3x3(half3(1, 0, 0), half3(0, 1, 0), id.normalWS);

    return UniversalFragmentPBR(id, s);
}

#endif
