Shader "Hidden/PostProcessing/FinalPass"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment Frag
            #pragma multi_compile __ FXAA FXAA_LOW
            #pragma multi_compile __ FXAA_KEEP_ALPHA FXAA_NO_ALPHA
            #pragma multi_compile __ STEREO_DOUBLEWIDE_TARGET
            #pragma multi_compile __ STEREO_INSTANCING_ENABLED

            #include "../StdLib.hlsl"
            #include "Dithering.hlsl"
            #include "FastApproximateAntialiasing.hlsl"

            TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
            float4 _MainTex_TexelSize;

            float4 Frag(VaryingsDefault i) : SV_Target
            {
                float4 color;
            #if defined(FXAA) || defined(FXAA_LOW)
                color = ApplyFXAA(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy);
            #else
                color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
            #endif

            #if defined(FXAA_NO_ALPHA)
                color.a = 1.0;
            #endif

                color.rgb = Dither(color.rgb, i.texcoord);
                return SafeHDR(color);
            }
            ENDHLSL
        }
    }
}
