Shader "Hidden/2D-Animation-SpriteOutline"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _OutlineSize ("Outline Size", Float) = 1
        _OutlineColor ("Outline Color", Color) = (1, 0, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _OutlineSize;
            fixed4 _OutlineColor;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed centerAlpha = tex2D(_MainTex, i.uv).a;
                float2 stepUv = _MainTex_TexelSize.xy * max(_OutlineSize, 0.0);
                fixed n0 = tex2D(_MainTex, i.uv + float2( stepUv.x, 0.0)).a;
                fixed n1 = tex2D(_MainTex, i.uv + float2(-stepUv.x, 0.0)).a;
                fixed n2 = tex2D(_MainTex, i.uv + float2(0.0,  stepUv.y)).a;
                fixed n3 = tex2D(_MainTex, i.uv + float2(0.0, -stepUv.y)).a;
                fixed neighbor = max(max(n0, n1), max(n2, n3));
                fixed edge = saturate(neighbor - centerAlpha);
                return fixed4(_OutlineColor.rgb, _OutlineColor.a * edge);
            }
            ENDCG
        }
    }
}
