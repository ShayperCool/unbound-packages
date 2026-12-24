Shader "Hidden/PostProcessing/TemporalAntialiasing"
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
            TEXTURE2D_SAMPLER2D(_HistoryTex, sampler_HistoryTex);
            TEXTURE2D_SAMPLER2D(_CameraMotionVectorsTexture, sampler_CameraMotionVectorsTexture);
            float4 _MainTex_TexelSize;
            float2 _Jitter;
            float _Sharpness;
            float4 _FinalBlendParameters;

            float4 Frag(VaryingsDefault i) : SV_Target
            {
                float2 uv = i.texcoord - _Jitter;
                float4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float2 motion = SAMPLE_TEXTURE2D(_CameraMotionVectorsTexture, sampler_CameraMotionVectorsTexture, i.texcoord).rg;
                float4 history = SAMPLE_TEXTURE2D(_HistoryTex, sampler_HistoryTex, i.texcoord - motion);

                // 3x3 neighborhood clamp to avoid ghosting
                float2 ts = _MainTex_TexelSize.xy;
                float4 cL = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(ts.x, 0.0));
                float4 cR = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(ts.x, 0.0));
                float4 cT = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(0.0, ts.y));
                float4 cB = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(0.0, ts.y));
                float4 cMin = min(color, min(min(cL, cR), min(cT, cB)));
                float4 cMax = max(color, max(max(cL, cR), max(cT, cB)));
                history = clamp(history, cMin, cMax);

                float motionLen = length(motion);
                float blend = lerp(_FinalBlendParameters.x, _FinalBlendParameters.y, saturate(motionLen * _FinalBlendParameters.z));
                return SafeHDR(lerp(color, history, clamp(blend, 0.0, 0.99)));
            }
            ENDHLSL
        }
    }
}
