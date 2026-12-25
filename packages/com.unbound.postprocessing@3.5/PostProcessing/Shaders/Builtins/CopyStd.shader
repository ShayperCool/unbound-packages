Shader "Hidden/PostProcessing/CopyStd"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    HLSLINCLUDE
    #include "../StdLib.hlsl"

    float4x4 unity_MatrixVP;
    float4x4 unity_ObjectToWorld;
    TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
    float4 _MainTex_ST;

    struct AttributesStd
    {
        float4 vertex : POSITION;
        float2 texcoord : TEXCOORD0;
    };

    struct VaryingsStd
    {
        float4 vertex : SV_POSITION;
        float2 texcoord : TEXCOORD0;
    };

    VaryingsStd VertStd(AttributesStd v)
    {
        VaryingsStd o;
        float4 worldPos = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0));
        o.vertex = mul(unity_MatrixVP, worldPos);
        float2 uv = v.texcoord * _MainTex_ST.xy + _MainTex_ST.zw;
    #if defined(UNITY_UV_STARTS_AT_TOP) && UNITY_UV_STARTS_AT_TOP
        if (_ProjectionParams.x > 0.0)
            uv.y = 1.0 - uv.y;
    #endif
        o.texcoord = uv;
        return o;
    }

    float4 FragCopy(VaryingsStd i) : SV_Target
    {
        return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
    }

    float4 FragKillNaN(VaryingsStd i) : SV_Target
    {
        float4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
        if (AnyIsNan(color.rgb))
            color.rgb = float3(0.0, 0.0, 0.0);
        if (IsNanOrInf(color.a))
            color.a = 0.0;
        return color;
    }
    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // Pass 0: Standard copy
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertStd
            #pragma fragment FragCopy
            ENDHLSL
        }

        // Pass 1: Copy with NaN/Inf sanitization (stopNaNPropagation)
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertStd
            #pragma fragment FragKillNaN
            ENDHLSL
        }
    }
}
