// MIT License - Clean-room Unbound Universal RP ShaderGraph Lighting Meta pass.
#ifndef UNBOUND_URP_SG_LIGHTING_META_PASS_INCLUDED
#define UNBOUND_URP_SG_LIGHTING_META_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/BRDF.hlsl"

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

    MetaInput metaInput;
    metaInput.Albedo = sd.BaseColor;
    metaInput.Emission = sd.Emission;
    return MetaFragment(metaInput);
}

#endif
