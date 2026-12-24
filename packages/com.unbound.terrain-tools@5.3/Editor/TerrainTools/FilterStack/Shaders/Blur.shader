Shader "Hidden/TerrainTools/Blur"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "Blur"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _BlurDirection;
            int _KernelSize;
            float _SmoothWeights[17];

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                int radius = clamp(_KernelSize, 1, 8);
                float2 stepUv = _BlurDirection.xy * _MainTex_TexelSize.xy;
                float sum = 0.0;
                float weightSum = 0.0;
                for (int k = -8; k <= 8; k++)
                {
                    if (abs(k) > radius) continue;
                    float w = exp(-0.5 * (float)(k * k) / max((float)(radius * radius) * 0.25, 1.0));
                    sum += tex2D(_MainTex, i.uv + stepUv * (float)k).r * w;
                    weightSum += w;
                }
                float v = sum / max(weightSum, 1e-6);
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }
    }
}
