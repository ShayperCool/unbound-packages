Shader "Hidden/Universal Render Pipeline/Bloom"
{
    Properties {}
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex);         SAMPLER(sampler_MainTex);
        TEXTURE2D(_SourceTexLowMip); SAMPLER(sampler_SourceTexLowMip);
        float4 _Bloom_Params;   // x: threshold, y: knee, z: clamp, w: scatter
        float4 _BloomTexelSize; // xy: 1/w, 1/h, zw: w, h (source texture dimensions)

        struct Attributes { float4 pos : POSITION; float2 uv : TEXCOORD0; };
        struct Varyings   { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.pos = TransformObjectToHClip(v.pos.xyz);
            o.uv = v.uv;
            return o;
        }

        half3 UrpEncodeBloomHDR(half3 color)
        {
            #if defined(UNITY_COLORSPACE_GAMMA)
                return sqrt(max(color, 0.0h));
            #else
                return max(color, 0.0h);
            #endif
        }

        half3 UrpDecodeBloomHDR(half3 color)
        {
            #if defined(UNITY_COLORSPACE_GAMMA)
                return color * color;
            #else
                return color;
            #endif
        }

        float2 UrpBloomClampUVForBilinear(float2 uv, float2 texelSize)
        {
            float2 halfTexel = texelSize * 0.5;
            return clamp(uv, halfTexel, float2(1.0, 1.0) - halfTexel);
        }

        // 4-tap hardware-bilinear cubic B-spline bicubic filter (texSize = (w, h, 1/w, 1/h))
        half3 UrpSampleTexture2DBicubic(TEXTURE2D_PARAM(tex, samp), float2 uv, float4 texSize)
        {
            float2 tc = uv * texSize.xy - 0.5;
            float2 f = frac(tc);
            float2 baseCoord = tc - f;
            float2 f2 = f * f;
            float2 f3 = f2 * f;

            float2 w0 = (1.0 / 6.0) * (-f3 + 3.0 * f2 - 3.0 * f + 1.0);
            float2 w1 = (1.0 / 6.0) * (3.0 * f3 - 6.0 * f2 + 4.0);
            float2 w2 = (1.0 / 6.0) * (-3.0 * f3 + 3.0 * f2 + 3.0 * f + 1.0);
            float2 w3 = (1.0 / 6.0) * f3;

            float2 s0 = w0 + w1;
            float2 s1 = w2 + w3;
            float2 o0 = -1.0 + w1 / max(s0, float2(1e-6, 1e-6));
            float2 o1 =  1.0 + w3 / max(s1, float2(1e-6, 1e-6));

            float2 halfTexel = texSize.zw * 0.5;
            float2 t0 = clamp((baseCoord + o0 + 0.5) * texSize.zw, halfTexel, float2(1.0, 1.0) - halfTexel);
            float2 t1 = clamp((baseCoord + o1 + 0.5) * texSize.zw, halfTexel, float2(1.0, 1.0) - halfTexel);

            half3 c00 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(tex, samp, float2(t0.x, t0.y)).rgb);
            half3 c10 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(tex, samp, float2(t1.x, t0.y)).rgb);
            half3 c01 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(tex, samp, float2(t0.x, t1.y)).rgb);
            half3 c11 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(tex, samp, float2(t1.x, t1.y)).rgb);

            half3 res = (c00 * (half)s0.x + c10 * (half)s1.x) * (half)s0.y
                      + (c01 * (half)s0.x + c11 * (half)s1.x) * (half)s1.y;
            return max(res, 0.0h);
        }

        half3 ApplyBloomThreshold(half3 c)
        {
            c = min(max(c, 0.0h), (half3)_Bloom_Params.zzz);
            half brightness = max(c.r, max(c.g, c.b));
            half threshold = (half)_Bloom_Params.x;
            half knee = (half)_Bloom_Params.y;
            half soft = clamp(brightness - threshold + knee, 0.0h, 2.0h * knee);
            soft = (soft * soft) / (4.0h * knee + 1e-4h);
            half contribution = max(soft, brightness - threshold) / max(brightness, 1e-4h);
            return max(c * contribution, 0.0h);
        }
        ENDHLSL

        // Pass 0: Prefilter (13-tap dual-box filter under _BLOOM_HQ per SPEC_PROTOCOLS_ADDENDUM.md §3.2; 1-tap bilinear in LQ)
        Pass
        {
            Name "Bloom Prefilter"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragPrefilter
            #pragma multi_compile_local_fragment _ _BLOOM_HQ

            half4 FragPrefilter(Varyings i) : SV_Target
            {
                #if defined(_BLOOM_HQ)
                    float2 d = _BloomTexelSize.xy;
                    float2 uv = i.uv;
                    half3 A = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(uv + float2(-d.x, -d.y), d)).rgb;
                    half3 B = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(uv + float2( 0.0, -d.y), d)).rgb;
                    half3 C = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(uv + float2( d.x, -d.y), d)).rgb;
                    half3 D = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(uv + float2(-0.5 * d.x, -0.5 * d.y), d)).rgb;
                    half3 E = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(uv + float2( 0.5 * d.x, -0.5 * d.y), d)).rgb;
                    half3 F = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(uv + float2(-d.x,  0.0), d)).rgb;
                    half3 G = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(uv, d)).rgb;
                    half3 H = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(uv + float2( d.x,  0.0), d)).rgb;
                    half3 I = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(uv + float2(-0.5 * d.x,  0.5 * d.y), d)).rgb;
                    half3 J = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(uv + float2( 0.5 * d.x,  0.5 * d.y), d)).rgb;
                    half3 K = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(uv + float2(-d.x,  d.y), d)).rgb;
                    half3 L = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(uv + float2( 0.0,  d.y), d)).rgb;
                    half3 M = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(uv + float2( d.x,  d.y), d)).rgb;

                    half3 c = (D + E + I + J) * 0.125h
                            + (A + B + F + G) * 0.03125h
                            + (B + C + G + H) * 0.03125h
                            + (F + G + K + L) * 0.03125h
                            + (G + H + L + M) * 0.03125h;
                #else
                    half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;
                #endif
                return half4(UrpEncodeBloomHDR(ApplyBloomThreshold(c)), 1.0h);
            }
            ENDHLSL
        }

        // Pass 1: Horizontal Separable 9-Tap Gaussian Blur (MipDown[i-1] -> MipUp[i], no keywords!)
        Pass
        {
            Name "Bloom Blur Horizontal"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragBlurH

            half4 FragBlurH(Varyings i) : SV_Target
            {
                float2 srcTexel = _BloomTexelSize.xy;
                float tsX = srcTexel.x * 2.0;

                half3 c0 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv + float2(-4.0 * tsX, 0.0), srcTexel)).rgb);
                half3 c1 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv + float2(-3.0 * tsX, 0.0), srcTexel)).rgb);
                half3 c2 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv + float2(-2.0 * tsX, 0.0), srcTexel)).rgb);
                half3 c3 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv + float2(-1.0 * tsX, 0.0), srcTexel)).rgb);
                half3 c4 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv,                           srcTexel)).rgb);
                half3 c5 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv + float2( 1.0 * tsX, 0.0), srcTexel)).rgb);
                half3 c6 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv + float2( 2.0 * tsX, 0.0), srcTexel)).rgb);
                half3 c7 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv + float2( 3.0 * tsX, 0.0), srcTexel)).rgb);
                half3 c8 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv + float2( 4.0 * tsX, 0.0), srcTexel)).rgb);

                half3 sum = (c0 + c8) * 0.01621622h
                          + (c1 + c7) * 0.05405405h
                          + (c2 + c6) * 0.12162162h
                          + (c3 + c5) * 0.19459459h
                          + c4        * 0.22702703h;

                return half4(UrpEncodeBloomHDR(sum), 1.0h);
            }
            ENDHLSL
        }

        // Pass 2: Vertical Separable 5-Tap Bilinear-Equivalent Gaussian Blur (MipUp[i] -> MipDown[i], no keywords!)
        Pass
        {
            Name "Bloom Blur Vertical"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragBlurV

            half4 FragBlurV(Varyings i) : SV_Target
            {
                float2 srcTexel = _BloomTexelSize.xy;
                float tsY = srcTexel.y;

                half3 c0 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv + float2(0.0, -3.23076923 * tsY), srcTexel)).rgb);
                half3 c1 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv + float2(0.0, -1.38461538 * tsY), srcTexel)).rgb);
                half3 c2 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv,                                   srcTexel)).rgb);
                half3 c3 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv + float2(0.0,  1.38461538 * tsY), srcTexel)).rgb);
                half3 c4 = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UrpBloomClampUVForBilinear(i.uv + float2(0.0,  3.23076923 * tsY), srcTexel)).rgb);

                half3 sum = (c0 + c4) * 0.07027027h
                          + (c1 + c3) * 0.31621622h
                          + c2        * 0.22702703h;

                return half4(UrpEncodeBloomHDR(sum), 1.0h);
            }
            ENDHLSL
        }

        // Pass 3: Upsample (4-tap cubic B-spline bicubic under _BLOOM_HQ; single bilinear tap in LQ)
        Pass
        {
            Name "Bloom Upsample"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragUp
            #pragma multi_compile_local_fragment _ _BLOOM_HQ

            half4 FragUp(Varyings i) : SV_Target
            {
                half3 highMip = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb);
                #if defined(_BLOOM_HQ)
                    half3 lowMip = UrpSampleTexture2DBicubic(TEXTURE2D_ARGS(_SourceTexLowMip, sampler_SourceTexLowMip), i.uv, _BloomTexelSize.zwxy);
                #else
                    half3 lowMip = UrpDecodeBloomHDR(SAMPLE_TEXTURE2D(_SourceTexLowMip, sampler_SourceTexLowMip, i.uv).rgb);
                #endif

                half3 result = lerp(highMip, lowMip, (half)_Bloom_Params.w);
                return half4(UrpEncodeBloomHDR(result), 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
