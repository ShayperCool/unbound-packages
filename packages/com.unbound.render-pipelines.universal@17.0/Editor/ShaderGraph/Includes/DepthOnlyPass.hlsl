#ifndef UNBOUND_URP_SG_DEPTH_ONLY_PASS_INCLUDED
#define UNBOUND_URP_SG_DEPTH_ONLY_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

PackedVaryings vert(Attributes input)
{
    Varyings output = BuildVaryings(input);
    return PackVaryings(output);
}

half4 frag(PackedVaryings packedInput) : SV_Target
{
    Varyings unpacked = UnpackVaryings(packedInput);
    UNITY_SETUP_INSTANCE_ID(unpacked);
    #if defined(_ALPHATEST_ON)
        SurfaceDescription sd = BuildSurfaceDescription(unpacked);
        clip(sd.Alpha - sd.AlphaClipThreshold);
    #endif
    return 0;
}

#endif
