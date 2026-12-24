Shader "Hidden/PostProcessing/MotionBlur"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment Frag
            #include "../StdLib.hlsl"

            TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
            TEXTURE2D_SAMPLER2D(_CameraMotionVectorsTexture, sampler_CameraMotionVectorsTexture);
            float _VelocityScale;
            float _LoopCount;

            float4 Frag(VaryingsDefault i) : SV_Target
            {
                float2 vel = SAMPLE_TEXTURE2D(_CameraMotionVectorsTexture, sampler_CameraMotionVectorsTexture, i.texcoord).rg * _VelocityScale;
                int count = max(int(_LoopCount), 2);
                float4 acc = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
                for (int k = 1; k < count; k++)
                {
                    float t = (float(k) / float(count)) - 0.5;
                    acc += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord + vel * t);
                }
                return acc / float(count);
            }
            ENDHLSL
        }
    }
}
