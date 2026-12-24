#ifndef UNBOUND_URP_VFX_DEFINES_HLSL
#define UNBOUND_URP_VFX_DEFINES_HLSL

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
    #ifndef USE_FOG
        #define USE_FOG 1
    #endif
#endif

#ifndef VFX_PASSDEPTH_ACTUAL
    #define VFX_PASSDEPTH_ACTUAL (0)
    #define VFX_PASSDEPTH_MOTION_VECTOR (1)
    #define VFX_PASSDEPTH_SELECTION (2)
    #define VFX_PASSDEPTH_PICKING (3)
    #define VFX_PASSDEPTH_SHADOW (4)
#endif

#if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
    #ifndef CameraBuffer
        #define CameraBuffer Texture2DArray
    #endif
    #ifndef VFXSamplerCameraBuffer
        #define VFXSamplerCameraBuffer VFXSampler2DArray
    #endif
#else
    #ifndef CameraBuffer
        #define CameraBuffer Texture2D
    #endif
    #ifndef VFXSamplerCameraBuffer
        #define VFXSamplerCameraBuffer VFXSampler2D
    #endif
#endif

#ifdef IS_TRANSPARENT_PARTICLE
    #ifndef _SURFACE_TYPE_TRANSPARENT
        #define _SURFACE_TYPE_TRANSPARENT 1
    #endif
#endif

#ifdef VFX_SIX_WAY_COLOR_ABSORPTION
    #ifndef _SIX_WAY_COLOR_ABSORPTION
        #define _SIX_WAY_COLOR_ABSORPTION 1
    #endif
#endif

#ifdef VFX_BLENDMODE_PREMULTIPLY
    #ifndef _BLENDMODE_PREMULTIPLY
        #define _BLENDMODE_PREMULTIPLY 1
    #endif
#endif

#ifdef HAS_STRIPS
    #ifndef HAS_STRIPS_DATA
        #define HAS_STRIPS_DATA 1
    #endif
#endif

#ifndef UNITY_ACCESS_HYBRID_INSTANCED_PROP
    #define UNITY_ACCESS_HYBRID_INSTANCED_PROP(name, type) name
#endif

#ifndef USE_MULTI_COMPILE_XR_IN_OUTPUT_UPDATE
    #define USE_MULTI_COMPILE_XR_IN_OUTPUT_UPDATE 1
#endif

#ifndef FORCE_NORMAL_OUTPUT_UNLIT_VERTEX_SHADER
    #define FORCE_NORMAL_OUTPUT_UNLIT_VERTEX_SHADER 1
#endif

#ifndef CULL_VERTEX
    #if defined(USE_GEOMETRY_SHADER)
        #define CULL_VERTEX(o) return
    #else
        #define CULL_VERTEX(o) o.VFX_VARYING_POSCS.x = asfloat(0x7fc00000); return o
    #endif
#endif

#endif
