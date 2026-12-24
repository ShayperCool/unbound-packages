// Clean-room fullscreen triangle & quad blit helpers for Runtime/Utilities/Blit.hlsl.
#ifndef UNBOUND_CORE_BLIT_INCLUDED
#define UNBOUND_CORE_BLIT_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DynamicScaling.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/UnityInstancing.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/TextureXR.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"

TEXTURE2D_X(_BlitTexture);
TEXTURECUBE(_BlitCubeTexture);

float4 _BlitTexture_TexelSize;
float4 _BlitScaleBias;
float4 _BlitScaleBiasRt;
float _BlitMipLevel;
float2 _BlitTextureSize;
uint _BlitPaddingSize;
float4 _BlitDecodeInstructions;

struct Attributes
{
    uint vertexID : SV_VertexID;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 texcoord : TEXCOORD0;
    UNITY_VERTEX_OUTPUT_STEREO
};

struct AttributesMesh
{
    float3 positionOS : POSITION;
    float2 texcoord : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

float2 GetBlitTexCoord(uint vertexID)
{
    float2 uv = GetFullScreenTriangleTexCoord(vertexID);
    float2 scale = (_BlitScaleBias.x == 0.0 && _BlitScaleBias.y == 0.0) ? float2(1.0, 1.0) : _BlitScaleBias.xy;
    return uv * scale + _BlitScaleBias.zw;
}

Varyings Vert(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
    output.texcoord = GetBlitTexCoord(input.vertexID);
    return output;
}

Varyings VertQuad(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    float4 pos = GetQuadVertexPosition(input.vertexID);
    float2 rtScale = (_BlitScaleBiasRt.x == 0.0 && _BlitScaleBiasRt.y == 0.0) ? float2(1.0, 1.0) : _BlitScaleBiasRt.xy;
    pos.xy = pos.xy * rtScale + _BlitScaleBiasRt.zw;
    pos.xy = pos.xy * 2.0 - 1.0;
#if UNITY_UV_STARTS_AT_TOP
    pos.y = -pos.y;
#endif
    output.positionCS = pos;

    float2 uv = GetQuadTexCoord(input.vertexID);
    float2 texScale = (_BlitScaleBias.x == 0.0 && _BlitScaleBias.y == 0.0) ? float2(1.0, 1.0) : _BlitScaleBias.xy;
    output.texcoord = uv * texScale + _BlitScaleBias.zw;
    return output;
}

Varyings VertMesh(AttributesMesh input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionCS = float4(input.positionOS.xy * 2.0 - 1.0, UNITY_NEAR_CLIP_VALUE, 1.0);
    float2 scale = (_BlitScaleBias.x == 0.0 && _BlitScaleBias.y == 0.0) ? float2(1.0, 1.0) : _BlitScaleBias.xy;
    output.texcoord = input.texcoord * scale + _BlitScaleBias.zw;
    return output;
}

Varyings VertFullScreenMesh(AttributesMesh input) { return VertMesh(input); }
Varyings VertProcedural(Attributes input) { return VertQuad(input); }
Varyings VertQuadPadding(Attributes input) { return VertQuad(input); }
Varyings VertOctahedral(Attributes input) { return VertQuad(input); }

float4 BlitDecodeHDR(float4 col)
{
#if defined(BLIT_DECODE_HDR)
    col.rgb = DecodeHDREnvironment(col, _BlitDecodeInstructions);
#else
    if (_BlitDecodeInstructions.x > 0.0)
        col.rgb = DecodeHDREnvironment(col, _BlitDecodeInstructions);
#endif
    return col;
}

float3 UnpackOctahedralQuad(float2 oct)
{
    float2 f = oct * 2.0 - 1.0;
    float3 n = float3(f.x, f.y, 1.0 - abs(f.x) - abs(f.y));
    float t = saturate(-n.z);
    n.x += (n.x >= 0.0) ? -t : t;
    n.y += (n.y >= 0.0) ? -t : t;
    return normalize(n);
}

float2 ComputePaddedTexCoord(float2 uv)
{
    if (_BlitPaddingSize > 0u && _BlitTextureSize.x > 0.0 && _BlitTextureSize.y > 0.0)
    {
        float p = (float)_BlitPaddingSize;
        float2 pad = float2(p, p) / _BlitTextureSize;
        return (uv - pad) / max(float2(1.0, 1.0) - 2.0 * pad, float2(1e-5, 1e-5));
    }
    return uv;
}

float2 WrapOctahedralUV(float2 uv)
{
    // Reflect out-of-range octahedral border texels cleanly across the [0,1] boundary
    float2 wrapped = uv;
    if (wrapped.x < 0.0) { wrapped.x = -wrapped.x; wrapped.y = 1.0 - wrapped.y; }
    else if (wrapped.x > 1.0) { wrapped.x = 2.0 - wrapped.x; wrapped.y = 1.0 - wrapped.y; }
    if (wrapped.y < 0.0) { wrapped.y = -wrapped.y; wrapped.x = 1.0 - wrapped.x; }
    else if (wrapped.y > 1.0) { wrapped.y = 2.0 - wrapped.y; wrapped.x = 1.0 - wrapped.x; }
    return saturate(wrapped);
}

// The padding argument counts both borders together. Keep the center of
// the unpadded projection fixed and reflect taps across octahedral seams.
float3 CorePaddedCubeDirection(float2 uv)
{
    float2 size = max(_BlitTextureSize, 1.0);
    float2 scale = (size + float(_BlitPaddingSize)) / size;
    return UnpackOctahedralQuad(WrapOctahedralUV((uv - 0.5) * scale + 0.5));
}

float4 SampleBlit(float2 uv, SamplerState s)
{
    return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, s, uv, _BlitMipLevel);
}

