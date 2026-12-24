#ifndef UNBOUND_POSTFX_STDLIB_HLSL
#define UNBOUND_POSTFX_STDLIB_HLSL

#if defined(SHADER_API_D3D11)
    #include "API/D3D11.hlsl"
#elif defined(SHADER_API_D3D12)
    #include "API/D3D12.hlsl"
#elif defined(SHADER_API_METAL)
    #include "API/Metal.hlsl"
#elif defined(SHADER_API_VULKAN)
    #include "API/Vulkan.hlsl"
#elif defined(SHADER_API_WEBGPU)
    #include "API/WebGPU.hlsl"
#elif defined(SHADER_API_PSSL)
    #include "API/PSSL.hlsl"
#elif defined(SHADER_API_XBOXONE)
    #include "API/XboxOne.hlsl"
#elif defined(SHADER_API_SWITCH)
    #include "API/Switch.hlsl"
#else
    #include "API/OpenGL.hlsl"
#endif

#include "xRLib.hlsl"

#define HALF_MAX 65504.0
#define EPSILON 1.0e-4
#define PI 3.14159265359
#define TWO_PI 6.28318530718

float4 _ScreenParams;
float4 _ProjectionParams;
float4 _ZBufferParams;
float4 _Time;
float4 unity_DeltaTime;
float4 _PosScaleOffset;
float4 _UVScaleOffset;
float _RenderViewportScaleFactor;

float2 TransformTriangleVertexToUV(float2 vertex)
{
    return (vertex + 1.0) * 0.5;
}

float Linear01Depth(float z)
{
    return 1.0 / (_ZBufferParams.x * z + _ZBufferParams.y);
}

float LinearEyeDepth(float z)
{
    return 1.0 / (_ZBufferParams.z * z + _ZBufferParams.w);
}

float Max3(float a, float b, float c) { return max(max(a, b), c); }
float Min3(float a, float b, float c) { return min(min(a, b), c); }

float PositivePow(float base, float power)
{
    return pow(max(abs(base), 1.192092896e-07), power);
}

float2 PositivePow(float2 base, float2 power)
{
    return pow(max(abs(base), float2(1.192092896e-07, 1.192092896e-07)), power);
}

float3 PositivePow(float3 base, float3 power)
{
    return pow(max(abs(base), float3(1.192092896e-07, 1.192092896e-07, 1.192092896e-07)), power);
}

bool IsNanOrInf(float x)
{
    return !(x >= -HALF_MAX && x <= HALF_MAX);
}

bool AnyIsNan(float3 v)
{
    return IsNanOrInf(v.x) || IsNanOrInf(v.y) || IsNanOrInf(v.z);
}

float3 SafeHDR(float3 c)
{
    float3 clamped = min(c, HALF_MAX);
    return float3(
        IsNanOrInf(c.x) ? 0.0 : clamped.x,
        IsNanOrInf(c.y) ? 0.0 : clamped.y,
        IsNanOrInf(c.z) ? 0.0 : clamped.z
    );
}

float4 SafeHDR(float4 c)
{
    return float4(SafeHDR(c.rgb), IsNanOrInf(c.a) ? 1.0 : c.a);
}

struct AttributesDefault
{
    float3 vertex : POSITION;
};

struct VaryingsDefault
{
    float4 vertex : SV_POSITION;
    float2 texcoord : TEXCOORD0;
    float2 texcoordStereo : TEXCOORD1;
};

VaryingsDefault VertDefault(AttributesDefault v)
{
    VaryingsDefault o;
    float2 pos = v.vertex.xy;
#if defined(STEREO_DOUBLEWIDE_TARGET)
    pos = pos * _PosScaleOffset.xy + _PosScaleOffset.zw;
#endif
    o.vertex = float4(pos, 0.0, 1.0);
    o.texcoord = TransformTriangleVertexToUV(v.vertex.xy);
#if defined(UNITY_UV_STARTS_AT_TOP) && UNITY_UV_STARTS_AT_TOP
    o.texcoord = o.texcoord * float2(1.0, -1.0) + float2(0.0, 1.0);
#endif
    o.texcoordStereo = TransformStereoScreenSpaceTex(o.texcoord, 1.0);
    return o;
}

#endif
