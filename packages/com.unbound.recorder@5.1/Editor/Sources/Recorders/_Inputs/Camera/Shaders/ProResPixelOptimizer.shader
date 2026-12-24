// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

Shader "Hidden/Recorder/ProResPixelOptimizer"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile ___ RGB24_TO_2VUY8BITS
            #pragma multi_compile ___ RGBA64_TO_AYCBCR
            #pragma multi_compile ___ INPUT_IS_SRGB

            #include "UnityCG.cginc"
            #include "CUColorConversions.cginc"
            #include "CUPacking.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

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
                #if defined(RGB24_TO_2VUY8BITS)
                float halfTexel = _MainTex_TexelSize.x * 0.5;
                float3 rgb0 = tex2D(_MainTex, i.uv - float2(halfTexel, 0.0)).rgb;
                float3 rgb1 = tex2D(_MainTex, i.uv + float2(halfTexel, 0.0)).rgb;
                #if !defined(INPUT_IS_SRGB)
                rgb0 = CU_LinearToSRGB(rgb0);
                rgb1 = CU_LinearToSRGB(rgb1);
                #endif
                return CU_PackRGBPairTo2vuy8Bit(rgb0, rgb1);
                #elif defined(RGBA64_TO_AYCBCR)
                float4 rgba = tex2D(_MainTex, i.uv);
                #if !defined(INPUT_IS_SRGB)
                rgba.rgb = CU_LinearToSRGB(rgba.rgb);
                #endif
                return CU_PackRGBAToAYCbCr(rgba);
                #else
                float4 col = tex2D(_MainTex, i.uv);
                #if !defined(INPUT_IS_SRGB)
                col.rgb = CU_LinearToSRGB(col.rgb);
                #endif
                return col;
                #endif
            }
            ENDCG
        }
    }
}
