Shader "Hidden/Universal Render Pipeline/FinalPost"
{
    Properties {}
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "FinalPost"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ _POINT_SAMPLING _RCAS _EASU_RCAS_AND_HDR_INPUT
            #pragma multi_compile_local_fragment _ _FXAA
            #pragma multi_compile_local_fragment _ _FILM_GRAIN
            #pragma multi_compile_local_fragment _ _DITHERING
            #pragma multi_compile_local_fragment _ _LINEAR_TO_SRGB_CONVERSION
            #pragma multi_compile_local_fragment _ _ENABLE_ALPHA_OUTPUT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);           SAMPLER(sampler_MainTex);
            TEXTURE2D(_BlitTexture);       SAMPLER(sampler_BlitTexture);
            TEXTURE2D(_Grain_Texture);     SAMPLER(sampler_Grain_Texture);
            TEXTURE2D(_Dithering_Texture); SAMPLER(sampler_Dithering_Texture);

            float4 _MainTex_TexelSize;
            float4 _BlitScaleBias;
            float4 _Grain_Params;
            float4 _Grain_TilingParams;
            float4 _Dithering_Params;
            float4 _FsrRcasConstants;
            float4 _FilmGrain_Params;

            struct Attributes { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.uv = v.uv;
                return o;
            }

            #include "Packages/com.unity.render-pipelines.universal/Shaders/PostProcessing/FXAA3_11.hlsl"

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                #if defined(_POINT_SAMPLING)
                    float2 texSize = max(_MainTex_TexelSize.zw, float2(1.0, 1.0));
                    uv = (floor(uv * texSize) + 0.5) / texSize;
                #endif

                float4 src = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float3 color = src.rgb;

                #if defined(_RCAS) || defined(_EASU_RCAS_AND_HDR_INPUT)
                    float2 t = _MainTex_TexelSize.xy;
                    float3 n = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(0.0, t.y)).rgb;
                    float3 s = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(0.0, t.y)).rgb;
                    float3 e = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(t.x, 0.0)).rgb;
                    float3 w = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(t.x, 0.0)).rgb;
                    float sharp = saturate(_FsrRcasConstants.x > 0.0 ? _FsrRcasConstants.x : 0.2);
                    color = max(0.0, color + (color * 4.0 - (n + s + e + w)) * (sharp * 0.15));
                #endif

                #if defined(_FXAA)
                    color = FilterFxaa(_MainTex, sampler_MainTex, uv, _MainTex_TexelSize.xy, color, src.rgb);
                #endif

                #if defined(_FILM_GRAIN)
                    float gIntensity = max(_FilmGrain_Params.x, _Grain_Params.x);
                    if (gIntensity > 1e-4)
                    {
                        float2 seed = uv * 512.0 + float2(_FilmGrain_Params.z, _FilmGrain_Params.w);
                        float grain = frac(sin(dot(seed, float2(12.9898, 78.233))) * 43758.5453) * 2.0 - 1.0;
                        float luma = dot(color, float3(0.2126, 0.7152, 0.0722));
                        float response = lerp(1.0, 1.0 - saturate(luma), max(_FilmGrain_Params.y, _Grain_Params.y));
                        color = saturate(color + grain * gIntensity * response * 0.12);
                    }
                #endif

                #if defined(_LINEAR_TO_SRGB_CONVERSION)
                    color = pow(max(color, 0.0), 1.0 / 2.2);
                #endif

                #if defined(_DITHERING)
                    float dither = frac(sin(dot(uv * _ScreenParams.xy, float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                    color += dither * (1.0 / 255.0);
                #endif

                #if defined(_ENABLE_ALPHA_OUTPUT)
                    return half4((half3)color, (half)src.a);
                #else
                    return half4((half3)color, 1.0h);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
