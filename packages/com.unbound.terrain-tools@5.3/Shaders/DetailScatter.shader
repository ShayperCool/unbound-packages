Shader "Hidden/TerrainEngine/DetailScatter"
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
            Name "Detail Scatter"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _BrushTex;
            sampler2D _FilterTex;
            float4 _BrushParams;
            float4 _PCUVToBrushUVScales;
            float4 _PCUVToBrushUVOffset;
            float4 _DetailUVToFilterUV; // xy: invSize, zw: origin

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float2 ToBrushUV(float2 detailUV)
            {
                if (dot(_PCUVToBrushUVScales, _PCUVToBrushUVScales) < 1e-12)
                    return detailUV;
                return _PCUVToBrushUVOffset.xy + detailUV.x * _PCUVToBrushUVScales.xy + detailUV.y * _PCUVToBrushUVScales.zw;
            }

            float4 frag(v2f i) : SV_Target
            {
                float d = tex2D(_MainTex, i.uv).r;
                float2 brushUV = ToBrushUV(i.uv);
                float inBounds = step(0.0, brushUV.x) * step(brushUV.x, 1.0) * step(0.0, brushUV.y) * step(brushUV.y, 1.0);
                float mask = tex2D(_BrushTex, saturate(brushUV)).r * inBounds;
            #ifdef TERRAINTOOLS_FILTERS_ENABLED
                float2 filterUV = (dot(_DetailUVToFilterUV.xy, _DetailUVToFilterUV.xy) > 1e-12)
                    ? ((i.uv - _DetailUVToFilterUV.zw) * _DetailUVToFilterUV.xy)
                    : brushUV;
                mask *= tex2D(_FilterTex, saturate(filterUV)).r;
            #endif
                float res = saturate(d + mask * _BrushParams.x);
                return float4(res, res, res, 1.0);
            }
            ENDCG
        }
    }
}
