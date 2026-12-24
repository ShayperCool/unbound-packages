// MIT License - Clean-room Unbound Universal RP SimpleLit Meta pass.
#ifndef UNBOUND_URP_SIMPLE_LIT_META_PASS_INCLUDED
#define UNBOUND_URP_SIMPLE_LIT_META_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UniversalMetaPass.hlsl"

half4 UniversalFragmentMetaSimple(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    SurfaceData surfaceData;
    InitializeSimpleLitSurfaceData(TRANSFORM_TEX(input.uv, _BaseMap), surfaceData);
    return EvaluateUniversalMetaSimple(surfaceData);
}

#endif
