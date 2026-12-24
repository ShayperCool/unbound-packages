#ifndef BUILTIN_LIGHTING_INCLUDED
#define BUILTIN_LIGHTING_INCLUDED

#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Input.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/SurfaceData.hlsl"

struct Light
{
    half3 direction;
    half3 color;
    float distanceAttenuation;
    half shadowAttenuation;
};

Light GetMainLight()
{
    Light light;
    light.direction = half3(0.0h, 1.0h, 0.0h);
    light.color = half3(1.0h, 1.0h, 1.0h);
    light.distanceAttenuation = 1.0f;
    light.shadowAttenuation = 1.0h;
    return light;
}

half4 BuiltInFragmentPBR(InputData inputData, SurfaceData surfaceData)
{
    Light mainLight = GetMainLight();
    half ndl = saturate(dot(normalize(inputData.normalWS), mainLight.direction));
    half3 diffuse = surfaceData.albedo * (mainLight.color * ndl + inputData.bakedGI);
    half3 color = diffuse * surfaceData.occlusion + surfaceData.emission;
    return half4(color, surfaceData.alpha);
}

#endif // BUILTIN_LIGHTING_INCLUDED
