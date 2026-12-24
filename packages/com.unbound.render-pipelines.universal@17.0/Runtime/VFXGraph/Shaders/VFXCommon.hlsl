#ifndef UNBOUND_URP_VFX_COMMON_HLSL
#define UNBOUND_URP_VFX_COMMON_HLSL

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Runtime/VFXGraph/Shaders/VFXDefines.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/AmbientOcclusion.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPass.hlsl"

// Core or the VFX output supplies the identity matrix. The latter
// can declare it after these includes, so no fallback belongs here.

// NOTE: DistanceFromPlane is provided by Core RP GeometricTools / VisualEffectGraph;
// URP VFX compute kernels expect _FrustumPlanes in VFXCommon.hlsl.
float4 _FrustumPlanes[6];

// NOTE: vfxLocalToWorld, vfxWorldToLocal, elementToWorld, worldToElement are owned
// exclusively by com.unity.visualeffectgraph/Shaders/VFXMatricesOverride.hlsl.

float4x4 VFXGetObjectToWorldMatrix()
{
    #if defined(HAVE_VFX_MODIFICATION) && !defined(SHADER_STAGE_COMPUTE)
        return GetSGVFXUnityObjectToWorld();
    #else
        return UNITY_MATRIX_M;
    #endif
}

float4x4 VFXGetWorldToObjectMatrix()
{
    #if defined(HAVE_VFX_MODIFICATION) && !defined(SHADER_STAGE_COMPUTE)
        return GetSGVFXUnityWorldToObject();
    #else
        return UNITY_MATRIX_I_M;
    #endif
}

float4x4 VFXGetViewToWorldMatrix() { return UNITY_MATRIX_I_V; }
float4x4 VFXGetWorldToViewMatrix() { return UNITY_MATRIX_V; }
float3x3 VFXGetWorldToViewRotMatrix() { return (float3x3)UNITY_MATRIX_V; }
float4x4 VFXGetViewToHClipMatrix() { return UNITY_MATRIX_P; }
float4x4 VFXGetWorldToHClipMatrix() { return UNITY_MATRIX_VP; }
float4x4 VFXGetHClipToWorldMatrix() { return UNITY_MATRIX_I_VP; }
float3 VFXGetViewWorldPosition() { return GetCurrentViewPosition(); }
float3 VFXGetCameraWorldDirection() { return unity_CameraToWorld._m02_m12_m22; }
float3 VFXGetPositionRWS(float3 posWS) { return posWS; }
float3 VFXGetAbsolutePositionWS(float3 posRWS) { return posRWS; }
float3 VFXTransformPositionWorldToCameraRelative(float3 posWS) { return posWS; }

float4x4 ApplyCameraTranslationToMatrix(float4x4 modelMatrix) { return modelMatrix; }
float4x4 ApplyCameraTranslationToInverseMatrix(float4x4 inverseModelMatrix) { return inverseModelMatrix; }

float4 VFXTransformPositionWorldToClip(float3 posWS) { return TransformWorldToHClip(posWS); }
float4 VFXTransformPositionWorldToNonJitteredClip(float3 posWS) { return TransformWorldToHClip(posWS); }
float4 VFXTransformPositionWorldToPreviousClip(float3 posWS) { return TransformWorldToHClip(posWS); }

float3 VFXTransformPositionObjectToWorld(float3 posOS) { return mul(VFXGetObjectToWorldMatrix(), float4(posOS, 1.0)).xyz; }
float3 VFXTransformPreviousObjectToWorld(float3 posOS) { return mul(VFXGetObjectToWorldMatrix(), float4(posOS, 1.0)).xyz; }
float4 VFXTransformPositionObjectToClip(float3 posOS) { return VFXTransformPositionWorldToClip(VFXTransformPositionObjectToWorld(posOS)); }
float4 VFXTransformPositionObjectToNonJitteredClip(float3 posOS) { return VFXTransformPositionWorldToNonJitteredClip(VFXTransformPositionObjectToWorld(posOS)); }
float4 VFXTransformPositionObjectToPreviousClip(float3 posOS) { return VFXTransformPositionWorldToPreviousClip(VFXTransformPreviousObjectToWorld(posOS)); }

