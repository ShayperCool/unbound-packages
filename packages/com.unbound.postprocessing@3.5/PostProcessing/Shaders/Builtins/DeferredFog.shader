Shader "Hidden/PostProcessing/DeferredFog"
{
    HLSLINCLUDE
    #include "../StdLib.hlsl"
    #include "Fog.hlsl"

    TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
    TEXTURE2D_SAMPLER2D(_CameraDepthTexture, sampler_CameraDepthTexture);

    float4 FragFog(VaryingsDefault i, bool excludeSkybox)
    {
        float4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
        float rawDepth = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampler_CameraDepthTexture, i.texcoord);
        float eyeDepth = LinearEyeDepth(rawDepth);
        float fogFactor = ComputeFogFactor(eyeDepth);
        if (excludeSkybox && Linear01Depth(rawDepth) > 0.999)
            return col;
        return float4(lerp(_FogColor.rgb, col.rgb, fogFactor), col.a);
    }

    float4 FragIncludeSky(VaryingsDefault i) : SV_Target { return FragFog(i, false); }
    float4 FragExcludeSky(VaryingsDefault i) : SV_Target { return FragFog(i, true); }
    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragIncludeSky
            #pragma multi_compile __ FOG_LINEAR FOG_EXP FOG_EXP2
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragExcludeSky
            #pragma multi_compile __ FOG_LINEAR FOG_EXP FOG_EXP2
            ENDHLSL
        }
    }
}
