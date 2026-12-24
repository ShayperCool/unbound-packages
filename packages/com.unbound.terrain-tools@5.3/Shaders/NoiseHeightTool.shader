Shader "Hidden/TerrainTools/NoiseHeightTool"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Name "NoiseHeightTool"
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
            float4 _PCUVToBrushUVScales;
            float4 _PCUVToBrushUVOffset;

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
                float2 bUV = (dot(_PCUVToBrushUVScales, _PCUVToBrushUVScales) < 1e-12)
                    ? uv
                    : (_PCUVToBrushUVOffset.xy + uv.x * _PCUVToBrushUVScales.xy + uv.y * _PCUVToBrushUVScales.zw);
                float inBounds = step(0.0, bUV.x) * step(bUV.x, 1.0) * step(0.0, bUV.y) * step(bUV.y, 1.0);
                float m = tex2D(_BrushTex, saturate(bUV)).r * inBounds;
            #ifdef TERRAINTOOLS_FILTERS_ENABLED
                m *= tex2D(_FilterTex, uv).r;
            #endif
                return m;
            }

            float4 frag(v2f i) : SV_Target
            {
                float h = UnpackHeightmap(tex2D(_MainTex, i.uv)); float n = tex2D(_NoiseTex, i.uv).r; float w = _BrushParams.x * BrushMask(i.uv); return PackHeightmap(clamp(h + n * w, 0.0, 0.5));
            }
            ENDCG
        }
    }
}
