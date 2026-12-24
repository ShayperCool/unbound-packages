// Clean-room HLSL platform texture/sampler/precision abstractions.
#ifndef UNBOUND_CORE_PLATFORM_API_INCLUDED
#define UNBOUND_CORE_PLATFORM_API_INCLUDED

#ifndef UNITY_UV_STARTS_AT_TOP
#define UNITY_UV_STARTS_AT_TOP 1
#endif
#ifndef UNITY_REVERSED_Z
#define UNITY_REVERSED_Z 1
#endif

#if UNITY_REVERSED_Z
#define UNITY_NEAR_CLIP_VALUE (1.0)
#define UNITY_RAW_FAR_CLIP_VALUE (0.0)
#else
#define UNITY_NEAR_CLIP_VALUE (-1.0)
#define UNITY_RAW_FAR_CLIP_VALUE (1.0)
#endif

#define UNITY_SPECCUBE_LOD_STEPS 6

#ifndef real
#define real float
#define real2 float2
#define real3 float3
#define real4 float4
#define real2x2 float2x2
#define real3x3 float3x3
#define real4x4 float4x4
#define REAL_EPS 1.192092896e-07
#define REAL_MIN 1.175494351e-38
#define REAL_MAX 3.402823466e+38
#endif

#define TEXTURE2D(textureName)                  Texture2D textureName
#define TEXTURE2D_FLOAT(textureName)            Texture2D textureName
#define TEXTURE2D_HALF(textureName)             Texture2D textureName
#define TEXTURE2D_SHADOW(textureName)           Texture2D textureName
#define TEXTURE2D_ARRAY(textureName)            Texture2DArray textureName
#define TEXTURE2D_ARRAY_FLOAT(textureName)      Texture2DArray textureName
#define TEXTURE2D_ARRAY_HALF(textureName)       Texture2DArray textureName
#define TEXTURE2D_ARRAY_SHADOW(textureName)     Texture2DArray textureName
#define TEXTURE3D(textureName)                  Texture3D textureName
#define TEXTURE3D_FLOAT(textureName)            Texture3D textureName
#define TEXTURE3D_HALF(textureName)             Texture3D textureName
#define TEXTURECUBE(textureName)                TextureCube textureName
#define TEXTURECUBE_FLOAT(textureName)          TextureCube textureName
#define TEXTURECUBE_HALF(textureName)           TextureCube textureName
#define TEXTURECUBE_ARRAY(textureName)          TextureCubeArray textureName
#define TEXTURE2D_INT(textureName)              Texture2D<int4> textureName
#define TEXTURE2D_UINT(textureName)             Texture2D<uint4> textureName
#define TEXTURE2D_ARRAY_INT(textureName)        Texture2DArray<int4> textureName
#define TEXTURE2D_ARRAY_UINT(textureName)       Texture2DArray<uint4> textureName
#define TEXTURE3D_INT(textureName)              Texture3D<int4> textureName
#define TEXTURE3D_UINT(textureName)             Texture3D<uint4> textureName
#define TEXTURE2D_MS(type, textureName)         Texture2DMS<type> textureName

#define RW_TEXTURE2D(type, textureName)         RWTexture2D<type> textureName
#define RW_TEXTURE2D_ARRAY(type, textureName)   RWTexture2DArray<type> textureName
#define RW_TEXTURE3D(type, textureName)         RWTexture3D<type> textureName

#define SAMPLER(samplerName)                    SamplerState samplerName
#define SAMPLER_CMP(samplerName)                SamplerComparisonState samplerName

