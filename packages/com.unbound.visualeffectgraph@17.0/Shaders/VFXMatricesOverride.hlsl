#ifndef UNITY_VISUAL_EFFECT_MATRICES_OVERRIDE_INCLUDED
#define UNITY_VISUAL_EFFECT_MATRICES_OVERRIDE_INCLUDED

#ifndef HAVE_VFX_MODIFICATION
    #error "VFXMatricesOverride.hlsl requires HAVE_VFX_MODIFICATION to be defined."
#endif

#ifdef UNITY_SPACE_TRANSFORMS_INCLUDED
    #error "VFXMatricesOverride.hlsl must be included before SpaceTransforms.hlsl."
#endif

#if !defined(UNITY_COMMON_INCLUDED) && !defined(UNBOUND_URP_IDENTITY4X4_DEFINED) && !(defined(UNBOUND_CORE_COMMON_INCLUDED) && defined(SHADER_STAGE_COMPUTE))
#define UNBOUND_URP_IDENTITY4X4_DEFINED
static const float4x4 k_identity4x4 = float4x4(
    1.0, 0.0, 0.0, 0.0,
    0.0, 1.0, 0.0, 0.0,
    0.0, 0.0, 1.0, 0.0,
    0.0, 0.0, 0.0, 1.0
);
#endif

#ifdef SHADER_STAGE_COMPUTE

static float4x4 vfxLocalToWorld;
static float4x4 vfxWorldToLocal;

#ifdef UNITY_MATRIX_M
    #undef UNITY_MATRIX_M
#endif
#ifdef UNITY_MATRIX_I_M
    #undef UNITY_MATRIX_I_M
#endif

#if defined(MODIFY_MATRIX_FOR_CAMERA_RELATIVE_RENDERING)
    #define UNITY_MATRIX_M ApplyCameraTranslationToMatrix(vfxLocalToWorld)
    #define UNITY_MATRIX_I_M ApplyCameraTranslationToInverseMatrix(vfxWorldToLocal)
#else
    #define UNITY_MATRIX_M vfxLocalToWorld
    #define UNITY_MATRIX_I_M vfxWorldToLocal
#endif

#else // Non-compute stages (vertex / fragment)

float4x4 GetSGVFXUnityObjectToWorldBackup()
{
    #ifdef UNITY_MATRIX_M
        return UNITY_MATRIX_M;
    #else
        return unity_ObjectToWorld;
    #endif
}

float4x4 GetSGVFXUnityWorldToObjectBackup()
{
    #ifdef UNITY_MATRIX_I_M
        return UNITY_MATRIX_I_M;
    #else
        return unity_WorldToObject;
    #endif
}

float4x4 GetSGVFXUnityObjectToWorld()
{
    return GetSGVFXUnityObjectToWorldBackup();
}

float4x4 GetSGVFXUnityWorldToObject()
{
    return GetSGVFXUnityWorldToObjectBackup();
}

static float4x4 elementToWorld;
static float4x4 worldToElement;

#ifdef UNITY_MATRIX_M
    #undef UNITY_MATRIX_M
#endif
#ifdef UNITY_MATRIX_I_M
    #undef UNITY_MATRIX_I_M
#endif

#define UNITY_MATRIX_M elementToWorld
#define UNITY_MATRIX_I_M worldToElement

#endif // SHADER_STAGE_COMPUTE

#endif // UNITY_VISUAL_EFFECT_MATRICES_OVERRIDE_INCLUDED
