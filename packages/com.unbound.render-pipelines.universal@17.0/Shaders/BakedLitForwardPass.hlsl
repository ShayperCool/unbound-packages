// MIT License - Clean-room Unbound Universal RP BakedLit Forward pass.
#ifndef UNBOUND_URP_BAKED_LIT_FORWARD_PASS_INCLUDED
#define UNBOUND_URP_BAKED_LIT_FORWARD_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"

struct Attributes
{
    float4 positionOS       : POSITION;
    float3 normalOS         : NORMAL;
    float4 tangentOS        : TANGENT;
    float2 uv               : TEXCOORD0;
    float2 staticLightmapUV : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float2 uv               : TEXCOORD0;
    float3 positionWS       : TEXCOORD1;
    float3 normalWS         : TEXCOORD2;
    float3 tangentWS        : TEXCOORD3;
    float3 bitangentWS      : TEXCOORD4;
    float2 staticLightmapUV : TEXCOORD5;
    half fogCoord           : TEXCOORD6;
    float4 positionCS       : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings BakedLitForwardPassVertex(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
    VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
    output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
    output.positionWS = posInputs.positionWS;
    output.normalWS = normInputs.normalWS;
    output.tangentWS = normInputs.tangentWS;
    output.bitangentWS = normInputs.bitangentWS;
    output.staticLightmapUV = input.staticLightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
    output.fogCoord = (half)ComputeFogFactorZ0ToFar(max(0.0, -posInputs.positionVS.z));
    output.positionCS = posInputs.positionCS;
    return output;
}

half4 BakedLitForwardPassFragment(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    LODFadeCrossFade(input.positionCS);

    SurfaceData surfaceData;
    InitializeBakedLitSurfaceData(input.uv, surfaceData);

    half3 nWS = NormalizeNormalPerPixel((half3)input.normalWS);
    half3 tWS = (half3)SafeNormalize(input.tangentWS);
    half3 bWS = (half3)SafeNormalize(input.bitangentWS);
    half3x3 tbn = half3x3(tWS, bWS, nWS);
#ifdef _NORMALMAP
    nWS = (half3)SafeNormalize(mul(surfaceData.normalTS, tbn));
#endif

    InputData inputData;
    inputData.positionWS = input.positionWS;
    inputData.positionCS = input.positionCS;
    inputData.normalWS = nWS;
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    inputData.shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
    inputData.fogCoord = input.fogCoord;
    inputData.vertexLighting = half3(0.0h, 0.0h, 0.0h);
    inputData.bakedGI = SampleLightmap(input.staticLightmapUV, nWS);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    inputData.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);
    inputData.tangentToWorld = tbn;

    ApplyDecalToBaseColorAndNormal(input.positionCS, surfaceData.albedo, nWS);
    inputData.normalWS = nWS;

    half4 color = UniversalFragmentBakedLit(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, input.fogCoord);
    color.a = OutputAlpha(color.a, _Surface > 0.5h);
    return color;
}

#endif
