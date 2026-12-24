#ifndef UNBOUND_URP_SG_UNLIT_PASS_INCLUDED
#define UNBOUND_URP_SG_UNLIT_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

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

    #if defined(_ALPHATEST_ON)
        clip(sd.Alpha - sd.AlphaClipThreshold);
    #endif

    half3 color = sd.BaseColor;
    #if defined(_SCREEN_SPACE_OCCLUSION) && !defined(_SURFACE_TYPE_TRANSPARENT)
        float2 screenUV = GetNormalizedScreenSpaceUV(unpacked.positionCS);
        color *= GetScreenSpaceAmbientOcclusion(screenUV).directAmbientOcclusion;
    #endif
    #if defined(VARYINGS_NEED_FOG_AND_VERTEX_LIGHT)
        color = MixFog(color, unpacked.fogFactorAndVertexLight.x);
    #elif defined(VARYINGS_NEED_POSITION_WS)
        float viewDist = max(0.0, -TransformWorldToView(unpacked.positionWS).z);
        color = MixFog(color, (half)ComputeFogFactorZ0ToFar(viewDist));
    #endif
    return half4(color, sd.Alpha);
}

#endif
