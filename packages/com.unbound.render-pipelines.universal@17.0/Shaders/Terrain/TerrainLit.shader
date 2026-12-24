Shader "Universal Render Pipeline/Terrain/Lit"
{
    Properties
    {
        _Control ("Control", 2D) = "red" {}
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
        _MainTex ("MainTex", 2D) = "grey" {}
        _BaseColor ("BaseColor", Color) = (1, 1, 1, 1)
        _EnableHeightBlend ("HeightBlend", Float) = 0.0
        _HeightTransition ("HeightTransition", Range(0.0, 1.0)) = 0.0
        _NumLayersCount ("LayerCount", Float) = 1.0
        _EnableInstancedPerPixelNormal ("InstancedNormal", Float) = 1.0
    }

    SubShader
    {
        Tags { "Queue" = "Geometry-100" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex TerrainVertexCommon
            #pragma fragment TerrainForwardFrag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ PROBE_VOLUMES_L1 PROBE_VOLUMES_L2
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ _TERRAIN_INSTANCED_PERPIXEL_NORMAL
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _MASKMAP
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "GBuffer"
            Tags { "LightMode" = "UniversalGBuffer" }
            HLSLPROGRAM
            #pragma vertex TerrainVertexCommon
            #pragma fragment TerrainGBufferFrag
            #pragma multi_compile _ _TERRAIN_INSTANCED_PERPIXEL_NORMAL
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma multi_compile _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _MASKMAP
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex TerrainShadowVert
            #pragma fragment TerrainShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex TerrainVertexCommon
            #pragma fragment TerrainDepthFrag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex TerrainVertexCommon
            #pragma fragment TerrainDepthNormalsFrag
            #pragma multi_compile _ _TERRAIN_INSTANCED_PERPIXEL_NORMAL
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
            ENDHLSL
        }
    }

    Dependency "AddPassShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Add Pass)"
    Dependency "BaseMapShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Base Pass)"
    Dependency "BaseMapGenShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Basemap Gen)"
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