#define TEXTURE2D_PARAM(textureName, samplerName)       Texture2D textureName, SamplerState samplerName
#define TEXTURE2D_ARGS(textureName, samplerName)        textureName, samplerName
#define TEXTURE2D_SHADOW_PARAM(textureName, samplerName) Texture2D textureName, SamplerComparisonState samplerName
#define TEXTURE2D_SHADOW_ARGS(textureName, samplerName) textureName, samplerName
#define TEXTURE2D_ARRAY_PARAM(textureName, samplerName) Texture2DArray textureName, SamplerState samplerName
#define TEXTURE2D_ARRAY_ARGS(textureName, samplerName)  textureName, samplerName
#define TEXTURE3D_PARAM(textureName, samplerName)       Texture3D textureName, SamplerState samplerName
#define TEXTURE3D_ARGS(textureName, samplerName)        textureName, samplerName
#define TEXTURECUBE_PARAM(textureName, samplerName)     TextureCube textureName, SamplerState samplerName
#define TEXTURECUBE_ARGS(textureName, samplerName)      textureName, samplerName
#define TEXTURE2D_HALF_PARAM(textureName, samplerName)  Texture2D textureName, SamplerState samplerName
#define TEXTURE2D_FLOAT_PARAM(textureName, samplerName) Texture2D textureName, SamplerState samplerName
#define TEXTURE2D_ARRAY_SHADOW_PARAM(textureName, samplerName) Texture2DArray textureName, SamplerComparisonState samplerName
#define TEXTURE2D_ARRAY_SHADOW_ARGS(textureName, samplerName)  textureName, samplerName
#define TEXTURECUBE_ARRAY_PARAM(textureName, samplerName) TextureCubeArray textureName, SamplerState samplerName
#define TEXTURECUBE_ARRAY_ARGS(textureName, samplerName)  textureName, samplerName
#define PLATFORM_TEXTURE2D_PARAM(textureName, samplerName) Texture2D textureName, SamplerState samplerName
#define PLATFORM_TEXTURE2D_ARGS(textureName, samplerName)  textureName, samplerName

#define SAMPLE_TEXTURE2D(textureName, samplerName, coord2)                      textureName.Sample(samplerName, coord2)
#define SAMPLE_TEXTURE2D_LOD(textureName, samplerName, coord2, lod)             textureName.SampleLevel(samplerName, coord2, lod)
#define PLATFORM_SAMPLE_TEXTURE2D_BIAS(textureName, samplerName, coord2, bias)           textureName.SampleBias(samplerName, coord2, bias)
#define SAMPLE_TEXTURE2D_BIAS(textureName, samplerName, coord2, bias) PLATFORM_SAMPLE_TEXTURE2D_BIAS(textureName, samplerName, coord2, bias)
#define PLATFORM_SAMPLE_TEXTURE2D_GRAD(textureName, samplerName, coord2, dpdx, dpdy)     textureName.SampleGrad(samplerName, coord2, dpdx, dpdy)
#define SAMPLE_TEXTURE2D_GRAD(textureName, samplerName, coord2, dpdx, dpdy) PLATFORM_SAMPLE_TEXTURE2D_GRAD(textureName, samplerName, coord2, dpdx, dpdy)
#define SAMPLE_TEXTURE2D_SHADOW(textureName, samplerName, coord3)               textureName.SampleCmpLevelZero(samplerName, (coord3).xy, (coord3).z)
#define LOAD_TEXTURE2D(textureName, unCoord2)                                   textureName.Load(int3(unCoord2, 0))
#define LOAD_TEXTURE2D_LOD(textureName, unCoord2, lod)                          textureName.Load(int3(unCoord2, lod))
#define GATHER_TEXTURE2D(textureName, samplerName, coord2)                      textureName.Gather(samplerName, coord2)
#define GATHER_RED_TEXTURE2D(textureName, samplerName, coord2)                  textureName.GatherRed(samplerName, coord2)
#define GATHER_GREEN_TEXTURE2D(textureName, samplerName, coord2)                textureName.GatherGreen(samplerName, coord2)
#define GATHER_BLUE_TEXTURE2D(textureName, samplerName, coord2)                 textureName.GatherBlue(samplerName, coord2)
#define GATHER_ALPHA_TEXTURE2D(textureName, samplerName, coord2)                textureName.GatherAlpha(samplerName, coord2)

#define SAMPLE_TEXTURE2D_ARRAY(textureName, samplerName, coord2, index)         textureName.Sample(samplerName, float3(coord2, index))
#define SAMPLE_TEXTURE2D_ARRAY_LOD(textureName, samplerName, coord2, index, lod) textureName.SampleLevel(samplerName, float3(coord2, index), lod)
#define LOAD_TEXTURE2D_ARRAY(textureName, unCoord2, index)                      textureName.Load(int4(unCoord2, index, 0))
#define LOAD_TEXTURE2D_ARRAY_LOD(textureName, unCoord2, index, lod)             textureName.Load(int4(unCoord2, index, lod))

#define SAMPLE_TEXTURE3D(textureName, samplerName, coord3)                      textureName.Sample(samplerName, coord3)
#define SAMPLE_TEXTURE3D_LOD(textureName, samplerName, coord3, lod)             textureName.SampleLevel(samplerName, coord3, lod)
#define LOAD_TEXTURE3D(textureName, unCoord3)                                   textureName.Load(int4(unCoord3, 0))
#define LOAD_TEXTURE3D_LOD(textureName, unCoord3, lod)                          textureName.Load(int4(unCoord3, lod))

