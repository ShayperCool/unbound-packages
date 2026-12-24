// MIT License - Permanent regression shader verifying EntityLighting.hlsl + URP Lighting.hlsl
// coexist without SampleSingleLightmap collision and SubtractDirectMainLightFromLightmap works.
Shader "Hidden/UnboundTests/UrpHlslEntityLightingAndSubtractiveRegression"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.2, 0.75, 0.35, 1.0)
        _ShadowAtten ("Shadow Attenuation", Range(0, 1)) = 1.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "EntityLightingAndSubtractiveForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _ShadowAtten;
            CBUFFER_END

            struct Attr
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 lightmapUV : TEXCOORD1;
            };

            struct Vary
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float2 lmUV       : TEXCOORD1;
            };

            Vary Vert(Attr input)
            {
                Vary output;
                VertexPositionInputs pi = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pi.positionCS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.lmUV = input.lightmapUV;
                return output;
            }

            half4 Frag(Vary input) : SV_Target
            {
                half3 normalWS = NormalizeNormalPerPixel((half3)input.normalWS);

                // Exercise EntityLighting SampleSingleLightmap alongside URP Lighting.hlsl
                half3 sampledLm = (half3)SampleSingleLightmap(
                    TEXTURE2D_ARGS(unity_Lightmap, samplerunity_Lightmap),
                    input.lmUV,
                    float4(1.0, 1.0, 0.0, 0.0),
                    false,
                    half4(1.0h, 1.0h, 0.0h, 0.0h));

                Light mainLight = GetMainLight();
                mainLight.direction = normalWS;
                mainLight.color = half3(0.8h, 0.8h, 0.8h);
                mainLight.shadowAttenuation = _ShadowAtten;

                half3 bakedGI = half3(0.9h, 0.9h, 0.9h) + sampledLm * 0.001h;
                half3 subtracted = SubtractDirectMainLightFromLightmap(mainLight, normalWS, bakedGI);

                half3 mixedGI = bakedGI;
                MixRealtimeAndBakedGI(mainLight, normalWS, mixedGI);

                half3 lit = _BaseColor.rgb * subtracted + mixedGI * 0.001h;
                return half4(lit, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
