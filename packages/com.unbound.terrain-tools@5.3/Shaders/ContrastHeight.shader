Shader "Hidden/TerrainTools/ContrastTool"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Name "Sharpen Height"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            sampler2D _BrushTex;
            sampler2D _FilterTex;
            float4 _BrushParams;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.vertex = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float2 ts = _MainTex_TexelSize.xy;
                float h = UnpackHeightmap(tex2D(_MainTex, i.uv));
                float avg = 0.25 * (
                    UnpackHeightmap(tex2D(_MainTex, i.uv + float2(ts.x, 0))) +
                    UnpackHeightmap(tex2D(_MainTex, i.uv - float2(ts.x, 0))) +
                    UnpackHeightmap(tex2D(_MainTex, i.uv + float2(0, ts.y))) +
                    UnpackHeightmap(tex2D(_MainTex, i.uv - float2(0, ts.y)))
                );
                float mask = tex2D(_BrushTex, i.uv).r;
            #ifdef TERRAINTOOLS_FILTERS_ENABLED
                mask *= tex2D(_FilterTex, i.uv).r;
            #endif
                float w = _BrushParams.x * mask;
                return PackHeightmap(clamp(h + (h - avg) * w, 0.0, 0.5));
            }
            ENDCG
        }
    }
}
