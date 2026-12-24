Shader "Hidden/Universal Render Pipeline/CameraMotionVectors"
{
    Properties {}
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Camera Motion Vectors"
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"

            TEXTURE2D(_CameraDepthTexture); SAMPLER(sampler_CameraDepthTexture);
            float4x4 _MotionInvViewProj;
            float _MotionReversedZ;

            struct Attributes { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float rawDepth = SAMPLE_TEXTURE2D(_CameraDepthTexture, sampler_CameraDepthTexture, i.uv).r;
                float2 ndcXY = i.uv * 2.0 - 1.0;
                float ndcZ = _MotionReversedZ > 0.5 ? (1.0 - rawDepth) * 2.0 - 1.0 : rawDepth * 2.0 - 1.0;
                float4 worldPosH = mul(_MotionInvViewProj, float4(ndcXY, ndcZ, 1.0));
                float3 worldPos = worldPosH.xyz / max(abs(worldPosH.w), 1e-6) * (worldPosH.w < 0.0 ? -1.0 : 1.0);

                float4 currClip = mul(_NonJitteredViewProjMatrix, float4(worldPos, 1.0));
                float4 prevClip = mul(_PrevViewProjMatrix, float4(worldPos, 1.0));
                // Both projections are GPU matrices. Use the same clip-to-UV
                // conversion as object motion so the origin is accounted for once.
                float2 velocity = CalcNdcMotionVectorFromCsPositions(currClip, prevClip);
                return half4((half)velocity.x, (half)velocity.y, 0.0h, 0.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
