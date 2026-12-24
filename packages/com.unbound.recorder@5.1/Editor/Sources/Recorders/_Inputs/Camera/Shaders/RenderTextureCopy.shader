// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

Shader "Hidden/RenderTextureCopy"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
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
            #include "CUColorConversions.cginc"

            sampler2D _MainTex;
            float4 _Color;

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
                #if defined(VERTICAL_FLIP)
                o.uv.y = 1.0 - o.uv.y;
                #endif
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 col = tex2D(_MainTex, i.uv) * _Color;
                #if defined(SRGB_CONVERSION)
                col.rgb = CU_LinearToSRGB(col.rgb);
                #elif defined(LINEAR_CONVERSION)
                col.rgb = CU_SRGBToLinear(col.rgb);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
