// MIT License - Clean-room Unbound Universal RP VFXGraph Lit pixel output bridge.
#ifndef UNBOUND_URP_VFX_LIT_PIXEL_OUTPUT_HLSL
#define UNBOUND_URP_VFX_LIT_PIXEL_OUTPUT_HLSL

#include "Packages/com.unity.render-pipelines.universal/Runtime/VFXGraph/Shaders/VFXLit.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"

struct VFXLitPixelInput
{
    float3 positionWS;
    float4 positionCS;
    half3 normalWS;
    half3 albedo;
    half alpha;
    half metallic;
    half smoothness;
    half3 emission;
};

half4 VFXGetPixelOutputForward(VFXLitPixelInput input)
{
    half4 color = VFXEvaluateURPLit(
        input.positionWS,
        input.normalWS,
        input.albedo,
        input.alpha,
        input.metallic,
        input.smoothness,
        input.emission);
    float viewDist = max(0.0, -TransformWorldToView(input.positionWS).z);
    color.rgb = MixFog(color.rgb, (half)ComputeFogFactorZ0ToFar(viewDist));
    return color;
}

FragmentOutput VFXGetPixelOutputGBuffer(VFXLitPixelInput input)
{
    SurfaceData s;
    s.albedo = input.albedo;
    s.specular = half3(0.0h, 0.0h, 0.0h);
    s.metallic = input.metallic;
    s.smoothness = input.smoothness;
    s.normalTS = half3(0.0h, 0.0h, 1.0h);
    s.emission = input.emission;
    s.occlusion = 1.0h;
    s.alpha = input.alpha;
    s.clearCoatMask = 0.0h;
    s.clearCoatSmoothness = 0.0h;

    InputData id;
    id.positionWS = input.positionWS;
    id.positionCS = input.positionCS;
    id.normalWS = NormalizeNormalPerPixel(input.normalWS);
    id.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    id.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
    id.fogCoord = 0.0h;
    id.vertexLighting = half3(0.0h, 0.0h, 0.0h);
    id.bakedGI = SampleSH(id.normalWS);
    id.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    id.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);
    id.tangentToWorld = half3x3(half3(1, 0, 0), half3(0, 1, 0), id.normalWS);

    return UniversalFragmentGBuffer(id, s);
}

#endif
