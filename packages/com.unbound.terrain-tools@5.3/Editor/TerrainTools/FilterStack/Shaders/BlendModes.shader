Shader "Hidden/TerrainTools/BlendModes"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        sampler2D _BlendTex;
        float4 _BlendParams;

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

        Pass
        {
            Name "MultiplyBlend"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).r;
                float b = tex2D(_BlendTex, i.uv).r;
                float v = lerp(a, a * b, _BlendParams.x > 0.0 ? _BlendParams.x : 1.0);
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }

        Pass
        {
            Name "AddBlend"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).r;
                float b = tex2D(_BlendTex, i.uv).r;
                float v = a + b * (_BlendParams.x > 0.0 ? _BlendParams.x : 1.0);
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }
    }
}