#define SAMPLE_TEXTURECUBE(textureName, samplerName, coord3)                    textureName.Sample(samplerName, coord3)
#define SAMPLE_TEXTURECUBE_LOD(textureName, samplerName, coord3, lod)           textureName.SampleLevel(samplerName, coord3, lod)
#define PLATFORM_SAMPLE_TEXTURECUBE_BIAS(textureName, samplerName, coord3, bias)         textureName.SampleBias(samplerName, coord3, bias)
#define SAMPLE_TEXTURECUBE_BIAS(textureName, samplerName, coord3, bias) PLATFORM_SAMPLE_TEXTURECUBE_BIAS(textureName, samplerName, coord3, bias)
#define SAMPLE_TEXTURECUBE_ARRAY(textureName, samplerName, coord3, index)       textureName.Sample(samplerName, float4(coord3, index))
#define SAMPLE_TEXTURECUBE_ARRAY_LOD(textureName, samplerName, coord3, index, lod) textureName.SampleLevel(samplerName, float4(coord3, index), lod)

#define UNITY_DECLARE_TEX2D(tex) Texture2D tex; SamplerState sampler##tex
#define UNITY_SAMPLE_TEX2D(tex, coord) tex.Sample(sampler##tex, coord)
#define UNITY_SAMPLE_TEX2D_SAMPLER(tex, samplertex, coord) tex.Sample(sampler##samplertex, coord)
#define UNITY_DECLARE_TEX2D_NOSAMPLER(tex) Texture2D tex
#define UNITY_DECLARE_TEX2DARRAY(tex) Texture2DArray tex; SamplerState sampler##tex
#define UNITY_DECLARE_TEXCUBE(tex) TextureCube tex; SamplerState sampler##tex
#define UNITY_DECLARE_TEX3D(tex) Texture3D tex; SamplerState sampler##tex
#define UNITY_PROJ_COORD(a) a


#ifndef VERTEXID_SEMANTIC
#define VERTEXID_SEMANTIC SV_VertexID
#endif
#ifndef INSTANCEID_SEMANTIC
#define INSTANCEID_SEMANTIC SV_InstanceID
#endif
#ifndef VPOS_SEMANTIC
#define VPOS_SEMANTIC SV_Position
#endif
#ifndef BARYCENTRIC_COORD_TYPE
#define BARYCENTRIC_COORD_TYPE float3
#endif
#ifndef BARYCENTRIC_SEMANTIC
#define BARYCENTRIC_SEMANTIC SV_Barycentrics
#endif
#ifndef RENDERTARGET_ARRAY_INDEX_SEMANTIC
#define RENDERTARGET_ARRAY_INDEX_SEMANTIC SV_RenderTargetArrayIndex
#endif
#define TEXTURE2D_HALF_ARGS(textureName, samplerName)   textureName, samplerName
#define TEXTURE2D_FLOAT_ARGS(textureName, samplerName)  textureName, samplerName
#define SAMPLER_PARAM(samplerName)                      SamplerState samplerName
#define SAMPLER_ARGS(samplerName)                       samplerName
#define UNITY_ARGS_TEX2D(tex)                           Texture2D tex, SamplerState sampler##tex
#define UNITY_PASS_TEX2D(tex)                           tex, sampler##tex
#define UNITY_PASS_TEX2D_SAMPLER(tex, samplertex)       tex, sampler##samplertex
#define UNITY_ARGS_TEX2D_NOSAMPLER(tex)                 Texture2D tex
#define UNITY_PASS_TEX2D_NOSAMPLER(tex)                 tex
#define GLOBAL_CBUFFER_START(name, reg)                 cbuffer name {
#define GLOBAL_CBUFFER_END                              }


