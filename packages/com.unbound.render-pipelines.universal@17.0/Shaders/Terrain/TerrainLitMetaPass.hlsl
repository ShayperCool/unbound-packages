// MIT License - Clean-room Unbound Universal RP Terrain Lit Meta pass.
#ifndef UNBOUND_URP_TERRAIN_LIT_META_PASS_INCLUDED
#define UNBOUND_URP_TERRAIN_LIT_META_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UniversalMetaPass.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitInput.hlsl"

half4 TerrainLitMetaFragment(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    float2 uvControl = TRANSFORM_TEX(input.uv, _Control);
    half4 splatControl = (half4)SAMPLE_TEXTURE2D(_Control, sampler_Control, uvControl);
    half weightSum = max(dot(splatControl, half4(1.0h, 1.0h, 1.0h, 1.0h)), 1e-4h);
    splatControl /= weightSum;

    half3 albedo = half3(0.0h, 0.0h, 0.0h);
    albedo += splatControl.r * (half3)SAMPLE_TEXTURE2D(_Splat0, sampler_Splat0, TRANSFORM_TEX(input.uv, _Splat0)).rgb;
    albedo += splatControl.g * (half3)SAMPLE_TEXTURE2D(_Splat1, sampler_Splat1, TRANSFORM_TEX(input.uv, _Splat1)).rgb;
    albedo += splatControl.b * (half3)SAMPLE_TEXTURE2D(_Splat2, sampler_Splat2, TRANSFORM_TEX(input.uv, _Splat2)).rgb;
    albedo += splatControl.a * (half3)SAMPLE_TEXTURE2D(_Splat3, sampler_Splat3, TRANSFORM_TEX(input.uv, _Splat3)).rgb;

    MetaInput metaInput;
    metaInput.Albedo = albedo;
    metaInput.Emission = half3(0.0h, 0.0h, 0.0h);
    return UniversalMetaFragment(metaInput);
}

#endif
