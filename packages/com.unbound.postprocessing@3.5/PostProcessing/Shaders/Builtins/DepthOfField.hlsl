#ifndef UNBOUND_POSTFX_DOF_HLSL
#define UNBOUND_POSTFX_DOF_HLSL

#include "../StdLib.hlsl"
#include "DiskKernels.hlsl"

TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
TEXTURE2D_SAMPLER2D(_CameraDepthTexture, sampler_CameraDepthTexture);
TEXTURE2D_SAMPLER2D(_CoCTex, sampler_CoCTex);
TEXTURE2D_SAMPLER2D(_DepthOfFieldTex, sampler_DepthOfFieldTex);
float4 _MainTex_TexelSize;
float4 _CoCTex_TexelSize;
float4 _DepthOfFieldTex_TexelSize;

float _Distance;
float _LensCoeff;
float _MaxCoC;
float _RcpMaxCoC;
float _RcpAspect;

float4 FragCoC(VaryingsDefault i) : SV_Target
{
    float rawDepth = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampler_CameraDepthTexture, i.texcoord);
    float depth = LinearEyeDepth(rawDepth);
    float coc = (depth - _Distance) * _LensCoeff / max(depth, 1e-4);
    return clamp(coc, -_MaxCoC, _MaxCoC);
}

float4 FragPrefilter(VaryingsDefault i) : SV_Target
{
    // 4-tap box downsample from full-res to half-res with anti-flicker luminance weighting
    // and signed min/max CoC preservation so foreground blur edges survive downsampling.
    float3 duv = _MainTex_TexelSize.xyx * float3(0.5, 0.5, -0.5);
    float2 uv0 = i.texcoord - duv.xy;
    float2 uv1 = i.texcoord - duv.zy;
    float2 uv2 = i.texcoord + duv.zy;
    float2 uv3 = i.texcoord + duv.xy;

    float3 c0 = SafeHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv0).rgb);
    float3 c1 = SafeHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv1).rgb);
    float3 c2 = SafeHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv2).rgb);
    float3 c3 = SafeHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv3).rgb);

    float coc0 = SAMPLE_TEXTURE2D(_CoCTex, sampler_CoCTex, uv0).r;
    float coc1 = SAMPLE_TEXTURE2D(_CoCTex, sampler_CoCTex, uv1).r;
    float coc2 = SAMPLE_TEXTURE2D(_CoCTex, sampler_CoCTex, uv2).r;
    float coc3 = SAMPLE_TEXTURE2D(_CoCTex, sampler_CoCTex, uv3).r;

    float cocMin = min(min(coc0, coc1), min(coc2, coc3));
    float cocMax = max(max(coc0, coc1), max(coc2, coc3));
    float coc = (-cocMin > cocMax) ? cocMin : cocMax;

    // Weight taps by CoC consistency instead of luminance Karis suppression so bright far HDR bokeh retains full energy
    float w0 = 1.0 / (1.0 + abs(coc0 - coc) * _RcpMaxCoC * 4.0);
    float w1 = 1.0 / (1.0 + abs(coc1 - coc) * _RcpMaxCoC * 4.0);
    float w2 = 1.0 / (1.0 + abs(coc2 - coc) * _RcpMaxCoC * 4.0);
    float w3 = 1.0 / (1.0 + abs(coc3 - coc) * _RcpMaxCoC * 4.0);

    float3 avg = (c0 * w0 + c1 * w1 + c2 * w2 + c3 * w3) / max(w0 + w1 + w2 + w3, 1e-5);

    return float4(avg, coc);
}

float4 FragBokeh(VaryingsDefault i) : SV_Target
{
    float4 center = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
    float centerCoC = center.a;

    float3 bgAcc = float3(0.0, 0.0, 0.0);
    float3 fgAcc = float3(0.0, 0.0, 0.0);
    float bgWeight = 0.0;
    float fgWeight = 0.0;

    // Standard Sousa / Takahashi concentric-disk Bokeh gather:
    // Smooth AA margin of 1 half-res texel (2 full-res pixels) prevents ring stepping without inflating silhouettes.
    float margin = _MainTex_TexelSize.y * 1.0;

    [unroll]
    for (int k = 0; k < kSampleCount; k++)
    {
        float2 offset = kDiskKernel[k];
        float dist = length(offset) * _MaxCoC;
        float2 sampleUv = i.texcoord + offset * _MaxCoC * float2(_RcpAspect, 1.0);
        float4 s = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, sampleUv);
        float sampleCoC = s.a;

        // Background gather: clamp sample CoC by centerCoC so blurred background never leaks onto sharp foreground
        float bgCoC = max(min(centerCoC, sampleCoC), 0.0);
        float bw = smoothstep(dist - margin, dist + margin, bgCoC);
        bgAcc += s.rgb * bw;
        bgWeight += bw;

        // Foreground gather: near-field samples (sampleCoC < 0) dilate naturally across their exact CoC radius
        float fgCoC = max(-sampleCoC, 0.0);
        float fw = smoothstep(dist - margin, dist + margin, fgCoC);
        fgAcc += s.rgb * fw;
        fgWeight += fw;
    }

    float3 bgColor = (bgWeight > 1e-4) ? (bgAcc / bgWeight) : center.rgb;
    float3 fgColor = (fgWeight > 1e-4) ? (fgAcc / fgWeight) : center.rgb;

    // Exact area-coverage foreground alpha: PI * fgWeight / kSampleCount (saturates smoothly at 1.0 on full-CoC near edges)
    float fgAlpha = saturate(fgWeight * (PI / float(kSampleCount)));
    float fgBlend = (centerCoC < -_MainTex_TexelSize.y * 0.25) ? 1.0 : fgAlpha;
    float3 combined = lerp(bgColor, fgColor, fgBlend);

    return float4(SafeHDR(combined), fgAlpha);
}

float4 FragPostfilter(VaryingsDefault i) : SV_Target
{
    float4 o = _MainTex_TexelSize.xyxy * float4(-0.5, -0.5, 0.5, 0.5);
    float4 s = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord + o.xy);
    s += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord + o.zy);
    s += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord + o.xw);
    s += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord + o.zw);
    return s * 0.25;
}

float4 FragCombine(VaryingsDefault i) : SV_Target
{
    float4 src = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
    float4 dof = SAMPLE_TEXTURE2D(_DepthOfFieldTex, sampler_DepthOfFieldTex, i.texcoord);
    float coc = SAMPLE_TEXTURE2D(_CoCTex, sampler_CoCTex, i.texcoord).r;

    // Smooth blend from full-res sharp source to half-res bokeh:
    // - In-focus plane (|coc| < 1px): 0.0 (razor sharp)
    // - Background (coc > 0) and foreground interior (coc < 0): ramps cleanly across 1px..2px CoC
    // - Foreground exterior dilation halo: uses dof.a smoothly
    float ffa = smoothstep(_MainTex_TexelSize.y, _MainTex_TexelSize.y * 2.0, abs(coc));
    float blend = max(ffa, dof.a);
    float3 result = lerp(src.rgb, dof.rgb, saturate(blend));
    return float4(SafeHDR(result), src.a);
}

#endif