#ifndef FRAMEBUFFER_INPUT_FLOAT
#define FRAMEBUFFER_INPUT_FLOAT(idx)                    TEXTURE2D_FLOAT(_UnityFBInput##idx); float4 _UnityFBInput##idx##_TexelSize
#define FRAMEBUFFER_INPUT_HALF(idx)                     TEXTURE2D_HALF(_UnityFBInput##idx); float4 _UnityFBInput##idx##_TexelSize
#define FRAMEBUFFER_INPUT_INT(idx)                      TEXTURE2D_INT(_UnityFBInput##idx); float4 _UnityFBInput##idx##_TexelSize
#define FRAMEBUFFER_INPUT_UINT(idx)                     TEXTURE2D_UINT(_UnityFBInput##idx); float4 _UnityFBInput##idx##_TexelSize
#define LOAD_FRAMEBUFFER_INPUT(idx, v2fvertexname)      _UnityFBInput##idx.Load(uint3(v2fvertexname.xy, 0))
#define FRAMEBUFFER_INPUT_FLOAT_MS(idx)                 Texture2DMS<float4> _UnityFBInput##idx; float4 _UnityFBInput##idx##_TexelSize
#define FRAMEBUFFER_INPUT_HALF_MS(idx)                  Texture2DMS<float4> _UnityFBInput##idx; float4 _UnityFBInput##idx##_TexelSize
#define FRAMEBUFFER_INPUT_INT_MS(idx)                   Texture2DMS<int4> _UnityFBInput##idx; float4 _UnityFBInput##idx##_TexelSize
#define FRAMEBUFFER_INPUT_UINT_MS(idx)                  Texture2DMS<uint4> _UnityFBInput##idx; float4 _UnityFBInput##idx##_TexelSize
#define LOAD_FRAMEBUFFER_INPUT_MS(idx, sampleIdx, v2f)  _UnityFBInput##idx.Load(uint2(v2f.xy), sampleIdx)
#define FRAMEBUFFER_INPUT_X_FLOAT(idx)                  FRAMEBUFFER_INPUT_FLOAT(idx)
#define FRAMEBUFFER_INPUT_X_HALF(idx)                   FRAMEBUFFER_INPUT_HALF(idx)
#define FRAMEBUFFER_INPUT_X_INT(idx)                    FRAMEBUFFER_INPUT_INT(idx)
#define FRAMEBUFFER_INPUT_X_UINT(idx)                   FRAMEBUFFER_INPUT_UINT(idx)
#define LOAD_FRAMEBUFFER_INPUT_X(idx, v2fvertexname)    LOAD_FRAMEBUFFER_INPUT(idx, v2fvertexname)
#define LOAD_FRAMEBUFFER_X_INPUT(idx, v2fvertexname)    LOAD_FRAMEBUFFER_INPUT(idx, v2fvertexname)
#define FRAMEBUFFER_INPUT_X_FLOAT_MS(idx)               FRAMEBUFFER_INPUT_FLOAT_MS(idx)
#define FRAMEBUFFER_INPUT_X_HALF_MS(idx)                FRAMEBUFFER_INPUT_HALF_MS(idx)
#define FRAMEBUFFER_INPUT_X_INT_MS(idx)                 FRAMEBUFFER_INPUT_INT_MS(idx)
#define FRAMEBUFFER_INPUT_X_UINT_MS(idx)                FRAMEBUFFER_INPUT_UINT_MS(idx)
#define LOAD_FRAMEBUFFER_INPUT_X_MS(idx, sampleIdx, v2f) LOAD_FRAMEBUFFER_INPUT_MS(idx, sampleIdx, v2f)
#define UNITY_DECLARE_FRAMEBUFFER_INPUT_FLOAT(idx)      FRAMEBUFFER_INPUT_FLOAT(idx)
#define UNITY_DECLARE_FRAMEBUFFER_INPUT_HALF(idx)       FRAMEBUFFER_INPUT_HALF(idx)
#define UNITY_DECLARE_FRAMEBUFFER_INPUT_INT(idx)        FRAMEBUFFER_INPUT_INT(idx)
#define UNITY_DECLARE_FRAMEBUFFER_INPUT_UINT(idx)       FRAMEBUFFER_INPUT_UINT(idx)
#define UNITY_READ_FRAMEBUFFER_INPUT(idx, v2f)          LOAD_FRAMEBUFFER_INPUT(idx, v2f)
#endif