float4 FragBlit(Varyings input, SamplerState s)
{
    return SampleBlit(input.texcoord, s);
}

float4 FragNearest(Varyings input) : SV_Target { return SampleBlit(input.texcoord, sampler_PointClamp); }
float4 FragBilinear(Varyings input) : SV_Target { return SampleBlit(input.texcoord, sampler_LinearClamp); }
float4 FragBlitNearest(Varyings input) : SV_Target { return FragNearest(input); }
float4 FragBlitBilinear(Varyings input) : SV_Target { return FragBilinear(input); }
float4 FragNearestClamp(Varyings input) : SV_Target { return FragNearest(input); }
float4 FragBilinearClamp(Varyings input) : SV_Target { return FragBilinear(input); }
float4 FragNearestRepeat(Varyings input) : SV_Target { return SampleBlit(frac(input.texcoord), sampler_PointRepeat); }
float4 FragBilinearRepeat(Varyings input) : SV_Target { return SampleBlit(frac(input.texcoord), sampler_LinearRepeat); }

float4 FragNearestQuad(Varyings input) : SV_Target { return BlitDecodeHDR(FragNearest(input)); }
float4 FragBilinearQuad(Varyings input) : SV_Target { return BlitDecodeHDR(FragBilinear(input)); }
float4 FragQuadNearest(Varyings input) : SV_Target { return FragNearestQuad(input); }
float4 FragQuadBilinear(Varyings input) : SV_Target { return FragBilinearQuad(input); }

float4 FragNearestSingleChannel(Varyings input) : SV_Target { return FragNearest(input).rrrr; }
float4 FragBilinearSingleChannel(Varyings input) : SV_Target { return FragBilinear(input).rrrr; }
float4 FragNearestQuadSingleChannel(Varyings input) : SV_Target { return FragNearestSingleChannel(input); }
float4 FragBilinearQuadSingleChannel(Varyings input) : SV_Target { return FragBilinearSingleChannel(input); }

float4 FragNearestQuadPadding(Varyings input) : SV_Target
{
    float2 uv = saturate(ComputePaddedTexCoord(input.texcoord));
    return BlitDecodeHDR(SampleBlit(uv, sampler_PointClamp));
}

float4 FragBilinearQuadPadding(Varyings input) : SV_Target
{
    float2 uv = saturate(ComputePaddedTexCoord(input.texcoord));
    return BlitDecodeHDR(SampleBlit(uv, sampler_LinearClamp));
}

float4 FragNearestQuadPaddingRepeat(Varyings input) : SV_Target
{
    float2 uv = frac(ComputePaddedTexCoord(input.texcoord));
    return BlitDecodeHDR(SampleBlit(uv, sampler_PointRepeat));
}

