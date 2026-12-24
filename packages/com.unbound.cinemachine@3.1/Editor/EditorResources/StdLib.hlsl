// Clean-room HLSL helper header for Unbound Cinemachine Editor resources.
#ifndef UNBOUND_CM_STDLIB_INCLUDED
#define UNBOUND_CM_STDLIB_INCLUDED
float CmSaturate(float x) { return clamp(x, 0.0, 1.0); }
float3 CmSaturate(float3 x) { return clamp(x, 0.0, 1.0); }
float CmLuminance(float3 rgb) { return dot(rgb, float3(0.2126729, 0.7151522, 0.0721750)); }
#endif
