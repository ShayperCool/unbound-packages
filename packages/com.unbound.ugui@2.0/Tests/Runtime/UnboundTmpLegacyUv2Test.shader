// Clean-room Unbound TMP legacy TEXCOORD1.y SDF scale test shader (MIT License)
Shader "Hidden/Unbound/Tests/LegacyTmpSdfMobileUv2"
{
    Properties
    {
        _MainTex ("Font Atlas", 2D) = "white" {}
        _FaceColor ("Face Color", Color) = (1,1,1,1)
        _FaceDilate ("Face Dilate", Range(-1,1)) = 0
        _GradientScale ("Gradient Scale", Float) = 10
        _ScaleRatioA ("Scale Ratio A", Float) = 0.9
        _WeightNormal ("Weight Normal", Float) = 0
        _WeightBold ("Weight Bold", Float) = 0.75
        _TextureWidth ("Texture Width", Float) = 512
        _TextureHeight ("Texture Height", Float) = 512
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _FaceColor;
            float _FaceDilate;
            float _GradientScale;
            float _ScaleRatioA;
            float _WeightNormal;
            float _WeightBold;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float4 texcoord0 : TEXCOORD0;
                float2 texcoord1 : TEXCOORD1;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 sdfParam : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _FaceColor;
                o.uv = v.texcoord0.xy;

                // Legacy TMP 3.x Mobile SDF shader convention:
                // signed SDF scale lives in TEXCOORD1.y (mesh.uv2.y); negative selects bold weight.
                float bold = step(v.texcoord1.y, 0.0);
                float weight = lerp(_WeightNormal, _WeightBold, bold) * 0.25;
                float bias = 0.5 - (weight + _FaceDilate * 0.5) * _ScaleRatioA;
                float scale = abs(v.texcoord1.y) * _GradientScale * 2.0;
                o.sdfParam = float2(scale, bias);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float sampleAlpha = tex2D(_MainTex, i.uv).a;
                // When scale == 0 (missing uv2.y), coverage collapses to 0.5 everywhere (solid translucent grey quad).
                float coverage = saturate((sampleAlpha - i.sdfParam.y) * i.sdfParam.x + 0.5);
                fixed4 col = i.color;
                col.a *= coverage;
                return col;
            }
            ENDCG
        }
    }
}
