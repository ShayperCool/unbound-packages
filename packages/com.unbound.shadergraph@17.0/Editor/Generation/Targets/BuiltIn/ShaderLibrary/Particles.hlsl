#ifndef BUILTIN_PARTICLES_INCLUDED
#define BUILTIN_PARTICLES_INCLUDED

#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Core.hlsl"

half4 MixParticleColor(half4 baseColor, half4 particleColor)
{
    return baseColor * particleColor;
}

#endif // BUILTIN_PARTICLES_INCLUDED
