Shader "Hidden/PostProcessing/Texture2DLerp"
{
    HLSLINCLUDE
    #include "../StdLib.hlsl"
    TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
    TEXTURE2D_SAMPLER2D(_To, sampler_To);
    float _Interp;
    float4 _TargetColor;

    float4 FragLerpTex(VaryingsDefault i) : SV_Target
    {
        float4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
        float4 b = SAMPLE_TEXTURE2D(_To, sampler_To, i.texcoord);
        return lerp(a, b, _Interp);
    }

    float4 FragLerpColor(VaryingsDefault i) : SV_Target
    {
        float4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
        return lerp(a, _TargetColor, _Interp);
    }
    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragLerpTex
            ENDHLSL
         }
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragLerpColor
            ENDHLSL
         }
    }
}
