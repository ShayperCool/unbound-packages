// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

Shader "Hidden/Volund/BS4SuperShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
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
            float4 _MainTex_TexelSize;
            float4 _Target_TexelSize;
            float _KernelCosPower;
            float _KernelScale;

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
                float cosPower = (_KernelCosPower > 0.0) ? _KernelCosPower : 16.0;
                float kernelScale = (_KernelScale > 0.0) ? _KernelScale : 1.0;

                float2 stepUv = (_Target_TexelSize.x > 0.0 && _Target_TexelSize.y > 0.0)
                    ? _Target_TexelSize.xy
                    : _MainTex_TexelSize.xy;

                float2 radiusUv = stepUv * kernelScale * 0.5;
                float4 accum = float4(0.0, 0.0, 0.0, 0.0);
                float totalWeight = 0.0;

                const int kHalfTaps = 2;
                [unroll]
                for (int y = -kHalfTaps; y <= kHalfTaps; ++y)
                {
                    [unroll]
                    for (int x = -kHalfTaps; x <= kHalfTaps; ++x)
                    {
                        float2 normOfs = float2((float)x, (float)y) / (float)(kHalfTaps + 1);
                        float dist = saturate(length(normOfs));
                        float c = max(0.0, cos(dist * 1.57079632679));
                        float w = pow(c, cosPower);
                        float2 uv = saturate(i.uv + normOfs * radiusUv);
                        accum += tex2D(_MainTex, uv) * w;
                        totalWeight += w;
                    }
                }

                float4 col = (totalWeight > 0.0) ? (accum / totalWeight) : tex2D(_MainTex, i.uv);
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
