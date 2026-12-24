// Clean-room UnityTexture wrapper structs and builders for ShaderLibrary/Texture.hlsl.
#ifndef UNBOUND_CORE_TEXTURE_INCLUDED
#define UNBOUND_CORE_TEXTURE_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

struct UnitySamplerState
{
    SamplerState samplerstate;
};

UnitySamplerState UnityBuildSamplerStateStruct(SamplerState samplerstate)
{
    UnitySamplerState result;
    result.samplerstate = samplerstate;
    return result;
}

struct UnityTexture2D
{
    Texture2D tex;
    SamplerState samplerstate;
    float4 texelSize;
    float4 scaleTranslate;
    float4 hdrDecode;

    float2 GetTransformedUV(float2 uv)
    {
        return uv * scaleTranslate.xy + scaleTranslate.zw;
    }

    float4 Sample(float2 uv)
    {
        return SAMPLE_TEXTURE2D(tex, samplerstate, uv);
    }

    float4 Sample(SamplerState s, float2 uv)
    {
        return SAMPLE_TEXTURE2D(tex, s, uv);
    }

    float4 SampleLevel(float2 uv, float lod)
    {
        return SAMPLE_TEXTURE2D_LOD(tex, samplerstate, uv, lod);
    }

    float4 SampleLevel(SamplerState s, float2 uv, float lod)
    {
        return SAMPLE_TEXTURE2D_LOD(tex, s, uv, lod);
    }

    float4 SampleBias(float2 uv, float bias)
    {
        return SAMPLE_TEXTURE2D_BIAS(tex, samplerstate, uv, bias);
    }

    float4 SampleGrad(float2 uv, float2 dpdx, float2 dpdy)
    {
        return SAMPLE_TEXTURE2D_GRAD(tex, samplerstate, uv, dpdx, dpdy);
    }

    float4 Load(int3 location)
    {
        return tex.Load(location);
    }

    float4 Gather(float2 uv)
    {
        return GATHER_TEXTURE2D(tex, samplerstate, uv);
    }
};

struct UnityTexture2DArray
{
    Texture2DArray tex;
    SamplerState samplerstate;

    float4 Sample(float3 uvw)
    {
        return SAMPLE_TEXTURE2D_ARRAY(tex, samplerstate, uvw.xy, uvw.z);
    }

    float4 SampleLevel(float3 uvw, float lod)
    {
        return SAMPLE_TEXTURE2D_ARRAY_LOD(tex, samplerstate, uvw.xy, uvw.z, lod);
    }

    float4 Load(int4 location)
    {
        return tex.Load(location);
    }
};

struct UnityTexture3D
{
    Texture3D tex;
    SamplerState samplerstate;

    float4 Sample(float3 uvw)
    {
        return SAMPLE_TEXTURE3D(tex, samplerstate, uvw);
    }

    float4 SampleLevel(float3 uvw, float lod)
    {
        return SAMPLE_TEXTURE3D_LOD(tex, samplerstate, uvw, lod);
    }

    float4 Load(int4 location)
    {
        return tex.Load(location);
    }
};

struct UnityTextureCube
{
    TextureCube tex;
    SamplerState samplerstate;
    float4 hdrDecode;

    float4 Sample(float3 dir)
    {
        return SAMPLE_TEXTURECUBE(tex, samplerstate, dir);
    }

    float4 SampleLevel(float3 dir, float lod)
    {
        return SAMPLE_TEXTURECUBE_LOD(tex, samplerstate, dir, lod);
    }

    float4 SampleBias(float3 dir, float bias)
    {
        return SAMPLE_TEXTURECUBE_BIAS(tex, samplerstate, dir, bias);
    }
};

UnityTexture2D UnityBuildTexture2DStructInternal(Texture2D tex, SamplerState samplerstate, float4 texelSize, float4 scaleTranslate, float4 hdrDecode)
{
    UnityTexture2D result;
    result.tex = tex;
    result.samplerstate = samplerstate;
    result.texelSize = texelSize;
    result.scaleTranslate = scaleTranslate;
    result.hdrDecode = hdrDecode;
    return result;
}

UnityTexture2D UnityBuildTexture2DStructInternal(Texture2D tex, SamplerState samplerstate, float4 texelSize, float4 scaleTranslate)
{
    return UnityBuildTexture2DStructInternal(tex, samplerstate, texelSize, scaleTranslate, float4(1.0, 1.0, 0.0, 0.0));
}

UnityTexture2D UnityBuildTexture2DStructInternal(Texture2D tex, SamplerState samplerstate, float4 texelSize)
{
    return UnityBuildTexture2DStructInternal(tex, samplerstate, texelSize, float4(1.0, 1.0, 0.0, 0.0), float4(1.0, 1.0, 0.0, 0.0));
}

UnityTexture2D UnityBuildTexture2DStructInternal(Texture2D tex, SamplerState samplerstate)
{
    return UnityBuildTexture2DStructInternal(tex, samplerstate, float4(1.0, 1.0, 1.0, 1.0), float4(1.0, 1.0, 0.0, 0.0), float4(1.0, 1.0, 0.0, 0.0));
}

UnityTexture2D UnityBuildTexture2DStructNoScaleInternal(Texture2D tex, SamplerState samplerstate, float4 texelSize)
{
    return UnityBuildTexture2DStructInternal(tex, samplerstate, texelSize, float4(1.0, 1.0, 0.0, 0.0), float4(1.0, 1.0, 0.0, 0.0));
}

UnityTexture2D UnityBuildTexture2DStructNoScaleInternal(Texture2D tex, SamplerState samplerstate)
{
    return UnityBuildTexture2DStructInternal(tex, samplerstate, float4(1.0, 1.0, 1.0, 1.0), float4(1.0, 1.0, 0.0, 0.0), float4(1.0, 1.0, 0.0, 0.0));
}

UnityTexture2DArray UnityBuildTexture2DArrayStructInternal(Texture2DArray tex, SamplerState samplerstate)
{
    UnityTexture2DArray result;
    result.tex = tex;
    result.samplerstate = samplerstate;
    return result;
}

UnityTexture3D UnityBuildTexture3DStructInternal(Texture3D tex, SamplerState samplerstate)
{
    UnityTexture3D result;
    result.tex = tex;
    result.samplerstate = samplerstate;
    return result;
}

UnityTextureCube UnityBuildTextureCubeStructInternal(TextureCube tex, SamplerState samplerstate, float4 hdrDecode)
{
    UnityTextureCube result;
    result.tex = tex;
    result.samplerstate = samplerstate;
    result.hdrDecode = hdrDecode;
    return result;
}

UnityTextureCube UnityBuildTextureCubeStructInternal(TextureCube tex, SamplerState samplerstate)
{
    return UnityBuildTextureCubeStructInternal(tex, samplerstate, float4(1.0, 1.0, 0.0, 0.0));
}

#define UnityBuildTexture2DStruct(tex)         UnityBuildTexture2DStructInternal(tex, sampler##tex, tex##_TexelSize, tex##_ST)
#define UnityBuildTexture2DStructNoScale(tex)  UnityBuildTexture2DStructNoScaleInternal(tex, sampler##tex, tex##_TexelSize)
#define UnityBuildTexture2DArrayStruct(tex)    UnityBuildTexture2DArrayStructInternal(tex, sampler##tex)
#define UnityBuildTexture3DStruct(tex)         UnityBuildTexture3DStructInternal(tex, sampler##tex)
#define UnityBuildTextureCubeStruct(tex)       UnityBuildTextureCubeStructInternal(tex, sampler##tex, tex##_HDR)

#endif
