// SPDX-License-Identifier: MIT
Shader "Hidden/Universal Tests/Surface Sampling"
{
    Properties
    {
        _Control("Weights", 2D) = "red" {}
        _TerrainNormalmapTexture("Normal", 2D) = "bump" {}
        _Splat0("First", 2D) = "white" {}
        _Splat1("Second", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off
        Pass
        {
            Name "Terrain"
            Tags { "LightMode"="TestTerrain" }
            ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Project
            #pragma fragment Surface
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #define INSTANCING_ON 1
            #define _TERRAIN_INSTANCED_PERPIXEL_NORMAL 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
            struct Pixel { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Pixel Project(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Pixel o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.uv = uv;
                return o;
            }
            float4 Surface(Pixel i) : SV_Target
            {
                SurfaceData surface;
                half3 normal;
                half weight;
                EvaluateTerrainSurface(i.uv, float3(0,1,0), surface, normal, weight);
                return float4(normal, surface.albedo.r);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Glass"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Project
            #pragma fragment DisplayMotion
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MotionVectorTexture);
            SAMPLER(sampler_MotionVectorTexture);
            float4 Project(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            half4 DisplayMotion(float4 p : SV_POSITION) : SV_Target
            {
                float velocity = SAMPLE_TEXTURE2D(_MotionVectorTexture, sampler_MotionVectorTexture, GetNormalizedScreenSpaceUV(p)).r;
                return velocity < -0.01 ? half4(0,1,0,1) : half4(1,0,0,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "PackNormal"
            Tags { "LightMode"="TestNormals" }
            ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Project
            #pragma fragment Normal
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"
            float4 Project(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            half4 Normal(float4 p : SV_POSITION) : SV_Target
            {
                half3 n = p.x < 32 ? half3(0, .6, -.8) : half3(-.8, 0, .6);
                return half4(UrpPackGBufferNormal(n), .375);
            }
            ENDHLSL
        }
        Pass
        {
            Name "NormalConsumers"
            Tags { "LightMode"="TestNormalConsumers" }
            ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Project
            #pragma fragment Normal
            #pragma multi_compile_local _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/Runtime/VFXGraph/Shaders/VFXCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Utils/Deferred.hlsl"
            float4 Project(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            float4 Normal(float4 p : SV_POSITION) : SV_Target
            {
                // Exercise each boundary independently so inverse errors cannot cancel.
                float3 n = float3(0, 0.6, -0.8);
                float4 encoded;
                VFXComputePixelOutputToNormalBuffer(p, n, p.xy, encoded);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float3 data = float3(11.0 / 14.0, 1, 0);
                #else
                    float3 data = n;
                #endif
                return p.x < 32 ? encoded : float4(UnpackDeferredNormalWS(data), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "SsaoNormal"
            Tags { "LightMode"="TestSsaoNormal" }
            ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Project
            #pragma fragment Normal
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SSAO.hlsl"
            float4 Project(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            float4 Normal(float4 p : SV_POSITION) : SV_Target
            {
                return float4(DecodeSSAONormalWS(float2(.5, .5)), 1);
            }
            ENDHLSL
        }
    }
}
