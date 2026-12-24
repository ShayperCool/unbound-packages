Shader "Hidden/Universal Tests/Camera Coverage"
{
    Properties { _FogTint("Tint", Color) = (0,0,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        struct Vertex { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
        struct Pixel { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
        Pixel Project(Vertex v)
        {
            Pixel o;
            o.positionCS = TransformObjectToHClip(v.positionOS);
            o.uv = v.uv;
            return o;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex Project
            #pragma fragment Depth
            half4 Depth(Pixel i) : SV_Target
            {
                clip(i.uv.x - 0.5);
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Project
            #pragma fragment Opaque
            half4 Opaque(Pixel i) : SV_Target { return half4(0,1,0,1); }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="CoverageFog" }
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Fullscreen
            #pragma fragment Fog
            float4 _FogTint;
            TEXTURE2D(_BlitTexture); SAMPLER(sampler_BlitTexture);
            Pixel Fullscreen(uint id : SV_VertexID)
            {
                Pixel o;
                o.uv = float2((id << 1) & 2, id & 2);
                o.positionCS = float4(o.uv * 2 - 1, 0, 1);
                #if UNITY_UV_STARTS_AT_TOP
                    o.uv.y = 1 - o.uv.y;
                #endif
                return o;
            }
            half4 Fog(Pixel i) : SV_Target
            {
                return lerp(SAMPLE_TEXTURE2D(_BlitTexture,sampler_BlitTexture,i.uv), _FogTint, 0.5);
            }
            ENDHLSL
        }
    }
}
