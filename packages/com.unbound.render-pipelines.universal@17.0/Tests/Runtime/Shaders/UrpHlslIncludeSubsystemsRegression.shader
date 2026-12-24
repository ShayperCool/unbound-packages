// MIT License - Permanent regression shader verifying URP 17 Particles/Nature/Terrain/PostFX/Utils/VFX HLSL includes.
Shader "Hidden/UnboundTests/UrpHlslIncludeSubsystemsRegression"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _MainTex ("Main Tex", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.85, 0.45, 0.15, 1.0)
        _Color ("Color", Color) = (0.85, 0.45, 0.15, 1.0)
        _Cutoff ("Cutoff", Range(0.0, 1.0)) = 0.1
        _Smoothness ("Smoothness", Range(0.0, 1.0)) = 0.5
        _Metallic ("Metallic", Range(0.0, 1.0)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ParticlesUnlit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vertParticleUnlit
            #pragma fragment fragParticleUnlit
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesUnlitForwardPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ParticlesLit"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex ParticlesLitVertex
            #pragma fragment ParticlesLitFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesLitForwardPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "SpeedTree8"
            HLSLPROGRAM
            #pragma vertex SpeedTree8Vert
            #pragma fragment SpeedTree8Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Nature/SpeedTree8Passes.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "WavingGrass"
            HLSLPROGRAM
            #pragma vertex WavingGrassVert
            #pragma fragment WavingGrassFrag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/WavingGrassPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "FXAA"
            HLSLPROGRAM
            #pragma vertex FullscreenVert
            #pragma fragment FragFXAA
            #include "Packages/com.unity.render-pipelines.universal/Shaders/PostProcessing/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/PostProcessing/FXAA3_11.hlsl"
            half4 FragFXAA(PostProcessVaryings i) : SV_Target
            {
                return ApplyFXAA(_BlitTexture, sampler_LinearClamp, i.texcoord, _BlitTexture_TexelSize.xy);
            }
            ENDHLSL
        }
        Pass
        {
            Name "StencilDeferred"
            HLSLPROGRAM
            #pragma vertex StencilDeferredVert
            #pragma fragment StencilDeferredFrag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Utils/StencilDeferred.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
