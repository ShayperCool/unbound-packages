// MIT License - Copyright (c) 2026 Unbound Engine Contributors

Shader "Hidden/Polybrush/VertexBillboard"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Scale ("Scale", Range(1, 5)) = 2.0
    }

    SubShader
    {
        Tags { "IgnoreProjector"="True" "RenderType"="Transparent" "DisableBatching"="True" }
        Lighting Off
        ZWrite Off
        ZTest LEqual
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Scale;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 offset : TEXCOORD1;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 viewPos = UnityObjectToViewPos(v.vertex.xyz) * 0.99;
                float4 clipPos = mul(UNITY_MATRIX_P, float4(viewPos, 1.0));
                float2 screenInv = float2(1.0 / max(_ScreenParams.x, 1.0), 1.0 / max(_ScreenParams.y, 1.0));
                clipPos.xy += v.offset * (_Scale * 2.0) * screenInv * clipPos.w;
                o.pos = clipPos;
                o.color = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 texCol = tex2D(_MainTex, i.uv);
                return texCol * i.color;
            }
            ENDCG
        }
    }
}
