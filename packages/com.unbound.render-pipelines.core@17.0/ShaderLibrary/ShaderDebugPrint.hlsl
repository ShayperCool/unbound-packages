// Clean-room shader debug print helpers for ShaderLibrary/ShaderDebugPrint.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_SHADERDEBUGPRINT_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_SHADERDEBUGPRINT_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

#define SHADER_DEBUG_PRINT_TYPE_UINT   1u
#define SHADER_DEBUG_PRINT_TYPE_INT    2u
#define SHADER_DEBUG_PRINT_TYPE_FLOAT  3u
#define SHADER_DEBUG_PRINT_TYPE_BOOL   4u

uint PackDebugPrintHeader(uint typeId, uint componentCount)
{
    return (typeId & 0xFFFFu) | ((componentCount & 0xFFFFu) << 16u);
}

#endif
