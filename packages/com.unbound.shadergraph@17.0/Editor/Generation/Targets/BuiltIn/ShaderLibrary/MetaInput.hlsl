#ifndef BUILTIN_META_INPUT_INCLUDED
#define BUILTIN_META_INPUT_INCLUDED

#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Core.hlsl"

struct MetaInput
{
    half3 Albedo;
    half3 Emission;
};

half4 MetaFragment(MetaInput input)
{
    return half4(input.Albedo + input.Emission, 1.0h);
}

#endif // BUILTIN_META_INPUT_INCLUDED
