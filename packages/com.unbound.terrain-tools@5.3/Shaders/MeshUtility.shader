Shader "Hidden/TerrainTools/MeshUtility"
{
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        CGINCLUDE
        #include "UnityCG.cginc"
        float4 _HeightBounds; // x: minY, y: maxY
        struct appdata { float4 vertex : POSITION; };
        struct v2f { float4 pos : SV_POSITION; float height01 : TEXCOORD0; };
        v2f vert(appdata v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            float worldY = mul(unity_ObjectToWorld, v.vertex).y;
            float span = _HeightBounds.y - _HeightBounds.x;
            o.height01 = span > 1e-6 ? saturate((worldY - _HeightBounds.x) / span) : saturate(worldY);
            return o;
        }
        ENDCG
        Pass
        {
            Name "Height"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target { return float4(i.height01, i.height01, i.height01, 1.0); }
            ENDCG
        }
        Pass
        {
            Name "Mask"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target { return float4(1.0, 1.0, 1.0, 1.0); }
            ENDCG
        }
    }
}
