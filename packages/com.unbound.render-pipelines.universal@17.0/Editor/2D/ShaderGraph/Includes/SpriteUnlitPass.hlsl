#ifndef UNBOUND_URP_SG_SPRITE_UNLIT_PASS_INCLUDED
#define UNBOUND_URP_SG_SPRITE_UNLIT_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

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
    half4 color = SpriteGraphColor(sd);

    #if !defined(HAVE_VFX_MODIFICATION) && !defined(_DISABLE_COLOR_TINT) && defined(VARYINGS_NEED_COLOR)
        color *= half4(unpacked.color);
    #endif

    if (color.a == 0.0h)
        discard;

    #if defined(_ALPHATEST_ON)
        clip(color.a - sd.AlphaClipThreshold);
    #endif

    return color;
}

#endif