float4 FragBilinearQuadPaddingRepeat(Varyings input) : SV_Target
{
    float2 uv = frac(ComputePaddedTexCoord(input.texcoord));
    return BlitDecodeHDR(SampleBlit(uv, sampler_LinearRepeat));
}

float4 FragOctahedralNearest(Varyings input) : SV_Target
{
    float2 uv = WrapOctahedralUV(ComputePaddedTexCoord(input.texcoord));
    return BlitDecodeHDR(SampleBlit(uv, sampler_PointClamp));
}

float4 FragOctahedralBilinear(Varyings input) : SV_Target
{
    float2 uv = WrapOctahedralUV(ComputePaddedTexCoord(input.texcoord));
    return BlitDecodeHDR(SampleBlit(uv, sampler_LinearClamp));
}

float4 FragOctahedral(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragNearestOctahedral(Varyings input) : SV_Target { return FragOctahedralNearest(input); }
float4 FragBilinearOctahedral(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragBilinearOctahedralClamp(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragNearestOctahedralClamp(Varyings input) : SV_Target { return FragOctahedralNearest(input); }
float4 FragBilinearOctahedralRepeat(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragNearestOctahedralRepeat(Varyings input) : SV_Target { return FragOctahedralNearest(input); }
float4 FragOctahedralClamp(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragOctahedralRepeat(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragBlitOctahedral(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragBlitBilinearOctahedral(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragBlitNearestOctahedral(Varyings input) : SV_Target { return FragOctahedralNearest(input); }
float4 FragBilinearQuadOctahedral(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragNearestQuadOctahedral(Varyings input) : SV_Target { return FragOctahedralNearest(input); }
float4 FragNearestOctahedralPadding(Varyings input) : SV_Target { return FragOctahedralNearest(input); }
float4 FragBilinearOctahedralPadding(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragNearestQuadPaddingOctahedral(Varyings input) : SV_Target { return FragOctahedralNearest(input); }
float4 FragBilinearQuadPaddingOctahedral(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragNearestOctahedralQuad(Varyings input) : SV_Target { return FragOctahedralNearest(input); }
float4 FragBilinearOctahedralQuad(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragNearestOctahedralQuadPadding(Varyings input) : SV_Target { return FragOctahedralNearest(input); }
float4 FragBilinearOctahedralQuadPadding(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragOctahedralSingleChannel(Varyings input) : SV_Target { return FragOctahedralBilinear(input).rrrr; }

float4 FragNearestCubeToOctahedral(Varyings input) : SV_Target
{
    float3 dir = CorePaddedCubeDirection(input.texcoord);
    return BlitDecodeHDR(SAMPLE_TEXTURECUBE_LOD(_BlitCubeTexture, sampler_PointClamp, dir, _BlitMipLevel));
}

float4 FragBilinearCubeToOctahedral(Varyings input) : SV_Target
{
    float3 dir = CorePaddedCubeDirection(input.texcoord);
    return BlitDecodeHDR(SAMPLE_TEXTURECUBE_LOD(_BlitCubeTexture, sampler_LinearClamp, dir, _BlitMipLevel));
}

float4 FragOctahedralProject(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestOctahedralProject(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBilinearOctahedralProject(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragOctahedralProjectNearest(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragOctahedralProjectBilinear(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestOctahedralProjectPadding(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBilinearOctahedralProjectPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragOctahedralProjectNearestPadding(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragOctahedralProjectBilinearPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragOctahedralProjectPaddingNearest(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragOctahedralProjectPaddingBilinear(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragOctahedralProjectPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestOctahedralProjectQuadPadding(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBilinearOctahedralProjectQuadPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragOctahedralProjectQuadPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragCubeToOctahedralPaddingNearest(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragCubeToOctahedralPaddingBilinear(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragBilinearCubeToOctahedralWithPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestCubeToOctahedralWithPadding(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBilinearQuadPaddingCubeToOctahedral(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestQuadPaddingCubeToOctahedral(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragOctahedralProjectLuminance(Varyings input) : SV_Target
{
    float4 c = FragBilinearCubeToOctahedral(input);
    float l = dot(c.rgb, float3(0.2126, 0.7152, 0.0722));
    return float4(l, l, l, c.a);
}
float4 FragOctahedralProjectAlpha(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input).aaaa; }
float4 FragOctahedralProjectRed(Varyings input) : SV_Target { return float4(FragBilinearCubeToOctahedral(input).rrr, 1.0); }
float4 FragOctahedralProjectAlphaOnly(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input).aaaa; }
float4 FragOctahedralProjectRedOnly(Varyings input) : SV_Target { return float4(FragBilinearCubeToOctahedral(input).rrr, 1.0); }
float4 FragOctahedralProjectSingleChannel(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input).rrrr; }
float4 FragOctahedralProjectSingleChannelAlpha(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input).aaaa; }
float4 FragOctahedralProjectSingleChannelRed(Varyings input) : SV_Target { return float4(FragBilinearCubeToOctahedral(input).rrr, 1.0); }
float4 FragOctahedralProjectA(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input).aaaa; }
float4 FragOctahedralProjectR(Varyings input) : SV_Target { return float4(FragBilinearCubeToOctahedral(input).rrr, 1.0); }
float4 FragBilinearOctahedralWrap(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragOctahedralWrap(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragBilinearWrapOctahedral(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragBilinearPaddingOctahedral(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragOctahedralBilinearPadding(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragBilinearOctahedralBorder(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragBilinearOct(Varyings input) : SV_Target { return FragOctahedralBilinear(input); }
float4 FragCubeToOct(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestCubeToOct(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBilinearCubeToOct(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }

float4 FragCubeToOctahedral(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragCubeToOctahedralPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragCubeToOctahedralNearest(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragCubeToOctahedralBilinear(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragCubeToOctahedralNearestPadding(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragCubeToOctahedralBilinearPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragBlitCubeToOctahedral(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragBlitCubeToOctahedralPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragBlitCubeToOctahedralNearest(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBlitCubeToOctahedralBilinear(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragBlitCubeToOctahedralNearestPadding(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBlitCubeToOctahedralBilinearPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragBlitCubeTo2DOctahedral(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragBlitCubeTo2DOctahedralPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestCubeTo2DOctahedral(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBilinearCubeTo2DOctahedral(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestCubeTo2DOctahedralPadding(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBilinearCubeTo2DOctahedralPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestCubeToOctahedralPadding(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBilinearCubeToOctahedralPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestCubeToOctahedralQuad(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBilinearCubeToOctahedralQuad(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestCubeToOctahedralQuadPadding(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBilinearCubeToOctahedralQuadPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestCubeToOctahedral2DQuad(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBilinearCubeToOctahedral2DQuad(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestCubeToOctahedral2DQuadPadding(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBilinearCubeToOctahedral2DQuadPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestCubeToOctahedral2DQuadWithPadding(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input); }
float4 FragBilinearCubeToOctahedral2DQuadWithPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragBlitCubeToOctahedral2DQuad(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragBlitCubeToOctahedral2DQuadPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragBlitCubeToOctahedral2DQuadWithPadding(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input); }
float4 FragNearestCubeToOctahedralSingleChannel(Varyings input) : SV_Target { return FragNearestCubeToOctahedral(input).rrrr; }
float4 FragBilinearCubeToOctahedralSingleChannel(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input).rrrr; }
float4 FragCubeToOctahedralSingleChannel(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input).rrrr; }
float4 FragBlitCubeTo2DOctahedralSingleChannel(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input).rrrr; }

float4 FragLuminance(Varyings input) : SV_Target
{
    float4 c = FragBilinear(input);
    float l = dot(c.rgb, float3(0.2126, 0.7152, 0.0722));
    return float4(l, l, l, c.a);
}
float4 FragAlpha(Varyings input) : SV_Target { return FragBilinear(input).aaaa; }
float4 FragRed(Varyings input) : SV_Target { return float4(FragBilinear(input).rrr, 1.0); }
float4 FragAlphaOnly(Varyings input) : SV_Target { return FragAlpha(input); }
float4 FragRedOnly(Varyings input) : SV_Target { return FragRed(input); }
float4 FragBilinearAlphaOnly(Varyings input) : SV_Target { return FragAlpha(input); }
float4 FragBilinearRedOnly(Varyings input) : SV_Target { return FragRed(input); }
float4 FragQuadAlpha(Varyings input) : SV_Target { return FragAlpha(input); }
float4 FragQuadRed(Varyings input) : SV_Target { return FragRed(input); }
float4 FragAlphaChannel(Varyings input) : SV_Target { return FragAlpha(input); }
float4 FragRedChannel(Varyings input) : SV_Target { return FragRed(input); }
float4 FragColorAlpha(Varyings input) : SV_Target { return FragAlpha(input); }
float4 FragColorRed(Varyings input) : SV_Target { return FragRed(input); }
float4 FragBlitAlpha(Varyings input) : SV_Target { return FragAlpha(input); }
float4 FragBlitRed(Varyings input) : SV_Target { return FragRed(input); }
float4 FragA(Varyings input) : SV_Target { return FragAlpha(input); }
float4 FragR(Varyings input) : SV_Target { return FragRed(input); }
float4 FragBilinearLuminance(Varyings input) : SV_Target { return FragLuminance(input); }
float4 FragNearestLuminance(Varyings input) : SV_Target { float4 c = FragNearest(input); float l = dot(c.rgb, float3(0.2126, 0.7152, 0.0722)); return float4(l, l, l, c.a); }
float4 FragBilinearAlpha(Varyings input) : SV_Target { return FragAlpha(input); }
float4 FragNearestAlpha(Varyings input) : SV_Target { return FragNearest(input).aaaa; }
float4 FragBilinearRed(Varyings input) : SV_Target { return FragRed(input); }
float4 FragNearestRed(Varyings input) : SV_Target { return float4(FragNearest(input).rrr, 1.0); }
float4 FragBilinearQuadLuminance(Varyings input) : SV_Target { return FragLuminance(input); }
float4 FragBilinearQuadAlpha(Varyings input) : SV_Target { return FragAlpha(input); }
float4 FragBilinearQuadRed(Varyings input) : SV_Target { return FragRed(input); }
float4 FragNearestQuadLuminance(Varyings input) : SV_Target { return FragNearestLuminance(input); }
float4 FragNearestQuadAlpha(Varyings input) : SV_Target { return FragNearestAlpha(input); }
float4 FragNearestQuadRed(Varyings input) : SV_Target { return FragNearestRed(input); }
float4 FragBilinearDebugDraw(Varyings input) : SV_Target { return FragBilinear(input); }
float4 FragNearestDebugDraw(Varyings input) : SV_Target { return FragNearest(input); }

float4 FragCubeToOctahedralLuminance(Varyings input) : SV_Target
{
    float4 c = FragBilinearCubeToOctahedral(input);
    float l = dot(c.rgb, float3(0.2126, 0.7152, 0.0722));
    return float4(l, l, l, c.a);
}
float4 FragCubeToOctahedralAlpha(Varyings input) : SV_Target { return FragBilinearCubeToOctahedral(input).aaaa; }
float4 FragCubeToOctahedralRed(Varyings input) : SV_Target { return float4(FragBilinearCubeToOctahedral(input).rrr, 1.0); }
float4 FragBlitCubeTo2DOctahedralLuminance(Varyings input) : SV_Target { return FragCubeToOctahedralLuminance(input); }
float4 FragBlitCubeTo2DOctahedralAlpha(Varyings input) : SV_Target { return FragCubeToOctahedralAlpha(input); }
float4 FragBlitCubeTo2DOctahedralRed(Varyings input) : SV_Target { return FragCubeToOctahedralRed(input); }

float4 FragBlitLinearToSRGB(Varyings input) : SV_Target
{
    float4 col = FragBilinear(input);
    return float4(LinearToSRGB(col.rgb), col.a);
}

float4 FragBlitSRGBToLinear(Varyings input) : SV_Target
{
    float4 col = FragBilinear(input);
    return float4(SRGBToLinear(col.rgb), col.a);
}

float4 FragLinearToSRGB(Varyings input) : SV_Target { return FragBlitLinearToSRGB(input); }
float4 FragSRGBToLinear(Varyings input) : SV_Target { return FragBlitSRGBToLinear(input); }

#endif
