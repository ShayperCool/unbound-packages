Shader "Hidden/PostProcessing/Debug/Overlays"
{
    HLSLINCLUDE
    #include "../StdLib.hlsl"
    TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
    TEXTURE2D_SAMPLER2D(_CameraDepthTexture, sampler_CameraDepthTexture);
    TEXTURE2D_SAMPLER2D(_CameraDepthNormalsTexture, sampler_CameraDepthNormalsTexture);
    TEXTURE2D_SAMPLER2D(_CameraGBufferTexture2, sampler_CameraGBufferTexture2);
    TEXTURE2D_SAMPLER2D(_CameraMotionVectorsTexture, sampler_CameraMotionVectorsTexture);
    float4 _Params;

    float4 FragDepth(VaryingsDefault i) : SV_Target
    {
        float d = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampler_CameraDepthTexture, i.texcoord);
        float v = _Params.x > 0.5 ? Linear01Depth(d) : d;
        return float4(v, v, v, 1.0);
    }

    float4 FragNormals(VaryingsDefault i) : SV_Target
    {
    #if defined(SOURCE_GBUFFER)
        float3 n = SAMPLE_TEXTURE2D(_CameraGBufferTexture2, sampler_CameraGBufferTexture2, i.texcoord).rgb;
        return float4(n, 1.0);
    #else
        float4 dn = SAMPLE_TEXTURE2D(_CameraDepthNormalsTexture, sampler_CameraDepthNormalsTexture, i.texcoord);
        return float4(dn.xy, sqrt(saturate(1.0 - dot(dn.xy, dn.xy))), 1.0);
    #endif
    }

    float4 FragMotion(VaryingsDefault i) : SV_Target
    {
        float2 mv = SAMPLE_TEXTURE2D(_CameraMotionVectorsTexture, sampler_CameraMotionVectorsTexture, i.texcoord).rg * _Params.x;
        float mag = saturate(length(mv) * 4.0);
        return float4(saturate(mv.x * 2.0 + 0.5), saturate(mv.y * 2.0 + 0.5), mag, 1.0);
    }

    float4 FragNan(VaryingsDefault i) : SV_Target
    {
        float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
        if (AnyIsNan(c.rgb)) return float4(1.0, 0.0, 1.0, 1.0);
        return c;
    }

    float4 FragDeuteranopia(VaryingsDefault i) : SV_Target
    {
        float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
        float3 sim = float3(
            0.625 * c.r + 0.375 * c.g,
            0.700 * c.r + 0.300 * c.g,
            0.300 * c.g + 0.700 * c.b
        );
        return float4(lerp(c.rgb, sim, _Params.x), c.a);
    }

    float4 FragProtanopia(VaryingsDefault i) : SV_Target
    {
        float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
        float3 sim = float3(
            0.567 * c.r + 0.433 * c.g,
            0.558 * c.r + 0.442 * c.g,
            0.242 * c.g + 0.758 * c.b
        );
        return float4(lerp(c.rgb, sim, _Params.x), c.a);
    }

    float4 FragTritanopia(VaryingsDefault i) : SV_Target
    {
        float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
        float3 sim = float3(
            0.950 * c.r + 0.050 * c.g,
            0.433 * c.g + 0.567 * c.b,
            0.475 * c.g + 0.525 * c.b
        );
        return float4(lerp(c.rgb, sim, _Params.x), c.a);
    }
    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragDepth
            ENDHLSL
        }
        Pass { HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragNormals
            #pragma multi_compile __ SOURCE_GBUFFER
            ENDHLSL
        }
        Pass { HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragMotion
            ENDHLSL
        }
        Pass { HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragNan
            ENDHLSL
        }
        Pass { HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragDeuteranopia
            ENDHLSL
        }
        Pass { HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragProtanopia
            ENDHLSL
        }
        Pass { HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragTritanopia
            ENDHLSL
        }
    }
}
