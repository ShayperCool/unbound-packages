// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

Shader "Hidden/Recorder/PostProcessor"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile ___ CONVERT_TO_SRGB
            #pragma multi_compile ___ DROP_ALPHA
            #pragma multi_compile ___ FLIP_Y

            #include "UnityCG.cginc"
            #include "../../Camera/Shaders/CUColorConversions.cginc"

            sampler2D _MainTex;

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
                #if defined(FLIP_Y)
                o.uv.y = 1.0 - o.uv.y;
                #endif
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 col = tex2D(_MainTex, i.uv);
                #if defined(CONVERT_TO_SRGB)
                col.rgb = CU_LinearToSRGB(col.rgb);
                #endif
                #if defined(DROP_ALPHA)
                col.a = 1.0;
                #endif
                return col;
            }
            ENDCG
        }
    }
}
