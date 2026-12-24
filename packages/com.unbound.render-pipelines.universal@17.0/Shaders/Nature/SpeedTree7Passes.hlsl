// MIT License - Clean-room Unbound Universal RP SpeedTree 7 geometry passes.
#ifndef UNBOUND_URP_SPEEDTREE7_PASSES_INCLUDED
#define UNBOUND_URP_SPEEDTREE7_PASSES_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/Nature/SpeedTree7Input.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Nature/SpeedTree7CommonPasses.hlsl"

SpeedTree7Varyings SpeedTree7Vert(SpeedTree7Attributes input)
{
    return SpeedTree7CommonVert(input);
}

half4 SpeedTree7Frag(SpeedTree7Varyings input) : SV_Target
{
    return SpeedTree7CommonFrag(input);
}

half4 SpeedTree7DepthNormalsFrag(SpeedTree7Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    half4 diffuse = (half4)SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * _Color;
    AlphaDiscard(diffuse.a, _Cutoff);
    return half4(UrpPackGBufferNormal((half3)input.normalWS), _Shininess);
}

#endif
