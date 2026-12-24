// MIT License - Clean-room Unbound Universal RP ShaderGraph UI Canvas pass.
#ifndef UNBOUND_URP_SG_CANVAS_PASS_INCLUDED
#define UNBOUND_URP_SG_CANVAS_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float4 _ClipRect;
float _UIMaskSoftnessX;
float _UIMaskSoftnessY;

half ComputeCanvas2DClipping(float2 position, float4 clipRect)
{
    float2 inside = step(clipRect.xy, position.xy) * step(position.xy, clipRect.zw);
    return (half)(inside.x * inside.y);
}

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
    half alpha = sd.Alpha;
#if defined(UNITY_UI_CLIP_RECT) && defined(VARYINGS_NEED_POSITION_WS)
    alpha *= ComputeCanvas2DClipping(unpacked.positionWS.xy, _ClipRect);
#endif
#if defined(UNITY_UI_ALPHACLIP) || defined(_ALPHATEST_ON)
    clip(alpha - 0.001h);
#endif
    return half4(sd.BaseColor, alpha);
}

#endif
