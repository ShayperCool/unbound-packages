// SPDX-License-Identifier: MIT
Shader "Hidden/Universal Tests/Shadow Depth"
{
    SubShader
    {
        Pass
        {
            Cull Off ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            Texture2D<float> _MainTex;
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.uv = uv;
                return o;
            }
            float Frag(Varyings i) : SV_Target
            {
                uint width, height;
                _MainTex.GetDimensions(width, height);
                return _MainTex.Load(int3(i.uv * float2(width, height), 0));
            }
            ENDHLSL
        }
    }
}
