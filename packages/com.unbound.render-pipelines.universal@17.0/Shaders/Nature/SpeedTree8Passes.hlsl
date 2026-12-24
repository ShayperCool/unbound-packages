// MIT License - Clean-room Unbound Universal RP SpeedTree 8 Forward, GBuffer, and DepthNormals passes.
#ifndef UNBOUND_URP_SPEEDTREE8_PASSES_INCLUDED
#define UNBOUND_URP_SPEEDTREE8_PASSES_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Nature/SpeedTree8Input.hlsl"

struct SpeedTree8Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 tangentOS  : TANGENT;
    float2 texcoord   : TEXCOORD0;
    half4 color       : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct SpeedTree8Varyings
{
    float4 positionCS  : SV_POSITION;
    float2 uv          : TEXCOORD0;
    float3 positionWS  : TEXCOORD1;
    float3 normalWS    : TEXCOORD2;
    float3 tangentWS   : TEXCOORD3;
    float3 bitangentWS : TEXCOORD4;
    half fogCoord      : TEXCOORD5;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

SpeedTree8Varyings SpeedTree8Vert(SpeedTree8Attributes input)
{
    SpeedTree8Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    float3 posOS = ApplySpeedTreeGlobalWind(input.positionOS.xyz, _WindQuality);
    VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
    VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
    output.positionCS = posInputs.positionCS;
    output.positionWS = posInputs.positionWS;
    output.normalWS = normInputs.normalWS;
    output.tangentWS = normInputs.tangentWS;
    output.bitangentWS = normInputs.bitangentWS;
    output.uv = TRANSFORM_TEX(input.texcoord, _MainTex);
    output.fogCoord = (half)ComputeFogFactorZ0ToFar(max(0.0, -posInputs.positionVS.z));
    return output;
}

half4 SpeedTree8Frag(SpeedTree8Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    SurfaceData surfaceData;
    half3 subsurface;
    InitializeSpeedTree8SurfaceData(input.uv, UNITY_MATRIX_M._m03_m13_m23, surfaceData, subsurface);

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

    half4 color = UniversalFragmentPBR(inputData, surfaceData);
#if defined(EFFECT_SUBSURFACE)
    Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, inputData.shadowMask);
    half backLight = saturate(dot(inputData.viewDirectionWS, -mainLight.direction));
    color.rgb += subsurface * mainLight.color * (backLight * 0.5h + _SubsurfaceIndirect * 0.25h);
#endif
    color.rgb = MixFog(color.rgb, input.fogCoord);
    return color;
}

half4 SpeedTree8DepthNormalsFrag(SpeedTree8Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    SurfaceData surfaceData;
    half3 subsurface;
    InitializeSpeedTree8SurfaceData(input.uv, UNITY_MATRIX_M._m03_m13_m23, surfaceData, subsurface);
    return half4(UrpPackGBufferNormal((half3)input.normalWS), surfaceData.smoothness);
}

#endif
