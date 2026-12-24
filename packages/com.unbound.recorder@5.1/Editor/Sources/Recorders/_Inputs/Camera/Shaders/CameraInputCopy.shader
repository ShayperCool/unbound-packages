// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

Shader "Hidden/Recorder/Inputs/CameraInput/Copy"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile ___ TRANSPARENCY_ON
            #pragma multi_compile ___ VERTICAL_FLIP

            #include "UnityCG.cginc"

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
                #if defined(VERTICAL_FLIP)
                o.uv.y = 1.0 - o.uv.y;
                #endif
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 col = tex2D(_MainTex, i.uv);
                #if !defined(TRANSPARENCY_ON)
                col.a = 1.0;
                #endif
                return col;
            }
            ENDCG
        }
    }
}
