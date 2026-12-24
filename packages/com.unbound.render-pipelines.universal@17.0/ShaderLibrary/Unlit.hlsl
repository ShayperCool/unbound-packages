// MIT License - Clean-room Unbound Universal RP Unlit shading utilities.
#ifndef UNBOUND_URP_UNLIT_INCLUDED
#define UNBOUND_URP_UNLIT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

struct UnlitSurfaceData
{
    half3 albedo;
    half alpha;
    half3 emission;
};

UnlitSurfaceData InitializeUnlitSurfaceData(half4 baseColor, half alphaCutoff)
{
    UnlitSurfaceData s;
    AlphaDiscard(baseColor.a, alphaCutoff);
    s.albedo = baseColor.rgb;
    s.alpha = baseColor.a;
    s.emission = half3(0.0h, 0.0h, 0.0h);
    return s;
}

half4 UniversalFragmentUnlitWithFog(InputData inputData, SurfaceData surfaceData)
{
    half4 color = UniversalFragmentUnlit(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    return color;
}

half4 ApplyUnlitColorTint(half4 texColor, half4 tintColor, half alphaCutoff)
{
    half4 result = texColor * tintColor;
    AlphaDiscard(result.a, alphaCutoff);
    return result;
}

#endif
