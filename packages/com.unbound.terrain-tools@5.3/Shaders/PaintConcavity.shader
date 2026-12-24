Shader "Hidden/TerrainTools/PaintConcavity"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Name "PaintConcavity"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _Heightmap;
            float4 _Heightmap_TexelSize;
            sampler2D _RemapTex;
            float _ConcavityEpsilon;
            float _ConcavityScalar;
            float _EffectStrength;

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
                float2 ts = _Heightmap_TexelSize.xy * max(_ConcavityEpsilon, 1.0);
                float c = tex2D(_Heightmap, i.uv).r;
                float avg = 0.25 * (
                    tex2D(_Heightmap, i.uv + float2(ts.x, 0.0)).r +
                    tex2D(_Heightmap, i.uv - float2(ts.x, 0.0)).r +
                    tex2D(_Heightmap, i.uv + float2(0.0, ts.y)).r +
                    tex2D(_Heightmap, i.uv - float2(0.0, ts.y)).r
                );
                float conc = saturate((c - avg) * max(_ConcavityScalar, 1e-4) * 10.0 + 0.5);
                float remapped = tex2D(_RemapTex, float2(conc, 0.5)).r;
                float baseMask = tex2D(_MainTex, i.uv).r;
                float res = lerp(baseMask, baseMask * remapped, saturate(_EffectStrength));
                return float4(res, res, res, 1.0);
            }
            ENDCG
        }
    }
}
