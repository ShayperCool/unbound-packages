// Clean-room foveated rendering helpers for ShaderLibrary/FoveatedRendering.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_FOVEATEDRENDERING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_FOVEATEDRENDERING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"

float2 RemapFoveatedRenderingNonUniformToLinear(float2 uv) { return uv; }
float2 RemapFoveatedRenderingLinearToNonUniform(float2 uv) { return uv; }
float2 FoveatedRemapNonUniformToLinear(float2 uv) { return uv; }
float2 FoveatedRemapLinearToNonUniform(float2 uv) { return uv; }
float2 FoveatedRemapNonUniformToLinear(float2 uv, float4 params) { return uv; }
float2 FoveatedRemapLinearToNonUniform(float2 uv, float4 params) { return uv; }
float4 FoveatedRemapNonUniformToLinear(float4 uv) { return uv; }
float4 FoveatedRemapLinearToNonUniform(float4 uv) { return uv; }
float2 RemapFoveatedRenderingResolve(float2 uv) { return uv; }
float2 RemapFoveatedRenderingDistort(float2 uv) { return uv; }
float2 RemapFoveatedRenderingPrevFrameLinearToNonUniform(float2 uv) { return uv; }
float2 RemapFoveatedRenderingPrevFrameNonUniformToLinear(float2 uv) { return uv; }

#endif
