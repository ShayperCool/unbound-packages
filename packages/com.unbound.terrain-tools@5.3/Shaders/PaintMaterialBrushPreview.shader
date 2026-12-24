Shader "Hidden/TerrainEngine/PaintMaterialBrushPreview"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        sampler2D _BrushTex;
        struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
        struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
        v2f vert(appdata v) { v2f o; o.vertex = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
        ENDCG
        Pass
        {
            Name "PreviewBase"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float a = tex2D(_BrushTex, i.uv).r;
                return float4(tex2D(_MainTex, i.uv).rgb, a * 0.65);
            }
            ENDCG
        }
        Pass
        {
            Name "PreviewOutline"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float a = tex2D(_BrushTex, i.uv).r;
                return float4(0.25, 0.65, 1.0, a * 0.4);
            }
            ENDCG
        }
    }
}
