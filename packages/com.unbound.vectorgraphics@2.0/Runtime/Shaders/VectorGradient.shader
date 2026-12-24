Shader "Unlit/VectorGradient"
{
    Properties
    {
        [PerRendererData] _MainTex ("Atlas Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "VectorGradient.cginc"

            struct appdata_t
            {
                float4 vertex       : POSITION;
                float4 color        : COLOR;
                float2 texcoord     : TEXCOORD0;
                float2 settingIndex : TEXCOORD2;
            };

            struct v2f
            {
                float4 vertex       : SV_POSITION;
                fixed4 color        : COLOR;
                float2 texcoord     : TEXCOORD0;
                float settingIndex  : TEXCOORD2;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            fixed4 _RendererColor;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.settingIndex = IN.settingIndex.x;

                float4 vc = IN.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                vc.rgb = GammaToLinearSpace(vc.rgb);
                #endif
                OUT.color = vc * _Color * _RendererColor;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float4 gradColor = UnboundEvaluateGradient(IN.settingIndex, IN.texcoord, _MainTex, _MainTex_TexelSize.xy);
                #ifndef UNITY_COLORSPACE_GAMMA
                gradColor.rgb = GammaToLinearSpace(gradColor.rgb);
                #endif
                fixed4 finalColor = gradColor * IN.color;
                finalColor.rgb *= finalColor.a;
                return finalColor;
            }
            ENDCG
        }
    }
}
