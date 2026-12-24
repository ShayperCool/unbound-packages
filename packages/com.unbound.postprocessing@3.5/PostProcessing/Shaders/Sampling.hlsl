#ifndef UNBOUND_POSTFX_SAMPLING_HLSL
#define UNBOUND_POSTFX_SAMPLING_HLSL

float KarisWeight(float3 c)
{
    float luma = dot(c, float3(0.2126729, 0.7151522, 0.0721750));
    return 1.0 / (1.0 + max(luma, 0.0));
}

float4 DownsampleBox13Tap(TEXTURE2D_ARGS(tex, samplerTex), float2 uv, float2 texelSize)
{
    float4 A = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2(-2.0, -2.0));
    float4 B = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 0.0, -2.0));
    float4 C = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 2.0, -2.0));
    float4 D = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2(-1.0, -1.0));
    float4 E = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 1.0, -1.0));
    float4 F = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2(-2.0,  0.0));
    float4 G = SAMPLE_TEXTURE2D(tex, samplerTex, uv);
    float4 H = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 2.0,  0.0));
    float4 I = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2(-1.0,  1.0));
    float4 J = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 1.0,  1.0));
    float4 K = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2(-2.0,  2.0));
    float4 L = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 0.0,  2.0));
    float4 M = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 2.0,  2.0));

    float2 div = (1.0 / 4.0) * float2(0.5, 0.125);
    float4 o = (D + E + I + J) * div.x;
    o += (A + B + G + F) * div.y;
    o += (B + C + H + G) * div.y;
    o += (F + G + L + K) * div.y;
    o += (G + H + M + L) * div.y;
    return o;
}

float4 DownsampleBox13TapKaris(TEXTURE2D_ARGS(tex, samplerTex), float2 uv, float2 texelSize)
{
    float4 A = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2(-2.0, -2.0));
    float4 B = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 0.0, -2.0));
    float4 C = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 2.0, -2.0));
    float4 D = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2(-1.0, -1.0));
    float4 E = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 1.0, -1.0));
    float4 F = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2(-2.0,  0.0));
    float4 G = SAMPLE_TEXTURE2D(tex, samplerTex, uv);
    float4 H = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 2.0,  0.0));
    float4 I = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2(-1.0,  1.0));
    float4 J = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 1.0,  1.0));
    float4 K = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2(-2.0,  2.0));
    float4 L = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 0.0,  2.0));
    float4 M = SAMPLE_TEXTURE2D(tex, samplerTex, uv + texelSize * float2( 2.0,  2.0));

    float4 g0 = (D + E + I + J) * 0.25;
    float4 g1 = (A + B + G + F) * 0.25;
    float4 g2 = (B + C + H + G) * 0.25;
    float4 g3 = (F + G + L + K) * 0.25;
    float4 g4 = (G + H + M + L) * 0.25;

    float w0 = 0.5   * KarisWeight(g0.rgb);
    float w1 = 0.125 * KarisWeight(g1.rgb);
    float w2 = 0.125 * KarisWeight(g2.rgb);
    float w3 = 0.125 * KarisWeight(g3.rgb);
    float w4 = 0.125 * KarisWeight(g4.rgb);
    float wSum = max(w0 + w1 + w2 + w3 + w4, 1e-5);

    return (g0 * w0 + g1 * w1 + g2 * w2 + g3 * w3 + g4 * w4) / wSum;
}

float4 DownsampleBox4Tap(TEXTURE2D_ARGS(tex, samplerTex), float2 uv, float2 texelSize)
{
    float4 d = texelSize.xyxy * float4(-1.0, -1.0, 1.0, 1.0);
    float4 s = SAMPLE_TEXTURE2D(tex, samplerTex, uv + d.xy);
    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv + d.zy);
    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv + d.xw);
    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv + d.zw);
    return s * 0.25;
}

float4 UpsampleTent(TEXTURE2D_ARGS(tex, samplerTex), float2 uv, float2 texelSize, float4 sampleScale)
{
    float4 d = texelSize.xyxy * float4(1.0, 1.0, -1.0, 0.0) * sampleScale;
    float4 s;
    s =  SAMPLE_TEXTURE2D(tex, samplerTex, uv - d.xy);
    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv - d.wy) * 2.0;
    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv - d.zy);

    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv + d.zw) * 2.0;
    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv) * 4.0;
    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv + d.xw) * 2.0;

    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv + d.zy);
    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv + d.wy) * 2.0;
    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv + d.xy);
    return s * (1.0 / 16.0);
}

float4 UpsampleBox(TEXTURE2D_ARGS(tex, samplerTex), float2 uv, float2 texelSize, float4 sampleScale)
{
    float4 d = texelSize.xyxy * float4(-1.0, -1.0, 1.0, 1.0) * (sampleScale * 0.5);
    float4 s = SAMPLE_TEXTURE2D(tex, samplerTex, uv + d.xy);
    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv + d.zy);
    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv + d.xw);
    s += SAMPLE_TEXTURE2D(tex, samplerTex, uv + d.zw);
    return s * 0.25;
}

#endif
