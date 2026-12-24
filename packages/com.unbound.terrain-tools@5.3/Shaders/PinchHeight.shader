Shader "Hidden/TerrainTools/PinchHeight"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Name "PinchHeight"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            sampler2D _BrushTex;
            sampler2D _FilterTex;
            sampler2D _NoiseTex;
            float4 _BrushParams;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float BrushMask(float2 uv)
            {
                float m = tex2D(_BrushTex, uv).r;
            #ifdef TERRAINTOOLS_FILTERS_ENABLED
                m *= tex2D(_FilterTex, uv).r;
            #endif
                return m;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 d = i.uv - 0.5; float w = _BrushParams.x * BrushMask(i.uv); float2 warped = clamp(i.uv - d * w * 0.25, 0.0, 1.0); return tex2D(_MainTex, warped);
            }
            ENDCG
        }
    }
}
