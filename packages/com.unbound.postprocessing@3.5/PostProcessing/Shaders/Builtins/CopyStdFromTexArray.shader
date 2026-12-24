Shader "Hidden/PostProcessing/CopyStdFromTexArray"
{
    Properties
    {
        _MainTex ("Texture", 2DArray) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment Frag
            #include "../StdLib.hlsl"

            TEXTURE2D_ARRAY_SAMPLER2D_ARRAY(_MainTex, sampler_MainTex);
            float _DepthSlice;

            float4 Frag(VaryingsDefault i) : SV_Target
            {
                return SAMPLE_TEXTURE2D_ARRAY(_MainTex, sampler_MainTex, i.texcoord, max(_DepthSlice, 0.0));
            }
            ENDHLSL
        }
    }
}