float3 VFXTransformPositionWorldToView(float3 posWS) { return TransformWorldToView(posWS); }
float3 VFXTransformDirectionWorldToView(float3 dirWS) { return mul((float3x3)UNITY_MATRIX_V, dirWS); }
float3 VFXTransformNormalWorldToView(float3 nWS) { return SafeNormalize(mul((float3x3)UNITY_MATRIX_V, nWS)); }
float3 VFXTransformDirectionObjectToWorld(float3 dirOS) { return TransformObjectToWorldDir(dirOS); }
float3 VFXTransformNormalObjectToWorld(float3 nOS) { return TransformObjectToWorldNormal(nOS); }

float2 VFXGetNormalizedScreenSpaceUV(float4 clipPos)
{
    return GetNormalizedScreenSpaceUV(clipPos);
}

void VFXEncodeMotionVector(float2 velocity, out float4 outBuffer)
{
    outBuffer = float4(velocity.xy, 0.0, 0.0);
}

float VFXSampleDepth(float4 posSS)
{
    float2 uv = GetNormalizedScreenSpaceUV(posSS.xy);
    return SampleSceneDepth(uv);
}

void VFXApplyShadowBias(inout float4 posCS, inout float3 posWS, float3 normalWS)
{
    posWS = ApplyShadowBias(posWS, normalWS, _LightDirection);
    posCS = TransformWorldToHClip(posWS);
}

void VFXApplyShadowBias(inout float4 posCS, inout float3 posWS)
{
    VFXApplyShadowBias(posCS, posWS, _LightDirection);
}

float4 VFXApplyAO(float4 color, float4 posCS)
{
    #if defined(_SCREEN_SPACE_OCCLUSION) && !defined(_SURFACE_TYPE_TRANSPARENT)
        float2 uv = GetNormalizedScreenSpaceUV(posCS);
        AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(uv);
        color.rgb *= aoFactor.directAmbientOcclusion;
    #endif
    return color;
}

float4 VFXTransformFinalColor(float4 color, float4 posCS)
{
    return color;
}

float4 VFXApplyFog(float4 color, float4 posCS, float3 posWS)
{
    #if defined(USE_FOG)
        float viewDist = length(_WorldSpaceCameraPos - posWS);
        half fogFactor = (half)ComputeFogFactorZ0ToFar(viewDist);
        half fogIntensity = ComputeFogIntensity(fogFactor);
        #if defined(VFX_BLENDMODE_ADD)
            color.rgb *= fogIntensity;
        #elif defined(VFX_BLENDMODE_PREMULTIPLY)
            color.rgb = lerp(unity_FogColor.rgb * color.a, color.rgb, fogIntensity);
        #else
            color.rgb = lerp(unity_FogColor.rgb, color.rgb, fogIntensity);
        #endif
    #endif
    return color;
}

float4 VFXApplyPreExposure(float4 color, float exposureWeight)
{
    return color;
}

float3 VFXApplyPreExposure(float3 color, float exposureWeight)
{
    return color;
}

#ifdef VFX_VARYING_PS_INPUTS
void VFXTransformPSInputs(inout VFX_VARYING_PS_INPUTS input)
{
}

float4 VFXApplyPreExposure(float4 color, VFX_VARYING_PS_INPUTS input)
{
    return color;
}
#endif

#ifndef VFXComputePixelOutputToNormalBuffer
    #define VFXComputePixelOutputToNormalBuffer(i, normalWS, uvData, outNormalBuffer) \
        outNormalBuffer = float4(UrpPackGBufferNormal(normalWS), 0.0)
#endif

#endif
