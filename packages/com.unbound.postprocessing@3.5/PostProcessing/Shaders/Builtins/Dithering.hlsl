#ifndef UNBOUND_POSTFX_DITHERING_HLSL
#define UNBOUND_POSTFX_DITHERING_HLSL

TEXTURE2D_SAMPLER2D(_DitheringTex, sampler_DitheringTex);
float4 _Dithering_Coords;

float3 Dither(float3 color, float2 uv)
{
    float noise = SAMPLE_TEXTURE2D(_DitheringTex, sampler_DitheringTex, uv * _Dithering_Coords.xy + _Dithering_Coords.zw).a * 2.0 - 1.0;
    noise = sign(noise) * (1.0 - sqrt(1.0 - abs(noise)));
    return color + noise / 255.0;
}

#endif
