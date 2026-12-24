Shader "Hidden/PostProcessing/CopyStdFromDoubleWide"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertStd
            #pragma fragment Frag
            #include "../StdLib.hlsl"

            float4x4 unity_MatrixVP;
            float4x4 unity_ObjectToWorld;
            TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);

            struct AttributesStd
            {
                float4 vertex : POSITION;
                float2 texcoord : TEXCOORD0;
            };

            struct VaryingsStd
            {
                float4 vertex : SV_POSITION;
                float2 texcoord : TEXCOORD0;
            };

            VaryingsStd VertStd(AttributesStd v)
            {
                VaryingsStd o;
                float4 worldPos = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0));
                o.vertex = mul(unity_MatrixVP, worldPos);
                o.texcoord = v.texcoord * _UVScaleOffset.xy + _UVScaleOffset.zw;
                return o;
            }

            float4 Frag(VaryingsStd i) : SV_Target
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
            }
            ENDHLSL
        }
    }
}
