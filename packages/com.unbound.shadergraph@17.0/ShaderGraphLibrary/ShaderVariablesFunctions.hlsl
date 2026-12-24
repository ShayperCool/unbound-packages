#ifndef UNITY_SHADER_VARIABLES_FUNCTIONS_INCLUDED
#define UNITY_SHADER_VARIABLES_FUNCTIONS_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl"

float3 GetPrimaryCameraPosition()
{
#if (SHADEROPTIONS_CAMERA_RELATIVE_RENDERING != 0)
    return float3(0.0f, 0.0f, 0.0f);
#else
    return _WorldSpaceCameraPos;
#endif
}

float3 GetCurrentViewPosition()
{
    return GetPrimaryCameraPosition();
}

float3 GetViewForwardDir()
{
    float4x4 viewMat = GetWorldToViewMatrix();
    return -viewMat[2].xyz;
}

bool IsPerspectiveProjection()
{
    return (unity_OrthoParams.w == 0.0f);
}

float3 GetWorldSpaceNormalizeViewDir(float3 positionWS)
{
    if (IsPerspectiveProjection())
    {
        return normalize(GetCurrentViewPosition() - positionWS);
    }
    return -GetViewForwardDir();
}

void GetLeftHandedViewSpaceMatrices(out float4x4 viewMatrix, out float4x4 projMatrix)
{
    viewMatrix = UNITY_MATRIX_V;
    viewMatrix._31_32_33_34 = -viewMatrix._31_32_33_34;

    projMatrix = UNITY_MATRIX_P;
    projMatrix._13_23_33_43 = -projMatrix._13_23_33_43;
}

#if defined(UNITY_REVERSED_Z)
    #if defined(SHADER_API_OPENGL) || defined(SHADER_API_GLES) || defined(SHADER_API_GLES3)
        #define UNITY_Z_0_FAR_FROM_CLIPSPACE(coord) max((_ProjectionParams.y + (coord)) * (_ProjectionParams.z / max(_ProjectionParams.y, 1e-5f)), 0.0f)
    #else
        #define UNITY_Z_0_FAR_FROM_CLIPSPACE(coord) max((_ProjectionParams.y - (coord)) * (_ProjectionParams.z / max(_ProjectionParams.y, 1e-5f)), 0.0f)
    #endif
#elif defined(UNITY_UV_STARTS_AT_TOP)
    #define UNITY_Z_0_FAR_FROM_CLIPSPACE(coord) (coord)
#else
    #define UNITY_Z_0_FAR_FROM_CLIPSPACE(coord) (coord)
#endif

#endif // UNITY_SHADER_VARIABLES_FUNCTIONS_INCLUDED
