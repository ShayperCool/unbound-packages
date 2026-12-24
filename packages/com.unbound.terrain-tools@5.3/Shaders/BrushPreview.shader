Shader "Hidden/TerrainTools/BrushPreview"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        sampler2D _BrushTex;
        sampler2D _FilterTex;
        sampler2D _HeightmapOrig;
        float _HoleStripeThreshold;
        float _IsPaintHolesTool;
        float _UseAltColor;

        struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
        struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };

        v2f vert(appdata v)
        {
            v2f o;
            o.vertex = UnityObjectToClipPos(v.vertex);
            o.uv = v.uv;
            return o;
        }

        float SampleMask(float2 uv)
        {
            float m = tex2D(_BrushTex, uv).r;
        #ifdef TERRAINTOOLS_FILTERS_ENABLED
            m *= tex2D(_FilterTex, uv).r;
        #endif
            return saturate(m);
        }
        ENDCG

        Pass
        {
            Name "TerrainPreviewProcedural"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            float4 frag(v2f i) : SV_Target
            {
                float m = SampleMask(i.uv);
                float3 col = lerp(float3(0.2, 0.55, 1.0), float3(1.0, 0.55, 0.2), _UseAltColor);
                return float4(col, m * 0.5);
            }
            ENDCG
        }

        Pass
        {
            Name "TerrainPreviewProceduralDeltaNormals"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            float4 frag(v2f i) : SV_Target
            {
                float m = SampleMask(i.uv);
                float h0 = UnpackHeightmap(tex2D(_HeightmapOrig, i.uv));
                float h1 = UnpackHeightmap(tex2D(_MainTex, i.uv));
                float delta = abs(h1 - h0);
                return float4(0.3, 0.8, 0.4, saturate(m * 0.4 + delta * 4.0));
            }
            ENDCG
        }

        Pass
        {
            Name "TerrainPreviewProceduralDeltaStripes"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            float4 frag(v2f i) : SV_Target
            {
                float m = SampleMask(i.uv);
                float stripe = step(0.5, frac((i.uv.x + i.uv.y) * 24.0));
                float alpha = (_IsPaintHolesTool > 0.5) ? step(_HoleStripeThreshold, m) * stripe : m * 0.5;
                return float4(0.95, 0.3, 0.3, alpha);
            }
            ENDCG
        }
    }
}
