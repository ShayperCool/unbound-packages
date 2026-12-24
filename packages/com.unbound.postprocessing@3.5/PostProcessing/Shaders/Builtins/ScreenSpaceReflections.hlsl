#ifndef UNBOUND_POSTFX_SSR_HLSL
#define UNBOUND_POSTFX_SSR_HLSL

#include "../StdLib.hlsl"

TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
TEXTURE2D_SAMPLER2D(_CameraDepthTexture, sampler_CameraDepthTexture);
float4 _Params;  // x: vignette, y: distanceFade, z: maxMarchDist, w: maxIterations
float4 _Params2; // x: aspect, y: scale, z: thickness, w: unused

float4 FragSSR(VaryingsDefault i) : SV_Target
{
    float4 baseCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
    float d0 = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampler_CameraDepthTexture, i.texcoord));
    if (d0 <= 1e-4 || d0 > _Params.z)
        return baseCol;

    float2 edge = abs(i.texcoord * 2.0 - 1.0);
    float edgeFade = saturate(1.0 - max(edge.x, edge.y) * max(_Params.x, 0.01));
    float2 reflUv = float2(i.texcoord.x, saturate(1.0 - i.texcoord.y));
    float d1 = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampler_CameraDepthTexture, reflUv));
    float hit = step(abs(d1 - d0), max(_Params2.z, 0.5)) * edgeFade * 0.15;
    float4 reflCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, reflUv);
    return SafeHDR(lerp(baseCol, reflCol, hit));
}

#endif
