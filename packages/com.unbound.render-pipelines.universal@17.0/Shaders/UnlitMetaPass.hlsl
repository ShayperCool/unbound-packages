// MIT License - Clean-room Unbound Universal RP Unlit Meta pass.
#ifndef UNBOUND_URP_UNLIT_META_PASS_INCLUDED
#define UNBOUND_URP_UNLIT_META_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UniversalMetaPass.hlsl"

half4 UniversalFragmentMetaUnlit(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    SurfaceData surfaceData;
    InitializeUnlitSurfaceData(TRANSFORM_TEX(input.uv, _BaseMap), surfaceData);
    MetaInput metaInput;
    metaInput.Albedo = surfaceData.albedo;
    metaInput.Emission = surfaceData.emission;
    return UniversalMetaFragment(metaInput);
}

#endif
