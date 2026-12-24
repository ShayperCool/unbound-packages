Shader "Hidden/PostProcessing/GrainBaker"
{
    HLSLINCLUDE
    #include "../StdLib.hlsl"

    float _Phase;
    float3 _NoiseParameters;

    float Hash12(float2 p)
    {
        float h = dot(p, _NoiseParameters.xy);
        return frac(sin(h) * _NoiseParameters.z);
    }

    float4 FragMono(VaryingsDefault i) : SV_Target
    {
        float n = Hash12(i.texcoord * 128.0 + float2(_Phase * 13.7, _Phase * 29.3));
        return float4(n, n, n, 1.0);
    }

    float4 FragColored(VaryingsDefault i) : SV_Target
    {
        float2 p = i.texcoord * 128.0;
        float r = Hash12(p + float2(_Phase * 13.7, _Phase * 29.3));
        float g = Hash12(p + float2(_Phase * 41.1, _Phase * 17.9) + float2(19.1, 7.3));
        float b = Hash12(p + float2(_Phase * 53.3, _Phase * 61.7) + float2(37.7, 11.9));
        return float4(r, g, b, 1.0);
    }
    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragMono
            ENDHLSL
         }
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragColored
            ENDHLSL
         }
    }
}
