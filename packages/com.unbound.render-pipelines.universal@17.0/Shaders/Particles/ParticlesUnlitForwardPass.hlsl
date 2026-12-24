// MIT License - Clean-room Unbound Universal RP Particles Unlit Forward pass.
#ifndef UNBOUND_URP_PARTICLES_UNLIT_FORWARD_PASS_INCLUDED
#define UNBOUND_URP_PARTICLES_UNLIT_FORWARD_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Unlit.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesUnlitInput.hlsl"

struct AttributesParticle
{
    float4 positionOS   : POSITION;
    half4 color         : COLOR;
    float4 texcoords    : TEXCOORD0;
    float texcoordBlend : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct VaryingsParticle
{
    float4 positionCS        : SV_POSITION;
    float2 uv                : TEXCOORD0;
    float3 blendUv           : TEXCOORD1;
    half4 color              : COLOR;
    float4 projectedPosition : TEXCOORD2;
    half fogCoord            : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

VaryingsParticle vertParticleUnlit(AttributesParticle input)
{
    VaryingsParticle output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
    output.positionCS = posInputs.positionCS;
    output.color = input.color;
    output.uv = TRANSFORM_TEX(input.texcoords.xy, _BaseMap);
    output.blendUv = float3(TRANSFORM_TEX(input.texcoords.zw, _BaseMap), input.texcoordBlend);
    output.projectedPosition = posInputs.positionNDC;
    output.fogCoord = (half)ComputeFogFactorZ0ToFar(max(0.0, -posInputs.positionVS.z));
    return output;
}

half4 fragParticleUnlit(VaryingsParticle input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    SurfaceData surfaceData;
    InitializeParticleUnlitSurfaceData(input.uv, input.blendUv, input.color, input.projectedPosition, surfaceData);

    half3 baseRgb = surfaceData.albedo;
#if defined(_ALPHAPREMULTIPLY_ON)
    baseRgb *= surfaceData.alpha;
#endif
    half4 color = half4(baseRgb + surfaceData.emission, surfaceData.alpha);
#if defined(_ALPHAMODULATE_ON)
    color.rgb = lerp(half3(1.0h, 1.0h, 1.0h), color.rgb, color.a);
#endif
    color.rgb = ApplyParticleDistortion(input.projectedPosition, surfaceData.normalTS, surfaceData.alpha, color.rgb);
    color.rgb = MixFog(color.rgb, input.fogCoord);
    color.a = OutputAlpha(color.a, _Surface > 0.5h);
    return color;
}

#endif
