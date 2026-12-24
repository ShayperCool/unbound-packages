// Clean-room physical camera exposure (EV100 / ISO / shutter / aperture) for ShaderLibrary/PhysicalCamera.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_PHYSICALCAMERA_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_PHYSICALCAMERA_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float ComputeEV100(float aperture, float shutterSpeed, float ISO)
{
    return log2((aperture * aperture) / max(shutterSpeed, FLT_EPS) * 100.0 / max(ISO, FLT_EPS));
}

float ConvertEV100ToExposure(float EV100)
{
    float maxLuminance = 1.2 * pow(2.0, EV100);
    return 1.0 / max(maxLuminance, FLT_EPS);
}

float ConvertExposureToEV100(float exposure)
{
    return log2(1.0 / max(1.2 * exposure, FLT_EPS));
}

#endif
