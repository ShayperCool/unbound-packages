#ifndef UNBOUND_URP_SG_SPRITE_LIT_PASS_INCLUDED
#define UNBOUND_URP_SG_SPRITE_LIT_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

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

    #if defined(_ALPHATEST_ON)
        clip(color.a - sd.AlphaClipThreshold);
    #endif

    float2 lightingUV = GetNormalizedScreenSpaceUV(unpacked.positionCS);
    #if defined(VARYINGS_NEED_TEXCOORD0)
        float2 uv = unpacked.texCoord0.xy;
    #else
        float2 uv = lightingUV;
    #endif

    SurfaceData2D surfaceData;
    InputData2D inputData;
    #if defined(URP_GRAPH_MASK)
        InitializeSurfaceData(color.rgb, color.a, sd.SpriteMask, surfaceData);
    #else
        InitializeSurfaceData(color.rgb, color.a, half4(1.0h, 1.0h, 1.0h, 1.0h), surfaceData);
    #endif
    InitializeInputData(uv, lightingUV, inputData);
    return CombinedShapeLightShared(surfaceData, inputData);
}

#endif