#ifndef TEXTURE2D_ARRAY_HALF_PARAM
#define TEXTURE2D_ARRAY_HALF_PARAM(textureName, samplerName)  Texture2DArray textureName, SamplerState samplerName
#define TEXTURE2D_ARRAY_HALF_ARGS(textureName, samplerName)   textureName, samplerName
#define TEXTURE2D_ARRAY_FLOAT_PARAM(textureName, samplerName) Texture2DArray textureName, SamplerState samplerName
#define TEXTURE2D_ARRAY_FLOAT_ARGS(textureName, samplerName)  textureName, samplerName
#define TEXTURECUBE_HALF_PARAM(textureName, samplerName)      TextureCube textureName, SamplerState samplerName
#define TEXTURECUBE_HALF_ARGS(textureName, samplerName)       textureName, samplerName
#define TEXTURECUBE_FLOAT_PARAM(textureName, samplerName)     TextureCube textureName, SamplerState samplerName
#define TEXTURECUBE_FLOAT_ARGS(textureName, samplerName)      textureName, samplerName
#define TEXTURE3D_HALF_PARAM(textureName, samplerName)        Texture3D textureName, SamplerState samplerName
#define TEXTURE3D_HALF_ARGS(textureName, samplerName)         textureName, samplerName
#define TEXTURE3D_FLOAT_PARAM(textureName, samplerName)       Texture3D textureName, SamplerState samplerName
#define TEXTURE3D_FLOAT_ARGS(textureName, samplerName)        textureName, samplerName
#define TEXTURE2D_INT_PARAM(textureName)                      Texture2D<int4> textureName
#define TEXTURE2D_INT_ARGS(textureName)                       textureName
#define TEXTURE2D_UINT_PARAM(textureName)                     Texture2D<uint4> textureName
#define TEXTURE2D_UINT_ARGS(textureName)                      textureName
#define TEXTURE2D_MS_PARAM(type, textureName)                 Texture2DMS<type> textureName
#define TEXTURE2D_MS_ARGS(textureName)                        textureName
#define SAMPLER_CMP_PARAM(samplerName)                        SamplerComparisonState samplerName
#define SAMPLER_CMP_ARGS(samplerName)                         samplerName
#define TYPED_TEXTURE2D(type, textureName)                    Texture2D<type> textureName
#define TYPED_TEXTURE2D_ARRAY(type, textureName)              Texture2DArray<type> textureName
#define TYPED_TEXTURE3D(type, textureName)                    Texture3D<type> textureName
#define UNITY_DECLARE_TEX2D_HALF(tex)                         Texture2D tex; SamplerState sampler##tex
#define UNITY_DECLARE_TEX2D_FLOAT(tex)                        Texture2D tex; SamplerState sampler##tex
#define UNITY_DECLARE_TEX2D_NOSAMPLER_HALF(tex)               Texture2D tex
#define UNITY_DECLARE_TEX2D_NOSAMPLER_FLOAT(tex)              Texture2D tex
#define UNITY_ARGS_TEX2D_HALF(tex)                            Texture2D tex, SamplerState sampler##tex
#define UNITY_ARGS_TEX2D_FLOAT(tex)                           Texture2D tex, SamplerState sampler##tex
#define UNITY_PASS_TEX2D_HALF(tex)                            tex, sampler##tex
#define UNITY_PASS_TEX2D_FLOAT(tex)                           tex, sampler##tex
#define UNITY_DECLARE_TEX2DARRAY_NOSAMPLER(tex)               Texture2DArray tex
#define UNITY_ARGS_TEX2DARRAY(tex)                            Texture2DArray tex, SamplerState sampler##tex
#define UNITY_PASS_TEX2DARRAY(tex)                            tex, sampler##tex
#define UNITY_DECLARE_TEXCUBE_NOSAMPLER(tex)                  TextureCube tex
#define UNITY_ARGS_TEXCUBE(tex)                               TextureCube tex, SamplerState sampler##tex
#define UNITY_PASS_TEXCUBE(tex)                               tex, sampler##tex
#define UNITY_DECLARE_TEX3D_NOSAMPLER(tex)                    Texture3D tex
#define UNITY_ARGS_TEX3D(tex)                                 Texture3D tex, SamplerState sampler##tex
#define UNITY_PASS_TEX3D(tex)                                 tex, sampler##tex
#define PRIMITIVEID_SEMANTIC                                  SV_PrimitiveID
#define SAMPLE_INDEX_SEMANTIC                                 SV_SampleIndex
#define COVERAGE_SEMANTIC                                     SV_Coverage
#define DEPTH_SEMANTIC                                        SV_Depth
#define DEPTH_LESS_EQUAL_SEMANTIC                             SV_DepthLessEqual
#define DEPTH_GREATER_EQUAL_SEMANTIC                          SV_DepthGreaterEqual
#endif

#endif
