// MIT License - Copyright (c) 2026 Unbound Contributors
// Clean-room RGB waveform monitor display shader for Unbound Cinemachine Editor.
Shader "CMWaveform"
{
    Properties {}
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertWaveform
            #pragma fragment FragWaveform
            #pragma target 4.5

            #include "UnityShaderVariables.cginc"
            #include "StdLib.hlsl"

            struct AttributesWaveform
            {
                float4 vertex : POSITION;
                float2 texcoord : TEXCOORD0;
            };

            VaryingsDefault VertWaveform(AttributesWaveform v)
            {
                VaryingsDefault o;
                o.vertex = mul(UNITY_MATRIX_MVP, v.vertex);
                o.texcoord = v.texcoord;
                return o;
            }

            StructuredBuffer<uint4> _WaveformBuffer;
            float4 _Params; // x: width, y: height, z: exposure, w: unused

            float4 FragWaveform(VaryingsDefault i) : SV_Target
            {
                uint width = max((uint)_Params.x, 1u);
                uint height = max((uint)_Params.y, 1u);
                float exposure = max(_Params.z, 0.01);

                uint x = min((uint)(saturate(i.texcoord.x) * (float)width), width - 1u);
                uint y = min((uint)(saturate(i.texcoord.y) * (float)height), height - 1u);
                uint idx = y * width + x;

                float3 counts = (float3)_WaveformBuffer[idx].rgb;
                float norm = exposure / max((float)height * 0.12, 1.0);
                float3 intensity = 1.0 - exp(-counts * norm);
                float3 outColor = saturate(intensity);

                // Subtle graticule lines at 25%, 50%, 75%
                float gy = frac(i.texcoord.y * 4.0);
                float grid = (gy < 0.015 || gy > 0.985) ? 0.08 : 0.0;
                outColor = max(outColor, float3(grid, grid, grid));
                return float4(outColor, 1.0);
            }
            ENDHLSL
        }
    }
}
