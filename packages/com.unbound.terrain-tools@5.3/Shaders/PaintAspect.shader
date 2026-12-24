Shader "Hidden/TerrainTools/PaintAspect"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Name "PaintAspect"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _Heightmap;
            float4 _Heightmap_TexelSize;
            sampler2D _RemapTex;
            float4 _AspectValues;
            float _EffectStrength;
            float _Epsilon;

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
                float2 ts = _Heightmap_TexelSize.xy * max(_Epsilon, 1.0);
                float gx = tex2D(_Heightmap, i.uv + float2(ts.x, 0.0)).r - tex2D(_Heightmap, i.uv - float2(ts.x, 0.0)).r;
                float gy = tex2D(_Heightmap, i.uv + float2(0.0, ts.y)).r - tex2D(_Heightmap, i.uv - float2(0.0, ts.y)).r;
                float2 g = float2(gx, gy);
                float len = length(g);
                float2 dir = normalize(_AspectValues.xy + float2(1e-6, 0.0));
                float align = len > 1e-6 ? saturate(dot(g / len, dir) * 0.5 + 0.5) : 0.5;
                float remapped = tex2D(_RemapTex, float2(align, 0.5)).r;
                float baseMask = tex2D(_MainTex, i.uv).r;
                float res = lerp(baseMask, baseMask * remapped, saturate(_EffectStrength));
                return float4(res, res, res, 1.0);
            }
            ENDCG
        }
    }
}
