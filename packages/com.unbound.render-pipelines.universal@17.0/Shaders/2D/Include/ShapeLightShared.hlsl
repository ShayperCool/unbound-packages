#ifndef UNBOUND_URP_SHAPE_LIGHT_SHARED_INCLUDED
#define UNBOUND_URP_SHAPE_LIGHT_SHARED_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightVariables.hlsl"

half4 ShapeLightShared(half4 lightColor, half falloff)
{
    return half4(lightColor.rgb * falloff, lightColor.a);
}

#endif
