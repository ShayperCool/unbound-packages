#ifndef UNBOUND_URP_LIT_FORWARD_PASS_INCLUDED
#define UNBOUND_URP_LIT_FORWARD_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"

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
    float4 tangentWS        : TEXCOORD4;
    float2 staticLightmapUV : TEXCOORD6;
    half fogCoord           : TEXCOORD7;
    float4 positionCS       : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings LitPassVertex(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
    float3 tangent = TransformObjectToWorldDir(input.tangentOS.xyz);
    output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
    output.positionWS = posInputs.positionWS;
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.tangentWS = float4(tangent, UrpTangentSign(input.tangentOS.w));
    output.shadowCoord = GetShadowCoord(posInputs);
    output.staticLightmapUV = input.staticLightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
    output.fogCoord = (half)ComputeFogFactorZ0ToFar(max(0.0, -posInputs.positionVS.z));
    output.positionCS = posInputs.positionCS;
    return output;
}

void BuildLitInputData(Varyings input, SurfaceData surfaceData, out InputData inputData)
{
    half3 nWS = NormalizeNormalPerPixel((half3)input.normalWS);
    half3x3 tbn = UrpInterpolatedTangentFrame(input.normalWS, input.tangentWS);
    #ifdef _NORMALMAP
        nWS = (half3)SafeNormalize(mul(surfaceData.normalTS, tbn));
    #endif

    inputData.positionWS = input.positionWS;
    inputData.positionCS = input.positionCS;
    inputData.normalWS = nWS;
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    #if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
        inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
    #else
        inputData.shadowCoord = input.shadowCoord;
    #endif
    inputData.fogCoord = input.fogCoord;
    inputData.vertexLighting = half3(0.0h, 0.0h, 0.0h);
    inputData.bakedGI = SampleLightmap(input.staticLightmapUV, nWS);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    inputData.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);
    inputData.tangentToWorld = tbn;
}

half4 LitPassFragment(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(input.uv, surfaceData);

    InputData inputData;
    BuildLitInputData(input, surfaceData, inputData);

    half4 color = UniversalFragmentPBR(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    #if defined(_SURFACE_TYPE_TRANSPARENT)
        color.a = OutputAlpha(color.a, true);
    #else
        color.a = OutputAlpha(color.a, _Surface > 0.5h);
    #endif
    return color;
}

FragmentOutput LitGBufferPassFragment(Varyings input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(input.uv, surfaceData);

    InputData inputData;
    BuildLitInputData(input, surfaceData, inputData);

    return UniversalFragmentGBuffer(inputData, surfaceData);
}

#endif
