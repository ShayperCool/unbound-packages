Shader "Hidden/TerrainTools/HeightmapUnpack"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
        struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
        v2f vert(appdata v)
        {
            v2f o;
            o.vertex = UnityObjectToClipPos(v.vertex);
            o.uv = v.uv;
            return o;
        }
        ENDCG

        // Pass 0: Unpack packed terrain heightmap to plain float in .r
        Pass
        {
            Name "HeightmapUnpack"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float h = UnpackHeightmap(tex2D(_MainTex, i.uv));
                return float4(h, h, h, 1.0);
            }
            ENDCG
        }

        // Pass 1: Repack plain float height in .r back to platform-packed heightmap
        Pass
        {
            Name "HeightmapPack"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float h = clamp(tex2D(_MainTex, i.uv).r, 0.0, 0.5);
                return PackHeightmap(h);
            }
            ENDCG
        }
    }
}
