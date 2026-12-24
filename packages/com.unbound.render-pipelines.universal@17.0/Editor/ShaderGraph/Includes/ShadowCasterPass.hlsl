#ifndef UNBOUND_URP_SG_SHADOW_CASTER_PASS_INCLUDED
#define UNBOUND_URP_SG_SHADOW_CASTER_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

PackedVaryings vert(Attributes input)
{
    Varyings output = BuildVaryings(input);
    #if defined(VARYINGS_NEED_POSITION_WS) && defined(VARYINGS_NEED_NORMAL_WS)
        #if _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 lightDirectionWS = normalize(_LightPosition.xyz - output.positionWS);
        #else
            float3 lightDirectionWS = _LightDirection;
        #endif
        float3 posWS = ApplyShadowBias(output.positionWS, SafeNormalize(output.normalWS), lightDirectionWS);
        output.positionCS = ApplyShadowClamping(TransformWorldToHClip(posWS));
    #endif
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
