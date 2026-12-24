// MIT License - Clean-room Unbound Universal RP SimpleLit Forward (Blinn-Phong) pass.
#ifndef UNBOUND_URP_SIMPLE_LIT_FORWARD_PASS_INCLUDED
#define UNBOUND_URP_SIMPLE_LIT_FORWARD_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"

struct Attributes
{
    float4 positionOS       : POSITION;
    float3 normalOS         : NORMAL;
    float4 tangentOS        : TANGENT;
    float2 texcoord         : TEXCOORD0;
    float2 staticLightmapUV : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float2 uv               : TEXCOORD0;
    float3 positionWS       : TEXCOORD1;
    float3 normalWS         : TEXCOORD2;
    float4 shadowCoord      : TEXCOORD3;
    float3 tangentWS        : TEXCOORD4;
    float3 bitangentWS      : TEXCOORD5;
    float2 staticLightmapUV : TEXCOORD6;
    half fogCoord           : TEXCOORD7;
    float4 positionCS       : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings LitPassVertexSimple(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
    VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
    output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
    output.positionWS = posInputs.positionWS;
    output.normalWS = normInputs.normalWS;
    output.tangentWS = normInputs.tangentWS;
    output.bitangentWS = normInputs.bitangentWS;
    output.shadowCoord = GetShadowCoord(posInputs);
    output.staticLightmapUV = input.staticLightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
    output.fogCoord = (half)ComputeFogFactorZ0ToFar(max(0.0, -posInputs.positionVS.z));
    output.positionCS = posInputs.positionCS;
    return output;
}

void InitializeSimpleLitInputData(Varyings input, half3 normalTS, out InputData inputData)
{
    half3 nWS = NormalizeNormalPerPixel((half3)input.normalWS);
    half3 tWS = (half3)SafeNormalize(input.tangentWS);
    half3 bWS = (half3)SafeNormalize(input.bitangentWS);
    half3x3 tbn = half3x3(tWS, bWS, nWS);
#ifdef _NORMALMAP
    nWS = (half3)SafeNormalize(mul(normalTS, tbn));
#endif
    inputData.positionWS = input.positionWS;
    inputData.positionCS = input.positionCS;
    inputData.normalWS = nWS;
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
    inputData.fogCoord = input.fogCoord;
    inputData.vertexLighting = half3(0.0h, 0.0h, 0.0h);
    inputData.bakedGI = SampleLightmap(input.staticLightmapUV, nWS);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    inputData.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);
    inputData.tangentToWorld = tbn;
}

half4 LitPassFragmentSimple(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    LODFadeCrossFade(input.positionCS);

    SurfaceData surfaceData;
    InitializeSimpleLitSurfaceData(input.uv, surfaceData);

    InputData inputData;
    InitializeSimpleLitInputData(input, surfaceData.normalTS, inputData);
    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);

    half4 color = UniversalFragmentBlinnPhong(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    color.a = OutputAlpha(color.a, _Surface > 0.5h);
    return color;
}

#endif
