// MIT License - Clean-room Unbound Universal RP Particles SimpleLit Forward pass.
#ifndef UNBOUND_URP_PARTICLES_SIMPLE_LIT_FORWARD_PASS_INCLUDED
#define UNBOUND_URP_PARTICLES_SIMPLE_LIT_FORWARD_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesSimpleLitInput.hlsl"

struct AttributesParticle
{
    float4 positionOS   : POSITION;
    float3 normalOS     : NORMAL;
    float4 tangentOS    : TANGENT;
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
    float3 positionWS        : TEXCOORD2;
    float3 normalWS          : TEXCOORD3;
    float3 tangentWS         : TEXCOORD4;
    float3 bitangentWS       : TEXCOORD5;
    float4 projectedPosition : TEXCOORD6;
    half fogCoord            : TEXCOORD7;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

VaryingsParticle vertParticleLit(AttributesParticle input)
{
    VaryingsParticle output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
    VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
    output.positionCS = posInputs.positionCS;
    output.positionWS = posInputs.positionWS;
    output.normalWS = normInputs.normalWS;
    output.tangentWS = normInputs.tangentWS;
    output.bitangentWS = normInputs.bitangentWS;
    output.color = input.color;
    output.uv = TRANSFORM_TEX(input.texcoords.xy, _BaseMap);
    output.blendUv = float3(TRANSFORM_TEX(input.texcoords.zw, _BaseMap), input.texcoordBlend);
    output.projectedPosition = posInputs.positionNDC;
    output.fogCoord = (half)ComputeFogFactorZ0ToFar(max(0.0, -posInputs.positionVS.z));
    return output;
}

half4 fragParticleLit(VaryingsParticle input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    SurfaceData surfaceData;
    InitializeParticleSimpleLitSurfaceData(input.uv, input.blendUv, input.color, input.projectedPosition, surfaceData);

    half3 nWS = NormalizeNormalPerPixel((half3)input.normalWS);
    half3 tWS = (half3)SafeNormalize(input.tangentWS);
    half3 bWS = (half3)SafeNormalize(input.bitangentWS);
    half3x3 tbn = half3x3(tWS, bWS, nWS);
#if defined(_NORMALMAP)
    nWS = (half3)SafeNormalize(mul(surfaceData.normalTS, tbn));
#endif

    InputData inputData;
    inputData.positionWS = input.positionWS;
    inputData.positionCS = input.positionCS;
    inputData.normalWS = nWS;
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
    inputData.fogCoord = input.fogCoord;
    inputData.vertexLighting = half3(0.0h, 0.0h, 0.0h);
    inputData.bakedGI = SampleSH(nWS);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    inputData.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);
    inputData.tangentToWorld = tbn;

#if defined(_ALPHAPREMULTIPLY_ON)
    surfaceData.albedo *= surfaceData.alpha;
#endif
    half4 color = UniversalFragmentBlinnPhong(inputData, surfaceData);
#if defined(_ALPHAMODULATE_ON)
    color.rgb = lerp(half3(1.0h, 1.0h, 1.0h), color.rgb, color.a);
#endif
    color.rgb = ApplyParticleDistortion(input.projectedPosition, surfaceData.normalTS, surfaceData.alpha, color.rgb);
    color.rgb = MixFog(color.rgb, input.fogCoord);
    color.a = OutputAlpha(color.a, _Surface > 0.5h);
    return color;
}

#endif
