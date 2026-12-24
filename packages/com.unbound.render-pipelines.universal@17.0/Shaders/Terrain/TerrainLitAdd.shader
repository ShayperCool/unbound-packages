Shader "Hidden/Universal Render Pipeline/Terrain/Lit (Add Pass)"
{
    Properties
    {
        _Control ("Control", 2D) = "black" {}
        _Splat0 ("Layer 0", 2D) = "grey" {}
        _Splat1 ("Layer 1", 2D) = "grey" {}
        _Splat2 ("Layer 2", 2D) = "grey" {}
        _Splat3 ("Layer 3", 2D) = "grey" {}
        _Normal0 ("Normal 0", 2D) = "bump" {}
        _Normal1 ("Normal 1", 2D) = "bump" {}
        _Normal2 ("Normal 2", 2D) = "bump" {}
        _Normal3 ("Normal 3", 2D) = "bump" {}
        _Mask0 ("Mask 0", 2D) = "grey" {}
        _Mask1 ("Mask 1", 2D) = "grey" {}
        _Mask2 ("Mask 2", 2D) = "grey" {}
        _Mask3 ("Mask 3", 2D) = "grey" {}
        _Metallic0 ("Metallic 0", Range(0.0, 1.0)) = 0.0
        _Metallic1 ("Metallic 1", Range(0.0, 1.0)) = 0.0
        _Metallic2 ("Metallic 2", Range(0.0, 1.0)) = 0.0
        _Metallic3 ("Metallic 3", Range(0.0, 1.0)) = 0.0
        _Smoothness0 ("Smoothness 0", Range(0.0, 1.0)) = 0.5
        _Smoothness1 ("Smoothness 1", Range(0.0, 1.0)) = 0.5
        _Smoothness2 ("Smoothness 2", Range(0.0, 1.0)) = 0.5
        _Smoothness3 ("Smoothness 3", Range(0.0, 1.0)) = 0.5
        _TerrainHolesTexture ("Holes", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue" = "Geometry-99" "IgnoreProjector" = "True" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "TerrainAddLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest Equal

            HLSLPROGRAM
            #define UNBOUND_TERRAIN_ADD_PASS 1
            #pragma vertex TerrainVertexCommon
            #pragma fragment TerrainForwardFrag
            #pragma multi_compile _ _TERRAIN_INSTANCED_PERPIXEL_NORMAL
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _MASKMAP
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
