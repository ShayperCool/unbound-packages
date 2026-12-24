#ifndef UNBOUND_URP_NORMALS_RENDERING_SHARED_INCLUDED
#define UNBOUND_URP_NORMALS_RENDERING_SHARED_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

half4 NormalsRenderingShared(half4 color, half3 normalTS, half3 tangent, half3 bitangent, half3 normal)
{
    normalTS.xy *= (half2)unity_SpriteProps.xy;
    // Preserve the sampled magnitude when writing the normals buffer.
    // Normalizing here changes the diffuse response of filtered sprite normals.
    half3 normalWS = mul(normalTS, half3x3(tangent, bitangent, normal));
    return half4(0.5h * (normalWS + 1.0h), color.a);
}

#endif
