Shader "Hidden/TerrainTools/SmoothHeight"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        sampler2D _BrushTex;
        sampler2D _FilterTex;
        float4 _BrushParams;
        struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
        struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
        v2f vert(appdata v) { v2f o; o.vertex = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
        float4 SmoothDir(v2f i, float2 dir)
        {
            float2 ts = _MainTex_TexelSize.xy * dir;
            float h = UnpackHeightmap(tex2D(_MainTex, i.uv));
            float s = (
                UnpackHeightmap(tex2D(_MainTex, i.uv - ts * 2.0)) * 0.1 +
                UnpackHeightmap(tex2D(_MainTex, i.uv - ts)) * 0.25 +
                h * 0.3 +
                UnpackHeightmap(tex2D(_MainTex, i.uv + ts)) * 0.25 +
                UnpackHeightmap(tex2D(_MainTex, i.uv + ts * 2.0)) * 0.1
            );
            float mask = tex2D(_BrushTex, i.uv).r;
        #ifdef TERRAINTOOLS_FILTERS_ENABLED
            mask *= tex2D(_FilterTex, i.uv).r;
        #endif
            float w = saturate(_BrushParams.x * mask);
            return PackHeightmap(clamp(lerp(h, s, w), 0.0, 0.5));
        }
        ENDCG
        Pass
        {
            Name "SmoothHorizontal"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            float4 frag(v2f i) : SV_Target { return SmoothDir(i, float2(1.0, 0.0)); }
            ENDCG
        }
        Pass
        {
            Name "SmoothVertical"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ TERRAINTOOLS_FILTERS_ENABLED
            float4 frag(v2f i) : SV_Target { return SmoothDir(i, float2(0.0, 1.0)); }
            ENDCG
        }
    }
}
