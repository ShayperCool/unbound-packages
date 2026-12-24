Shader "Hidden/TerrainTools/CloneBrush"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        sampler2D _BrushTex;
        sampler2D _FilterTex;
        sampler2D _CloneTex;
        float4 _BrushParams;
        float4 _SampleUVScaleOffset;
        float4 _PCUVToBrushUVScales;
        float4 _PCUVToBrushUVOffset;
        struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
        struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
        v2f vert(appdata v) { v2f o; o.vertex = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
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
            Name "Alphamap"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            float4 frag(v2f i) : SV_Target
            {
                float4 dst = tex2D(_MainTex, i.uv);
                float4 src = tex2D(_CloneTex, i.uv * _SampleUVScaleOffset.xy + _SampleUVScaleOffset.zw);
                float w = saturate(_BrushParams.x * BrushWeight(i.uv));
                return lerp(dst, src, w);
            }
            ENDCG
        }

        Pass
        {
            Name "Heightmap"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            float4 frag(v2f i) : SV_Target
            {
                float dst = UnpackHeightmap(tex2D(_MainTex, i.uv));
                float src = UnpackHeightmap(tex2D(_CloneTex, i.uv * _SampleUVScaleOffset.xy + _SampleUVScaleOffset.zw));
                float w = saturate(_BrushParams.x * BrushWeight(i.uv));
                return PackHeightmap(clamp(lerp(dst, src + _BrushParams.y, w), 0.0, 0.5));
            }
            ENDCG
        }
    }
}
