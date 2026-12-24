// MIT License - Clean-room Unbound Universal RP Lit Meta pass.
#ifndef UNBOUND_URP_LIT_META_PASS_INCLUDED
#define UNBOUND_URP_LIT_META_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UniversalMetaPass.hlsl"

half4 UniversalFragmentMetaLit(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(TRANSFORM_TEX(input.uv, _BaseMap), surfaceData);
    return EvaluateUniversalMetaLit(surfaceData);
}

#endif
