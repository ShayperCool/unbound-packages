// MIT License - Clean-room Unbound Universal RP Stencil Deferred shading pass.
#ifndef UNBOUND_URP_STENCIL_DEFERRED_INCLUDED
#define UNBOUND_URP_STENCIL_DEFERRED_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/Utils/Deferred.hlsl"

float4 _DeferredLightPos;
float4 _DeferredLightColor;
float4 _DeferredLightAtten;
float4 _DeferredLightSpotDir;

struct StencilDeferredAttributes
{
    float4 positionOS : POSITION;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct StencilDeferredVaryings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

StencilDeferredVaryings StencilDeferredVert(StencilDeferredAttributes input)
{
    StencilDeferredVaryings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
    output.uv = input.uv;
    return output;
}

half4 StencilDeferredFrag(StencilDeferredVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    float2 uv = input.uv;
    float rawDepth = SAMPLE_TEXTURE2D(_DeferredDepthTexture, sampler_DeferredDepthTexture, uv).r;
    if ((_DeferredReversedZ > 0.5) ? (rawDepth <= 1e-6) : (rawDepth >= 1.0 - 1e-6))
        discard;

    half4 gb0 = (half4)SAMPLE_TEXTURE2D(_GBuffer0, sampler_GBuffer0, uv);
    half4 gb1 = (half4)SAMPLE_TEXTURE2D(_GBuffer1, sampler_GBuffer1, uv);
    half4 gb2 = (half4)SAMPLE_TEXTURE2D(_GBuffer2, sampler_GBuffer2, uv);
    half4 gb3 = (half4)SAMPLE_TEXTURE2D(_GBuffer3, sampler_GBuffer3, uv);

    float3 posWS = ReconstructDeferredPositionWS(uv, rawDepth);
    half3 normalWS = UnpackDeferredNormalWS(gb2.rgb);
    half3 viewDirWS = GetWorldSpaceNormalizeViewDir(posWS);

    BRDFData brdf;
    UnpackGBufferToBRDF(gb0, gb1, gb2.a, brdf);

    half residualSSAO = ComputeDeferredResidualSSAO(gb1.a, uv);
    half3 color = gb3.rgb * residualSSAO;

    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(uv);
    float4 shadowCoord = TransformWorldToShadowCoord(posWS);
    Light mainLight = GetMainLight(shadowCoord, posWS, half4(1.0h, 1.0h, 1.0h, 1.0h));
    mainLight.color *= aoFactor.directAmbientOcclusion;
    color += LightingPhysicallyBased(brdf, mainLight, normalWS, viewDirWS);

    float viewDist = max(0.0, -TransformWorldToView(posWS).z);
    half fogFactor = (half)ComputeFogFactorZ0ToFar(viewDist);
    color = MixFog(color, fogFactor);
    return half4(color, 1.0h);
}

#endif
