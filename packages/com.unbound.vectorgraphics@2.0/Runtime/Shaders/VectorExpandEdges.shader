Shader "Hidden/VectorExpandEdges"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv     : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.uv;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float4 center = tex2Dlod(_MainTex, float4(IN.uv, 0.0, 0.0));
                if (center.r + center.g + center.b + center.a > 0.0)
                {
                    return float4(0.0, 0.0, 0.0, 0.0);
                }

                float2 stepUv = _MainTex_TexelSize.xy;
                float2 offsets[8] =
                {
                    float2(-stepUv.x,  0.0),
                    float2( stepUv.x,  0.0),
                    float2( 0.0, -stepUv.y),
                    float2( 0.0,  stepUv.y),
                    float2(-stepUv.x, -stepUv.y),
                    float2( stepUv.x, -stepUv.y),
                    float2(-stepUv.x,  stepUv.y),
                    float2( stepUv.x,  stepUv.y)
                };

                for (int i = 0; i < 8; i++)
                {
                    float4 neighbor = tex2Dlod(_MainTex, float4(IN.uv + offsets[i], 0.0, 0.0));
                    if (neighbor.a > 0.0)
                    {
                        return float4(neighbor.rgb, 0.0);
                    }
                }

                return float4(0.0, 0.0, 0.0, 0.0);
            }
            ENDCG
        }
    }
}
