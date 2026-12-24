Shader "Hidden/TerrainTools/HeightBlit"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Name "HeightBlit"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            sampler2D _BrushTex;
            sampler2D _FilterTex;
            sampler2D _NoiseTex;
            sampler2D _Heightmap;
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

            float4 frag(v2f i) : SV_Target
            {
                float h = UnpackHeightmap(tex2D(_MainTex, i.uv)); return PackHeightmap(clamp(h, 0.0, 0.5));
            }
            ENDCG
        }
    }
}
