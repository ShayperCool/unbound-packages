#ifndef UNBOUND_URP_SG_PBR2D_PASS_INCLUDED
#define UNBOUND_URP_SG_PBR2D_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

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

    float2 lightingUV = GetNormalizedScreenSpaceUV(unpacked.positionCS);
    #if defined(VARYINGS_NEED_TEXCOORD0)
        float2 uv = unpacked.texCoord0.xy;
    #else
        float2 uv = lightingUV;
    #endif

    SurfaceData2D surfaceData;
    InputData2D inputData;
    InitializeSurfaceData(sd.BaseColor, sd.Alpha, half4(1.0h, 1.0h, 1.0h, 1.0h), surfaceData);
    InitializeInputData(uv, lightingUV, inputData);
    return CombinedShapeLightShared(surfaceData, inputData);
}

#endif
