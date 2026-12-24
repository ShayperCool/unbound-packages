Shader "Hidden/Universal Tests/Implicit"
{
    Properties { _BaseMap("Map",2D)="white" {} }
    SubShader
    {
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Project
            #pragma fragment Sample
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Pixel { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Pixel Project(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Pixel o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.uv = uv;
                return o;
            }
            float4 Sample(Pixel i) : SV_Target { return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); }
            ENDHLSL
        }
    }
}
