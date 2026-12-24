// MIT License - Clean-room Unbound Universal RP particle shading helpers.
#ifndef UNBOUND_URP_PARTICLES_INCLUDED
#define UNBOUND_URP_PARTICLES_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

struct ParticleParams
{
    half4 baseColor;
    half4 vertexColor;
    half4 colorAddSubDiff;
    float2 uv;
    float2 uv2;
    float blend;
    float4 projectedPosition;
};

ParticleParams InitParticleParams(half4 baseColor, half4 vertexColor, float2 uv, float2 uv2, float blend, float4 projectedPosition)
{
    ParticleParams p;
    p.baseColor = baseColor;
    p.vertexColor = vertexColor;
    p.colorAddSubDiff = half4(0.0h, 0.0h, 0.0h, 0.0h);
    p.uv = uv;
    p.uv2 = uv2;
    p.blend = blend;
    p.projectedPosition = projectedPosition;
    return p;
}

half4 BlendTexture(TEXTURE2D(tex), SAMPLER(samp), float2 uv, float2 uv2, float blend)
{
    half4 color = (half4)SAMPLE_TEXTURE2D(tex, samp, uv);
#if defined(_FLIPBOOKBLENDING_ON)
    half4 color2 = (half4)SAMPLE_TEXTURE2D(tex, samp, uv2);
    color = lerp(color, color2, (half)blend);
#endif
    return color;
}

half4 MixParticleColor(half4 baseColor, half4 particleColor, half4 colorAddSubDiff)
{
#if defined(_COLOROVERLAY_ON)
    half4 color = baseColor;
    color.rgb = lerp(color.rgb, particleColor.rgb, particleColor.a);
    return color;
#elif defined(_COLORCOLOR_ON)
    half4 color = baseColor;
    half lum = dot(color.rgb, half3(0.2126h, 0.7152h, 0.0722h));
    color.rgb = lerp(color.rgb, particleColor.rgb * lum, particleColor.a);
    return color;
#elif defined(_COLORADDSUBDIFF_ON)
    half4 color = baseColor;
    color.rgb = baseColor.rgb + particleColor.rgb * colorAddSubDiff.x;
    color.rgb = lerp(color.rgb, abs(color.rgb), colorAddSubDiff.y);
    color.a *= particleColor.a;
    return color;
#else
    return baseColor * particleColor;
#endif
}

half SoftParticles(float near, float far, float4 projection)
{
    half fade = 1.0h;
    if (near > 0.0 || far > 0.0)
    {
        float2 screenUV = projection.xy / max(projection.w, FLT_EPS);
        float rawDepth = SampleSceneDepth(screenUV);
        float sceneZ = LinearEyeDepth(rawDepth, _ZBufferParams);
        float partZ = max(projection.w, 0.0);
        fade = (half)saturate((sceneZ - partZ - near) / max(far - near, 1e-4));
    }
    return fade;
}

half CameraFade(float near, float far, float4 projection)
{
    half fade = 1.0h;
    if (near > 0.0 || far > 0.0)
    {
        float dist = max(projection.w, 0.0);
        fade = (half)saturate((dist - near) / max(far - near, 1e-4));
    }
    return fade;
}

#endif
