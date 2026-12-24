// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

Shader "Hidden/BeautyShot/Accumulate"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _OfsX ("Offset X", Float) = 0
        _OfsY ("Offset Y", Float) = 0
        _Width ("Width", Float) = 1
        _Height ("Height", Float) = 1
        _Scale ("Scale", Float) = 1
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile ___ VERTICAL_FLIP
            #pragma multi_compile ___ SRGB_CONVERSION
            #pragma multi_compile ___ LINEAR_CONVERSION

            #include "UnityCG.cginc"
            #include "../../Camera/Shaders/CUColorConversions.cginc"

            sampler2D _MainTex;
            sampler2D _PreviousTexture;
            float _OfsX;
            float _OfsY;
            float _Width;
            float _Height;
            float _Scale;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 srcUv = i.uv;
                #if defined(VERTICAL_FLIP)
                srcUv.y = 1.0 - srcUv.y;
                #endif
                float2 sampleUv = srcUv * float2(_Width, _Height) + float2(_OfsX, _OfsY);
                float4 src = tex2D(_MainTex, sampleUv);
                #if defined(SRGB_CONVERSION)
                src.rgb = CU_LinearToSRGB(src.rgb);
                #elif defined(LINEAR_CONVERSION)
                src.rgb = CU_SRGBToLinear(src.rgb);
                #endif
                float4 prev = tex2D(_PreviousTexture, i.uv);
                return prev + src * _Scale;
            }
            ENDCG
        }
    }
}
