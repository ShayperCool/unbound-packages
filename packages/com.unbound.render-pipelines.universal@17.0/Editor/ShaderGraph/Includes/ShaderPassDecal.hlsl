// MIT License - Clean-room Unbound Universal RP ShaderGraph Decal pass.
#ifndef UNBOUND_URP_SG_SHADER_PASS_DECAL_INCLUDED
#define UNBOUND_URP_SG_SHADER_PASS_DECAL_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderVariablesDecal.hlsl"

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
    half alpha = saturate(sd.Alpha);
    return half4(sd.BaseColor * alpha, 1.0h - alpha);
}

#endif
