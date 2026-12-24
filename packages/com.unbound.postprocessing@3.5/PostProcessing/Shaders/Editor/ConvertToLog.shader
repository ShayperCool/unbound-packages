Shader "Hidden/PostProcessing/Editor/ConvertToLog"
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
            #pragma vertex VertDefault
            #pragma fragment Frag
            #include "../StdLib.hlsl"
            #include "../Colors.hlsl"

            TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);

            float4 Frag(VaryingsDefault i) : SV_Target
            {
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
                return float4(LinearToLogC(max(c.rgb, 0.0)), c.a);
            }
            ENDHLSL
        }
    }
}
