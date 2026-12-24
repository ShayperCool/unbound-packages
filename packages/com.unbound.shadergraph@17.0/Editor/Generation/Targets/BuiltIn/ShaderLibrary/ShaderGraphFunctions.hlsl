#ifndef BUILTIN_SHADERGRAPH_FUNCTIONS_INCLUDED
#define BUILTIN_SHADERGRAPH_FUNCTIONS_INCLUDED

#define BUILTIN_TARGET_API 1

bool IsGammaSpace()
{
#ifdef UNITY_COLORSPACE_GAMMA
    return true;
#else
    return false;
#endif
}

#include "Packages/com.unity.shadergraph/ShaderGraphLibrary/Functions.hlsl"

#endif // BUILTIN_SHADERGRAPH_FUNCTIONS_INCLUDED
