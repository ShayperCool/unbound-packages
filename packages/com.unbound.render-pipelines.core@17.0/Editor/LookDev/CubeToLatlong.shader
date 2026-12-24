Shader "Hidden/LookDev/CubeToLatlong"
{
    Properties
    {
        _CubeToLatLongParams ("_CubeToLatLongParams", Vector) = (0, 0, 0, 0)
        _WindowParams ("_WindowParams", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag


            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

            float4 _CubeToLatLongParams;
            float4 _WindowParams;

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                output.uv = GetFullScreenTriangleTexCoord(input.vertexID);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float4 outColor = float4(1.0, 1.0, 1.0, 1.0);
                return outColor;
            }
            ENDHLSL
        }
    }
}
