// Clean-room virtual texturing entry points for ShaderLibrary/VirtualTexturing.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_VIRTUALTEXTURING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_VIRTUALTEXTURING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/TextureStack.hlsl"

float4 SampleVirtualTextureLayer(TEXTURE2D_PARAM(tex, smp), StackInfo info)
{
    return SAMPLE_TEXTURE2D_LOD(tex, smp, info.uv, info.lod);
}

#endif
