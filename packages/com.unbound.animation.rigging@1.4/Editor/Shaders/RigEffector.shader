Shader "Hidden/RigEffector"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Dither ("Dithering", float) = 0
        _HandleZTest ("_HandleZTest", Int) = 8
    }

    SubShader
    {
        Tags { "IgnoreProjector"="True" "RenderType"="Transparent" }

        Pass
        {
            Lighting Off
            ZTest [_HandleZTest]
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Dither;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                if (_Dither > 0.5)
                {
                    int2 p = int2(i.pos.xy);
                    if (((p.x + p.y) & 1) != 0)
                        discard;
                }
                return _Color;
            }
            ENDCG
        }
    }
}
