Shader "Hidden/PostProcessing/MultiScaleVO"
{
    HLSLINCLUDE
    #include "../StdLib.hlsl"
    TEXTURE2D_SAMPLER2D(_MSVOcclusionTexture, sampler_MSVOcclusionTexture);
    TEXTURE2D_SAMPLER2D(_CameraDepthTexture, sampler_CameraDepthTexture);
    float4 _AOColor;
    float4 _AOParams;   // x: intensity
    float4 _AOProjInfo; // x: near, y: far, z: tanHalfFov, w: isOrtho

    float4 FragComposite(VaryingsDefault i) : SV_Target
    {
        float rawAO = saturate(SAMPLE_TEXTURE2D(_MSVOcclusionTexture, sampler_MSVOcclusionTexture, i.texcoord).r);
        // Apply volumetric intensity exponent once at final full-res composite (90deg corner rawAO=0.75 -> ~0.27 at intensity=1)
        float intensity = max(_AOParams.x, 0.0);
        float ao = PositivePow(rawAO, intensity * 4.5);
        return float4(lerp(_AOColor.rgb, float3(1.0, 1.0, 1.0), ao), 1.0);
    }

    float4 FragLinearizeDepth(VaryingsDefault i) : SV_Target
    {
        float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampler_CameraDepthTexture, i.texcoord);
        float eyeDepth;
        if (_AOProjInfo.w > 0.5)
        {
        #if defined(UNITY_REVERSED_Z)
            float l01 = 1.0 - raw;
        #else
            float l01 = raw;
        #endif
            eyeDepth = lerp(_AOProjInfo.x, _AOProjInfo.y, l01);
        }
        else
        {
            float l01 = Linear01Depth(raw);
            eyeDepth = (l01 >= 0.9995) ? _AOProjInfo.y : LinearEyeDepth(raw);
        }
        return float4(eyeDepth, 0.0, 0.0, 1.0);
    }
    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Blend Zero SrcColor
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragComposite
            #pragma multi_compile __ APPLY_FORWARD_FOG
            #pragma multi_compile __ FOG_LINEAR FOG_EXP FOG_EXP2
            ENDHLSL
        }
        Pass
        {
            Blend Zero SrcColor
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragComposite
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragLinearizeDepth
            ENDHLSL
        }
    }
}
