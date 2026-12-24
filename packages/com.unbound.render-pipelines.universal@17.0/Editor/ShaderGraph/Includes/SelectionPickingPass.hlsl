// MIT License - Clean-room Unbound Universal RP ShaderGraph Scene Selection/Picking pass.
#ifndef UNBOUND_URP_SG_SELECTION_PICKING_PASS_INCLUDED
#define UNBOUND_URP_SG_SELECTION_PICKING_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

int _ObjectId;
int _PassValue;
float4 _SelectionID;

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

#if defined(SCENEPICKINGPASS)
    return (half4)_SelectionID;
#else
    return half4((half)_ObjectId, (half)_PassValue, 1.0h, 1.0h);
#endif
}

#endif
