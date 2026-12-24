Shader "Hidden/VFX/GradientBorder"
{
    Properties
    {
        _Size ("Size", Vector) = (100, 100, 0, 0)
        _ColorStart ("Color Start", Color) = (1, 1, 0, 1)
        _ColorEnd ("Color End", Color) = (0, 1, 1, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 _Size;
            float4 _ColorStart;
            float4 _ColorEnd;
            struct Appdata { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V2f Vert(Appdata v) { V2f o; o.pos = v.pos; o.uv = v.uv; return o; }
            half4 Frag(V2f i) : SV_Target { return (half4)lerp(_ColorStart, _ColorEnd, saturate(i.uv.x)); }
            ENDHLSL
        }
    }
}
