Shader "Hidden/TerrainEngine/PaintHeightTool"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        sampler2D _BrushTex;
        sampler2D _FilterTex;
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

        float BrushWeight(float2 uv)
        {
            float2 bUV = (dot(_PCUVToBrushUVScales, _PCUVToBrushUVScales) < 1e-12)
                ? uv
                : (_PCUVToBrushUVOffset.xy + uv.x * _PCUVToBrushUVScales.xy + uv.y * _PCUVToBrushUVScales.zw);
            float inBounds = step(0.0, bUV.x) * step(bUV.x, 1.0) * step(0.0, bUV.y) * step(bUV.y, 1.0);
            float w = tex2D(_BrushTex, saturate(bUV)).r * inBounds;
        #ifdef TERRAINTOOLS_FILTERS_ENABLED
            w *= tex2D(_FilterTex, uv).r;
        #endif
            return w;
        }
        ENDCG

        Pass
        {
            Name "RaiseLowerHeight"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            float4 frag(v2f i) : SV_Target
            {
                float h = UnpackHeightmap(tex2D(_MainTex, i.uv));
                float d = _BrushParams.x * BrushWeight(i.uv);
                return PackHeightmap(clamp(h + d, 0.0, 0.5));
            }
            ENDCG
        }

        Pass
        {
            Name "StampHeight"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            float4 frag(v2f i) : SV_Target
            {
                float h = UnpackHeightmap(tex2D(_MainTex, i.uv));
                float target = _BrushParams.y * BrushWeight(i.uv);
                return PackHeightmap(clamp(max(h, target), 0.0, 0.5));
            }
            ENDCG
        }

        Pass
        {
            Name "SetHeight"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            float4 frag(v2f i) : SV_Target
            {
                float h = UnpackHeightmap(tex2D(_MainTex, i.uv));
                float w = saturate(_BrushParams.x * BrushWeight(i.uv));
                return PackHeightmap(clamp(lerp(h, _BrushParams.y, w), 0.0, 0.5));
            }
            ENDCG
        }

        Pass
        {
            Name "SmoothHeight"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            float4 _MainTex_TexelSize;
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
                float w = saturate(_BrushParams.x * BrushWeight(i.uv));
                return PackHeightmap(clamp(lerp(h, avg, w), 0.0, 0.5));
            }
            ENDCG
        }

        Pass
        {
            Name "PaintTexture"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            float4 frag(v2f i) : SV_Target
            {
                float c = tex2D(_MainTex, i.uv).r;
                float w = saturate(_BrushParams.x * BrushWeight(i.uv));
                float v = lerp(c, _BrushParams.y, w);
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }

        Pass
        {
            Name "PaintHoles"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            float4 frag(v2f i) : SV_Target
            {
                float c = tex2D(_MainTex, i.uv).r;
                float w = saturate(_BrushParams.x * BrushWeight(i.uv));
                float v = lerp(c, _BrushParams.y, w);
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }
    }
}
