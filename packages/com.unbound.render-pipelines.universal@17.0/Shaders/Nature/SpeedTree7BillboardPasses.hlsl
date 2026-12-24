// MIT License - Clean-room Unbound Universal RP SpeedTree 7 billboard passes.
#ifndef UNBOUND_URP_SPEEDTREE7_BILLBOARD_PASSES_INCLUDED
#define UNBOUND_URP_SPEEDTREE7_BILLBOARD_PASSES_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Nature/SpeedTree7BillboardInput.hlsl"

struct SpeedTreeBillboardAttributes
{
    float4 positionOS : POSITION;
    float2 texcoord   : TEXCOORD0;
    float3 texcoord1  : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct SpeedTreeBillboardVaryings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 normalWS   : TEXCOORD2;
    half fogCoord     : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

SpeedTreeBillboardVaryings SpeedTree7BillboardVert(SpeedTreeBillboardAttributes input)
{
    SpeedTreeBillboardVaryings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    float3 posOS = ComputeSpeedTree7BillboardPosOS(input.texcoord.xy - 0.5, input.positionOS.xyz);
    VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
    output.positionCS = posInputs.positionCS;
    output.positionWS = posInputs.positionWS;
    output.normalWS = TransformObjectToWorldNormal(SafeNormalize(unity_BillboardNormal + float3(0.0, 0.001, 0.0)));
    output.uv = ComputeSpeedTree7BillboardUV(input.texcoord.xy, unity_BillboardCameraParams.x);
    output.fogCoord = (half)ComputeFogFactorZ0ToFar(max(0.0, -posInputs.positionVS.z));
    return output;
}

half4 SpeedTree7BillboardFrag(SpeedTreeBillboardVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    SurfaceData surfaceData;
    InitializeSpeedTree7SurfaceData(input.uv, UNITY_MATRIX_M._m03_m13_m23, surfaceData);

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

    half4 color = UniversalFragmentPBR(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, input.fogCoord);
    return color;
}

#endif
