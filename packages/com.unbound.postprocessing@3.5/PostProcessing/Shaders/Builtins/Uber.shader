Shader "Hidden/PostProcessing/Uber"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment Frag
            #pragma multi_compile __ BLOOM BLOOM_LOW
            #pragma multi_compile __ CHROMATIC_ABERRATION CHROMATIC_ABERRATION_LOW
            #pragma multi_compile __ COLOR_GRADING_HDR_2D COLOR_GRADING_HDR_3D COLOR_GRADING_LDR_2D
            #pragma multi_compile __ DISTORT
            #pragma multi_compile __ FINALPASS
            #pragma multi_compile __ GRAIN
            #pragma multi_compile __ VIGNETTE
            #pragma multi_compile __ STEREO_DOUBLEWIDE_TARGET
            #pragma multi_compile __ STEREO_INSTANCING_ENABLED

            #include "../StdLib.hlsl"
            #include "../Colors.hlsl"
            #include "../Sampling.hlsl"
            #include "Distortion.hlsl"
            #include "Dithering.hlsl"

            TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
            float4 _MainTex_TexelSize;

            TEXTURE2D_SAMPLER2D(_AutoExposureTex, sampler_AutoExposureTex);

            TEXTURE2D_SAMPLER2D(_BloomTex, sampler_BloomTex);
            float4 _BloomTex_TexelSize;
            TEXTURE2D_SAMPLER2D(_Bloom_DirtTex, sampler_Bloom_DirtTex);
            float4 _Bloom_DirtTileOffset;
            float4 _Bloom_Settings;
            float4 _Bloom_Color;

            TEXTURE2D_SAMPLER2D(_ChromaticAberration_SpectralLut, sampler_ChromaticAberration_SpectralLut);
            float _ChromaticAberration_Amount;

            float4 _Vignette_Color;
            float2 _Vignette_Center;
            float4 _Vignette_Settings;
            TEXTURE2D_SAMPLER2D(_Vignette_Mask, sampler_Vignette_Mask);
            float _Vignette_Opacity;
            float _Vignette_Mode;

            TEXTURE2D_SAMPLER2D(_GrainTex, sampler_GrainTex);
            float2 _Grain_Params1;
            float4 _Grain_Params2;

            TEXTURE2D_SAMPLER2D(_Lut2D, sampler_Lut2D);
            float3 _Lut2D_Params;
            TEXTURE3D_SAMPLER3D(_Lut3D, sampler_Lut3D);
            float2 _Lut3D_Params;
            float _PostExposure;

            float4 Frag(VaryingsDefault i) : SV_Target
            {
                float2 uv = Distort(i.texcoord);

                float autoExposure = SAMPLE_TEXTURE2D(_AutoExposureTex, sampler_AutoExposureTex, uv).r;
                if (autoExposure <= 0.0 || IsNanOrInf(autoExposure))
                    autoExposure = 1.0;

                float4 color = float4(0.0, 0.0, 0.0, 1.0);

            #if defined(CHROMATIC_ABERRATION)
                {
                    float2 coords = 2.0 * uv - 1.0;
                    float2 end = uv - coords * dot(coords, coords) * _ChromaticAberration_Amount;
                    float2 diff = end - uv;
                    int samples = clamp(int(length(_MainTex_TexelSize.zw * diff * 0.5)), 3, 16);
                    float2 delta = diff / samples;
                    float2 pos = uv;
                    float3 sum = 0.0;
                    float3 filterSum = 0.0;
                    for (int s = 0; s < samples; s++)
                    {
                        float t = (s + 0.5) / samples;
                        float3 w = SAMPLE_TEXTURE2D_LOD(_ChromaticAberration_SpectralLut, sampler_ChromaticAberration_SpectralLut, float2(t, 0.5), 0).rgb;
                        sum += SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, pos, 0).rgb * w;
                        filterSum += w;
                        pos += delta;
                    }
                    color.rgb = sum / max(filterSum, 1e-5);
                    color.a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
                }
            #elif defined(CHROMATIC_ABERRATION_LOW)
                {
                    float2 coords = 2.0 * uv - 1.0;
                    float2 end = uv - coords * dot(coords, coords) * _ChromaticAberration_Amount;
                    float2 delta = (end - uv) / 3.0;
                    float4 fA = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                    float4 fB = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + delta);
                    float4 fC = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + delta * 2.0);
                    color = float4(fA.r, fB.g, fC.b, fA.a);
                }
            #else
                color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
            #endif

                color = SafeHDR(color);

            #if defined(UNITY_COLORSPACE_GAMMA)
                if (abs(autoExposure - 1.0) > 1e-4)
                    color.rgb = LinearToSRGB(SRGBToLinear(max(color.rgb, 0.0)) * autoExposure);
            #else
                color.rgb *= autoExposure;
            #endif

            #if defined(BLOOM) || defined(BLOOM_LOW)
                {
                #if defined(BLOOM)
                    float4 bloom = UpsampleTent(TEXTURE2D_PARAM(_BloomTex, sampler_BloomTex), uv, _BloomTex_TexelSize.xy, _Bloom_Settings.xxxx);
                #else
                    float4 bloom = UpsampleBox(TEXTURE2D_PARAM(_BloomTex, sampler_BloomTex), uv, _BloomTex_TexelSize.xy, _Bloom_Settings.xxxx);
                #endif
                    float2 dirtUv = uv * _Bloom_DirtTileOffset.xy + _Bloom_DirtTileOffset.zw;
                    float3 dirt = SAMPLE_TEXTURE2D(_Bloom_DirtTex, sampler_Bloom_DirtTex, dirtUv).rgb * _Bloom_Settings.z;
                    bloom.rgb *= _Bloom_Settings.y * _Bloom_Color.rgb;
                    color.rgb += bloom.rgb + bloom.rgb * dirt;
                }
            #endif

            #if defined(COLOR_GRADING_HDR_2D)
                {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color.rgb = SRGBToLinear(max(color.rgb, 0.0));
                #endif
                    color.rgb *= _PostExposure;
                    float3 colorLog = saturate(LinearToLogC(max(color.rgb, 0.0)));
                    color.rgb = ApplyLut2D(TEXTURE2D_PARAM(_Lut2D, sampler_Lut2D), colorLog, _Lut2D_Params);
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color.rgb = LinearToSRGB(max(color.rgb, 0.0));
                #endif
                }
            #elif defined(COLOR_GRADING_HDR_3D)
                {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color.rgb = SRGBToLinear(max(color.rgb, 0.0));
                #endif
                    color.rgb *= _PostExposure;
                    float3 colorLog = saturate(LinearToLogC(max(color.rgb, 0.0)));
                    color.rgb = ApplyLut3D(TEXTURE3D_PARAM(_Lut3D, sampler_Lut3D), colorLog, _Lut3D_Params);
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color.rgb = LinearToSRGB(max(color.rgb, 0.0));
                #endif
                }
            #elif defined(COLOR_GRADING_LDR_2D)
                {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    float3 colorSrgb = saturate(max(color.rgb, 0.0));
                    color.rgb = LinearToSRGB(max(ApplyLut2D(TEXTURE2D_PARAM(_Lut2D, sampler_Lut2D), colorSrgb, _Lut2D_Params), 0.0));
                #else
                    float3 colorSrgb = saturate(LinearToSRGB(max(color.rgb, 0.0)));
                    color.rgb = ApplyLut2D(TEXTURE2D_PARAM(_Lut2D, sampler_Lut2D), colorSrgb, _Lut2D_Params);
                #endif
                }
            #endif

            #if defined(VIGNETTE)
                {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color.rgb = SRGBToLinear(max(color.rgb, 0.0));
                #endif
                    if (_Vignette_Mode < 0.5)
                    {
                        float2 d = abs(uv - _Vignette_Center) * _Vignette_Settings.x;
                        d.x *= _Vignette_Settings.w;
                        d = PositivePow(saturate(d), _Vignette_Settings.zz);
                        float vfactor = PositivePow(saturate(1.0 - dot(d, d)), _Vignette_Settings.y);
                        color.rgb *= lerp(_Vignette_Color.rgb, float3(1.0, 1.0, 1.0), vfactor);
                    }
                    else
                    {
                        float vfactor = SAMPLE_TEXTURE2D(_Vignette_Mask, sampler_Vignette_Mask, uv).a;
                        float3 newColor = lerp(_Vignette_Color.rgb, color.rgb, vfactor);
                        color.rgb = lerp(color.rgb, newColor, _Vignette_Opacity);
                    }
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color.rgb = LinearToSRGB(max(color.rgb, 0.0));
                #endif
                }
            #endif

            #if defined(GRAIN)
                {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color.rgb = SRGBToLinear(max(color.rgb, 0.0));
                #endif
                    float3 grain = SAMPLE_TEXTURE2D(_GrainTex, sampler_GrainTex, i.texcoord * _Grain_Params2.xy + _Grain_Params2.zw).rgb;
                    float lum = 1.0 - sqrt(saturate(Luminance(color.rgb)));
                    lum = lerp(1.0, lum, _Grain_Params1.x);
                    color.rgb += color.rgb * (grain * 2.0 - 1.0) * _Grain_Params1.y * 0.05 * lum;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color.rgb = LinearToSRGB(max(color.rgb, 0.0));
                #endif
                }
            #endif

            #if defined(FINALPASS)
                color.rgb = Dither(color.rgb, i.texcoord);
            #endif

                return SafeHDR(color);
            }
            ENDHLSL
        }
    }
}
