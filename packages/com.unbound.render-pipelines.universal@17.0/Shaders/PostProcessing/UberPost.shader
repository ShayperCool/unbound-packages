Shader "Hidden/Universal Render Pipeline/UberPost"
{
    Properties {}
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "UberPost"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _DISTORTION
            #pragma multi_compile_local _ _CHROMATIC_ABERRATION
            #pragma multi_compile_local _ _BLOOM_LQ _BLOOM_HQ _BLOOM_LQ_DIRT _BLOOM_HQ_DIRT
            #pragma multi_compile_local _ _HDR_GRADING _TONEMAP_ACES _TONEMAP_NEUTRAL
            #pragma multi_compile_local _ _FILM_GRAIN
            #pragma multi_compile_local _ _DITHERING
            #pragma multi_compile_local _ _LINEAR_TO_SRGB_CONVERSION
            #pragma multi_compile_local _ _USE_FAST_SRGB_LINEAR_CONVERSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);          SAMPLER(sampler_MainTex);
            TEXTURE2D(_Bloom_Texture);    SAMPLER(sampler_Bloom_Texture);
            TEXTURE2D(_LensDirt_Texture); SAMPLER(sampler_LensDirt_Texture);
            TEXTURE2D(_InternalLut);      SAMPLER(sampler_InternalLut);

            float4 _Bloom_Params; // x: intensity, y: scatter, z: threshold, w: active
            float4 _Bloom_Tint;
            float4 _Bloom_Texture_TexelSize;
            float4 _LensDirt_Params; // xy: scale, zw: offset (cover-aspect fitted)
            float  _LensDirt_Intensity;
            float4 _InternalLut_Params; // x: 1/(N*N), y: 1/N, z: N-1 (0 when LDR LUT skipped), w: 2^postExposure
            float4 _Vignette_Params1;   // rgb: sRGB color, w: roundness (aspect if rounded else 1.0)
            float4 _Vignette_Params2;   // xy: center, z: intensity * 3.0 (0 when inactive), w: smoothness * 5.0
            float _ChromaticAberration_Params;
            float4 _FilmGrain_Params;
            float4 _LensDistortion_Params; // x: theta, y: sigma, z: invScale, w: intensity
            float4 _LensDistortion_Center; // xy: signed offset, z: xMult, w: yMult

            struct Attributes { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.uv = v.uv;
                return o;
            }

            // ARRI Alexa LogC EI 1000 (SPEC_PROTOCOLS_ADDENDUM.md §3.2)
            float3 LinearToLogCHDR(float3 x)
            {
                const float a = 5.555556;
                const float b = 0.047996;
                const float c = 0.244161;
                const float d = 0.386036;
                return saturate(c * log10(max(a * x + b, 1e-6)) + d);
            }

            float3 ApplyInternalLut2D(float3 uvw, float3 scaleOffset)
            {
                uvw.z *= scaleOffset.z;
                float shift = floor(uvw.z);
                float fracZ = uvw.z - shift;
                float2 baseUV = uvw.xy * scaleOffset.z * scaleOffset.xy + scaleOffset.xy * 0.5;
                baseUV.x += shift * scaleOffset.y;
                float3 s0 = SAMPLE_TEXTURE2D_LOD(_InternalLut, sampler_InternalLut, baseUV, 0).rgb;
                float3 s1 = SAMPLE_TEXTURE2D_LOD(_InternalLut, sampler_InternalLut, baseUV + float2(scaleOffset.y, 0.0), 0).rgb;
                return lerp(s0, s1, fracZ);
            }

            #include "Packages/com.unity.render-pipelines.universal/Shaders/PostProcessing/NeutralTonemap.hlsl"

            // 4-tap hardware-bilinear cubic B-spline bicubic filter (texSize = (w, h, 1/w, 1/h))
            float3 UrpSampleBloomBicubic(float2 uv, float4 texSize)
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

                float3 c00 = SAMPLE_TEXTURE2D(_Bloom_Texture, sampler_Bloom_Texture, float2(t0.x, t0.y)).rgb;
                float3 c10 = SAMPLE_TEXTURE2D(_Bloom_Texture, sampler_Bloom_Texture, float2(t1.x, t0.y)).rgb;
                float3 c01 = SAMPLE_TEXTURE2D(_Bloom_Texture, sampler_Bloom_Texture, float2(t0.x, t1.y)).rgb;
                float3 c11 = SAMPLE_TEXTURE2D(_Bloom_Texture, sampler_Bloom_Texture, float2(t1.x, t1.y)).rgb;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    c00 *= c00; c10 *= c10; c01 *= c01; c11 *= c11;
                #endif

                return max((c00 * s0.x + c10 * s1.x) * s0.y + (c01 * s0.x + c11 * s1.x) * s1.y, 0.0);
            }

            float2 DistortUV(float2 uv)
            {
                #if defined(_DISTORTION)
                    // Offset the lens axis in signed screen units after scaling.
                    float2 scaled = (uv - 0.5) * _LensDistortion_Params.z + 0.5;
                    float2 ray = (scaled - 0.5 - _LensDistortion_Center.xy) * _LensDistortion_Center.zw;
                    float r = length(ray);
                    float theta = _LensDistortion_Params.x;
                    float sigma = _LensDistortion_Params.y;
                    if (r == 0.0) return scaled;
                    // The positive radial map regularizes the denominator with
                    // the smallest normal value representable in binary16.
                    float factor = _LensDistortion_Params.w > 0.0
                        ? tan(r * theta) / (r * sigma + 6.103515625e-5)
                        : atan(r * sigma) / (r * theta);
                    return scaled + ray * (factor - 1.0);
                #endif
                return uv;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = DistortUV(i.uv);
                float4 src = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float3 color = src.rgb;

                // 1. Chromatic aberration (URP 17 3-tap radial split)
                #if defined(_CHROMATIC_ABERRATION)
                    if (_ChromaticAberration_Params > 1e-5)
                    {
                        float2 coords = 2.0 * i.uv - 1.0;
                        float2 end = i.uv - coords * dot(coords, coords) * _ChromaticAberration_Params;
                        float2 delta = (end - i.uv) * (1.0 / 3.0);
                        color.g = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, DistortUV(i.uv + delta)).g;
                        color.b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, DistortUV(i.uv + 2.0 * delta)).b;
                    }
                #endif

                // 1b. Convert Gamma-space scene color to linear before Bloom, Vignette, PostExposure & Tonemapping (SPEC_PROTOCOLS_ADDENDUM.md §3.2)
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color = SRGBToLinear(max(color, 0.0));
                #endif

                // 2. Bloom (+ optional cover-aspect-fitted Lens Dirt)
                // SPEC_PROTOCOLS_ADDENDUM.md §3.2: bicubic runs ONLY under _BLOOM_HQ; _BLOOM_HQ_DIRT uses bilinear.
                #if defined(_BLOOM_HQ)
                    if (_Bloom_Params.w > 0.5 && _Bloom_Params.x > 0.0)
                    {
                        float3 bloomSample = UrpSampleBloomBicubic(uv, _Bloom_Texture_TexelSize.zwxy);
                        float3 bloom = bloomSample * (_Bloom_Params.x * _Bloom_Tint.rgb);
                        color += bloom;
                    }
                #elif defined(_BLOOM_LQ) || defined(_BLOOM_LQ_DIRT) || defined(_BLOOM_HQ_DIRT)
                    if (_Bloom_Params.w > 0.5 && _Bloom_Params.x > 0.0)
                    {
                        float3 bloomSample = SAMPLE_TEXTURE2D(_Bloom_Texture, sampler_Bloom_Texture, uv).rgb;
                        #if defined(UNITY_COLORSPACE_GAMMA)
                            bloomSample *= bloomSample;
                        #endif
                        float3 bloom = bloomSample * (_Bloom_Params.x * _Bloom_Tint.rgb);
                        color += bloom;
                        #if defined(_BLOOM_LQ_DIRT) || defined(_BLOOM_HQ_DIRT)
                            float2 dirtUV = uv * _LensDirt_Params.xy + _LensDirt_Params.zw;
                            float3 dirtSample = SAMPLE_TEXTURE2D(_LensDirt_Texture, sampler_LensDirt_Texture, dirtUV).rgb;
                            #if defined(UNITY_COLORSPACE_GAMMA)
                                dirtSample = SRGBToLinear(max(dirtSample, 0.0));
                            #endif
                            float3 dirt = dirtSample * _LensDirt_Intensity;
                            color += dirt * bloom;
                        #endif
                    }
                #endif

                // 3. Vignette (URP 17 dynamic uniform branch, NO _VIGNETTE keyword)
                if (_Vignette_Params2.z > 0.0)
                {
                    float2 dist = abs(uv - _Vignette_Params2.xy) * _Vignette_Params2.z;
                    dist.x *= _Vignette_Params1.w;
                    float vfactor = pow(saturate(1.0 - dot(dist, dist)), max(_Vignette_Params2.w, 0.01));
                    color = color * lerp(_Vignette_Params1.rgb, float3(1.0, 1.0, 1.0), vfactor);
                }

                // 4. Color Grading & Tonemapping (postExposure applied BEFORE LUT lookup)
                color *= max(_InternalLut_Params.w, 0.0);

                #if defined(_HDR_GRADING)
                    float3 logC = LinearToLogCHDR(max(color, 0.0));
                    color = ApplyInternalLut2D(logC, _InternalLut_Params.xyz);
                #else
                    #if defined(_TONEMAP_ACES)
                        color = AcesTonemap(unity_to_ACES(max(color, 0.0)));
                    #elif defined(_TONEMAP_NEUTRAL)
                        color = saturate(ApplyNeutralTonemap(color));
                    #endif
                    if (_InternalLut_Params.z > 0.5)
                    {
                        color = ApplyInternalLut2D(saturate(color), _InternalLut_Params.xyz);
                    }
                #endif

                // 5. Film Grain
                #if defined(_FILM_GRAIN)
                    if (_FilmGrain_Params.x > 1e-4)
                    {
                        float n = frac(sin(dot(uv * 1024.0, float2(12.9898, 78.233))) * 43758.5453) * 2.0 - 1.0;
                        float luma = saturate(dot(color, float3(0.2126, 0.7152, 0.0722)));
                        float resp = lerp(1.0, 1.0 - luma, saturate(_FilmGrain_Params.y));
                        color = max(color + n * _FilmGrain_Params.x * 0.12 * resp, 0.0);
                    }
                #endif

                // 6. Optional sRGB output conversion (required in UNITY_COLORSPACE_GAMMA or _LINEAR_TO_SRGB_CONVERSION)
                #if defined(UNITY_COLORSPACE_GAMMA) || defined(_LINEAR_TO_SRGB_CONVERSION)
                    #if defined(_USE_FAST_SRGB_LINEAR_CONVERSION)
                        color = FastLinearToSRGB(max(color, 0.0));
                    #else
                        color = LinearToSRGB(max(color, 0.0)) + min(color, 0.0) * 12.92;
                    #endif
                #endif

                // 7. Optional triangular dithering
                #if defined(_DITHERING)
                    float d1 = frac(sin(dot(i.pos.xy, float2(12.9898, 78.233))) * 43758.5453);
                    float d2 = frac(sin(dot(i.pos.xy + 1.37, float2(39.346, 11.135))) * 43758.5453);
                    color = max(color + (d1 + d2 - 1.0) / 255.0, 0.0);
                #endif

                return half4((half3)color, (half)src.a);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
