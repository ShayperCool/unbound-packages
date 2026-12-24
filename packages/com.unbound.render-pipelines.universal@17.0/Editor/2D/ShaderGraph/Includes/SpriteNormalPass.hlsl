#ifndef UNBOUND_URP_SG_SPRITE_NORMAL_PASS_INCLUDED
#define UNBOUND_URP_SG_SPRITE_NORMAL_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/NormalsRenderingShared.hlsl"

#include "Packages/com.unity.render-pipelines.universal/Editor/2D/ShaderGraph/Includes/SpriteGraphColor.hlsl"

PackedVaryings vert(Attributes input)
{
    Varyings output = BuildVaryings(input);
    return PackVaryings(output);
}

half4 frag(PackedVaryings packedInput) : SV_Target
{
    Varyings unpacked = UnpackVaryings(packedInput);
    UNITY_SETUP_INSTANCE_ID(unpacked);

    SurfaceDescription sd = BuildSurfaceDescription(unpacked);
    half4 surface = SpriteGraphColor(sd);
    half alpha = surface.a;
    #if !defined(HAVE_VFX_MODIFICATION) && !defined(_DISABLE_COLOR_TINT) && defined(VARYINGS_NEED_COLOR)
        alpha *= (half)unpacked.color.a;
    #endif

    #if defined(_ALPHATEST_ON)
        clip(alpha - sd.AlphaClipThreshold);
    #endif

    half3 normalTS = half3(0.0h, 0.0h, 1.0h);
    #if defined(NORMAL_DROPOFF_TS)
        normalTS = sd.NormalTS;
    #endif

    #if defined(VARYINGS_NEED_NORMAL_WS) && defined(VARYINGS_NEED_TANGENT_WS)
        half3 normal = normalize(unpacked.normalWS);
        half3 tangent = normalize(unpacked.tangentWS.xyz);
        half3 bitangent = cross(normal, tangent) * unpacked.tangentWS.w;
    #else
        // A sprite faces the camera. A flat normal points back along the
        // viewing ray, including when the camera is rotated.
        half3 normal = -GetViewForwardDir();
        half3 tangent = UNITY_MATRIX_V[0].xyz;
        half3 bitangent = UNITY_MATRIX_V[1].xyz;
    #endif
    return NormalsRenderingShared(half4(surface.rgb, alpha), normalTS, tangent, bitangent, normal);
}

#endif
