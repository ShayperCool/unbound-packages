Shader "Hidden/PostProcessing/Bloom"
{
    HLSLINCLUDE
    #include "../StdLib.hlsl"
    #include "../Colors.hlsl"
    #include "../Sampling.hlsl"

    TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
    TEXTURE2D_SAMPLER2D(_BloomTex, sampler_BloomTex);
    TEXTURE2D_SAMPLER2D(_AutoExposureTex, sampler_AutoExposureTex);

    float4 _MainTex_TexelSize;
    float _SampleScale;
    float4 _Threshold;
    float4 _Params;
    float4 _ColorFilter;

    float4 Prefilter(float4 color, float2 uv)
    {
        color = SafeHDR(color);
        float autoExposure = SAMPLE_TEXTURE2D(_AutoExposureTex, sampler_AutoExposureTex, uv).r;
        if (autoExposure <= 0.0 || IsNanOrInf(autoExposure))
            autoExposure = 1.0;
        color.rgb *= autoExposure;
        color.rgb = min(_Params.x, SafeHDR(color.rgb));
        color.rgb = QuadraticThreshold(color.rgb, _Threshold.x, _Threshold.yzw);
        return color;
    }

    float4 FragPrefilter13(VaryingsDefault i) : SV_Target
    {
        float4 color = DownsampleBox13TapKaris(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy);
        return Prefilter(color, i.texcoord);
    }

    float4 FragPrefilter4(VaryingsDefault i) : SV_Target
    {
        float4 color = DownsampleBox4Tap(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy);
        return Prefilter(color, i.texcoord);
    }

    float4 FragDownsample13(VaryingsDefault i) : SV_Target
    {
        return SafeHDR(DownsampleBox13Tap(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy));
    }

    float4 FragDownsample4(VaryingsDefault i) : SV_Target
    {
        return SafeHDR(DownsampleBox4Tap(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy));
    }

    float4 FragUpsampleTent(VaryingsDefault i) : SV_Target
    {
        float4 bloom = UpsampleTent(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy, _SampleScale.xxxx);
        float4 base = SAMPLE_TEXTURE2D(_BloomTex, sampler_BloomTex, i.texcoord);
        return SafeHDR(bloom + base);
    }

    float4 FragUpsampleBox(VaryingsDefault i) : SV_Target
    {
        float4 bloom = UpsampleBox(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy, _SampleScale.xxxx);
        float4 base = SAMPLE_TEXTURE2D(_BloomTex, sampler_BloomTex, i.texcoord);
        return SafeHDR(bloom + base);
    }

    float4 FragDebugThreshold(VaryingsDefault i) : SV_Target
    {
        float4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
        return Prefilter(color, i.texcoord);
    }

    float4 FragDebugBuffer(VaryingsDefault i) : SV_Target
    {
        float4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
        return float4(color.rgb * _ColorFilter.rgb, 1.0);
    }
    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragPrefilter13
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragPrefilter4
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragDownsample13
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragDownsample4
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragUpsampleTent
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragUpsampleBox
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragDebugThreshold
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragDebugBuffer
            ENDHLSL
        }
    }
}
