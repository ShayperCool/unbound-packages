// MIT License - Clean-room Unbound Universal RP Terrain Waving Grass passes.
#ifndef UNBOUND_URP_WAVING_GRASS_PASSES_INCLUDED
#define UNBOUND_URP_WAVING_GRASS_PASSES_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/WavingGrassInput.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    half4 color       : COLOR;
    float2 texcoord   : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 normalWS   : TEXCOORD2;
    half4 color       : COLOR;
    half fogCoord     : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings WavingGrassVert(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    half waveAmt;
    float3 displacedOS = input.positionOS.xyz + ComputeWavingGrassOffset(input.positionOS.xyz, input.color.a, waveAmt);
    VertexPositionInputs posInputs = GetVertexPositionInputs(displacedOS);
    output.positionCS = posInputs.positionCS;
    output.positionWS = posInputs.positionWS;
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.uv = TRANSFORM_TEX(input.texcoord, _MainTex);
    output.color = half4(lerp(input.color.rgb, _WavingTint.rgb, waveAmt * 0.5h), input.color.a);
    output.fogCoord = (half)ComputeFogFactorZ0ToFar(max(0.0, -posInputs.positionVS.z));
    return output;
}

half4 WavingGrassFrag(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    half4 tex = (half4)SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
    half alpha = tex.a * input.color.a;
    AlphaDiscard(alpha, max(_Cutoff, 0.001h));

    SurfaceData surfaceData;
    surfaceData.albedo = tex.rgb * input.color.rgb;
    surfaceData.alpha = alpha;
    surfaceData.metallic = 0.0h;
    surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
    surfaceData.smoothness = 0.1h;
    surfaceData.normalTS = half3(0.0h, 0.0h, 1.0h);
    surfaceData.occlusion = 1.0h;
    surfaceData.emission = half3(0.0h, 0.0h, 0.0h);
    surfaceData.clearCoatMask = 0.0h;
    surfaceData.clearCoatSmoothness = 0.0h;

    half3 nWS = NormalizeNormalPerPixel((half3)input.normalWS);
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
    inputData.tangentToWorld = half3x3(1,0,0, 0,1,0, 0,0,1);

    half4 color = UniversalFragmentBlinnPhong(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, input.fogCoord);
    return color;
}

#endif
