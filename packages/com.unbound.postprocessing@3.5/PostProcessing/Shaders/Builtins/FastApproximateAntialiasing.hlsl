#ifndef UNBOUND_POSTFX_FXAA_HLSL
#define UNBOUND_POSTFX_FXAA_HLSL

float FxaaLuma(float3 rgb)
{
    return dot(rgb, float3(0.299, 0.587, 0.114));
}

float4 ApplyFXAA(TEXTURE2D_ARGS(tex, samplerTex), float2 uv, float2 texelSize)
{
    float4 center = SAMPLE_TEXTURE2D(tex, samplerTex, uv);
    float3 rgbNW = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2(-1.0, -1.0)).rgb;
    float3 rgbNE = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 1.0, -1.0)).rgb;
    float3 rgbSW = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2(-1.0,  1.0)).rgb;
    float3 rgbSE = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 1.0,  1.0)).rgb;

    float lumaM  = FxaaLuma(center.rgb);
    float lumaNW = FxaaLuma(rgbNW);
    float lumaNE = FxaaLuma(rgbNE);
    float lumaSW = FxaaLuma(rgbSW);
    float lumaSE = FxaaLuma(rgbSE);

    float lumaMin = min(lumaM, min(min(lumaNW, lumaNE), min(lumaSW, lumaSE)));
    float lumaMax = max(lumaM, max(max(lumaNW, lumaNE), max(lumaSW, lumaSE)));
    float range = lumaMax - lumaMin;
    if (range < max(0.0312, lumaMax * 0.125))
        return center;

    float2 dir;
    dir.x = -((lumaNW + lumaNE) - (lumaSW + lumaSE));
    dir.y =  ((lumaNW + lumaSW) - (lumaNE + lumaSE));
    float dirReduce = max((lumaNW + lumaNE + lumaSW + lumaSE) * 0.03125, 1.0 / 128.0);
    float rcpDirMin = 1.0 / (min(abs(dir.x), abs(dir.y)) + dirReduce);
    dir = clamp(dir * rcpDirMin, -8.0, 8.0) * texelSize;

    float3 rgbA = 0.5 * (
        SAMPLE_TEXTURE2D(tex, samplerTex, uv + dir * (1.0 / 3.0 - 0.5)).rgb +
        SAMPLE_TEXTURE2D(tex, samplerTex, uv + dir * (2.0 / 3.0 - 0.5)).rgb
    );
    float3 rgbB = rgbA * 0.5 + 0.25 * (
        SAMPLE_TEXTURE2D(tex, samplerTex, uv + dir * -0.5).rgb +
        SAMPLE_TEXTURE2D(tex, samplerTex, uv + dir *  0.5).rgb
    );
    float lumaB = FxaaLuma(rgbB);
    float3 finalRgb = (lumaB < lumaMin || lumaB > lumaMax) ? rgbA : rgbB;
    return float4(finalRgb, center.a);
}

#endif
