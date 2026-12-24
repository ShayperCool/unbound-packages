// Clean-room thread-group and wave helpers for ShaderLibrary/Threading.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_THREADING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_THREADING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/ThreadingEmuImpl.hlsl"

uint FlattenGroupThreadID(uint3 gtid, uint3 groupDim)
{
    return gtid.x + gtid.y * groupDim.x + gtid.z * (groupDim.x * groupDim.y);
}

#endif
