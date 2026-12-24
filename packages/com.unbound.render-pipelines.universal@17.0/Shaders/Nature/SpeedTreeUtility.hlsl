// MIT License - Clean-room Unbound Universal RP SpeedTree wind & foliage utilities.
#ifndef UNBOUND_URP_SPEEDTREE_UTILITY_INCLUDED
#define UNBOUND_URP_SPEEDTREE_UTILITY_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float4 _ST_WindVector;
float4 _ST_WindGlobal;
float4 _ST_WindBranch;
float4 _ST_WindBranchTwitch;
float4 _ST_WindBranchWhip;
float4 _ST_WindBranchAnchor;
float4 _ST_WindBranchAdherences;
float4 _ST_WindTurbulences;
float4 _ST_WindLeaf1Ripple;
float4 _ST_WindLeaf1Tumble;
float4 _ST_WindLeaf1Twitch;
float4 _ST_WindLeaf2Ripple;
float4 _ST_WindLeaf2Tumble;
float4 _ST_WindLeaf2Twitch;
float4 _ST_WindFrondRipple;

float4 SpeedTreeSmoothCurve(float4 x)
{
    return x * x * (3.0 - 2.0 * x);
}

float4 SpeedTreeTriangleWave(float4 x)
{
    return abs(frac(x + 0.5) * 2.0 - 1.0);
}

float4 SpeedTreeSmoothTriangleWave(float4 x)
{
    return SpeedTreeSmoothCurve(SpeedTreeTriangleWave(x));
}

float3 ApplySpeedTreeGlobalWind(float3 positionOS, float windQuality)
{
    if (windQuality <= 0.0)
        return positionOS;
    float time = _ST_WindGlobal.x + _Time.y * 0.5;
    float heightFactor = saturate(positionOS.y * max(_ST_WindGlobal.z, 0.05));
    float sway = sin(time + positionOS.x * 0.5 + positionOS.z * 0.5) * _ST_WindGlobal.y * heightFactor;
    positionOS.xyz += _ST_WindVector.xyz * sway;
    return positionOS;
}

half3 ApplySpeedTreeHueVariation(half3 albedo, half4 hueColor, float3 objectOriginWS)
{
    float hash = frac(objectOriginWS.x * 0.317 + objectOriginWS.y * 0.571 + objectOriginWS.z * 0.733);
    half amount = saturate((half)hash * hueColor.a);
    return lerp(albedo, hueColor.rgb, amount);
}

#endif
