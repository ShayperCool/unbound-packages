Shader "Hidden/ProBuilder/ScrollHighlight"
{
    Properties
    {
        _Highlight ("Highlight", Color) = (0.07843138, 0.3921569, 0.7843137, 1)
        _Base ("Base", Color) = (0.5, 0.5, 0.5, 1)
        _Speed ("Speed", Range(0, 5)) = 0.5
        _EditorTime ("Editor Time", Float) = 0
        _LineDistance ("Line Distance", Float) = 18
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Highlight;
            fixed4 _Base;
            float _Speed;
            float _EditorTime;
            float _LineDistance;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float4 screenPos : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.screenPos = o.pos; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float stripe = step(0.5, frac((i.screenPos.x + i.screenPos.y) * max(1.0, _LineDistance) + _EditorTime * _Speed));
                return lerp(_Base, _Highlight, stripe);
            }
            ENDCG
        }
    }
}
