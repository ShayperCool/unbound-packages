#ifndef UNBOUND_URP_SHAPE_LIGHT_VARIABLES_INCLUDED
#define UNBOUND_URP_SHAPE_LIGHT_VARIABLES_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"

half4 _LightColor;
float4 _LightPos;
float4 _LightRadii;
float4 _LightAngles;
half _FalloffIntensity;
half _FalloffDistance;
half _LightVolumeOpacity;

#endif
