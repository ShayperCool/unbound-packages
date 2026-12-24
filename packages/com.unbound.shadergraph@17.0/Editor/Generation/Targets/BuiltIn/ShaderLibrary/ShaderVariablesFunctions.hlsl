#ifndef BUILTIN_SHADER_VARIABLES_FUNCTIONS_INCLUDED
#define BUILTIN_SHADER_VARIABLES_FUNCTIONS_INCLUDED

#include "Packages/com.unity.shadergraph/ShaderGraphLibrary/ShaderVariablesFunctions.hlsl"

half3 ComputeFogColor(half3 fragColor, half fogFactor)
{
    return lerp(unity_FogColor.rgb, fragColor, saturate(fogFactor));
}

half ComputeFogFactor(float z)
{
    float clipZ_0Far = UNITY_Z_0_FAR_FROM_CLIPSPACE(z);
    return saturate(clipZ_0Far * unity_FogParams.z + unity_FogParams.w);
}

#endif // BUILTIN_SHADER_VARIABLES_FUNCTIONS_INCLUDED
