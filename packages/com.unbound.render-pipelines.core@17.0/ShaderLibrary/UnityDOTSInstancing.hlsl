#ifndef UNBOUND_CORE_UNITY_DOTS_INSTANCING_INCLUDED
#define UNBOUND_CORE_UNITY_DOTS_INSTANCING_INCLUDED

#ifndef UNITY_SETUP_DOTS_MATERIAL_PROPERTY_CACHES
#define UNITY_SETUP_DOTS_MATERIAL_PROPERTY_CACHES()
#endif
#if defined(DOTS_INSTANCING_ON) || defined(UNITY_DOTS_INSTANCING_ENABLED)
#ifndef UNITY_DOTS_INSTANCING_ENABLED
#define UNITY_DOTS_INSTANCING_ENABLED 1
#endif

// A batch supplies byte offsets into a structure of arrays. A clear high bit
// means one shared element for a raw access, or no override for a defaulted one.
ByteAddressBuffer unity_DOTSInstanceData;
// The native visibility stream is a constant buffer of uint4 records.
// The draw slot exposed to the shader is distinct from the source instance.
cbuffer UnityInstancingDOTS_InstanceVisibility
{
    uint4 unity_DOTSVisibleInstances[4096]; // 64 KiB constant-buffer limit
}
static uint unity_InstanceID;
static uint dotsSourceIndex;
static const uint kDotsArray = 0x80000000u;

uint DotsAddress(uint metadata, uint stride)
{
    uint index = (metadata & kDotsArray) == 0u ? 0u : dotsSourceIndex;
    return (metadata & ~kDotsArray) + index * stride;
}

#define DOTS_VECTOR(type, size, load, convert) \
    type DotsRead_##type(uint m) { return convert(unity_DOTSInstanceData.load(DotsAddress(m, size))); }
DOTS_VECTOR(float,  4u, Load,  asfloat)
DOTS_VECTOR(float2, 8u, Load2, asfloat)
DOTS_VECTOR(float3, 12u, Load3, asfloat)
DOTS_VECTOR(float4, 16u, Load4, asfloat)
DOTS_VECTOR(int,  4u, Load,  asint)
DOTS_VECTOR(int2, 8u, Load2, asint)
DOTS_VECTOR(int3, 12u, Load3, asint)
DOTS_VECTOR(int4, 16u, Load4, asint)
DOTS_VECTOR(uint,  4u, Load,  asuint)
DOTS_VECTOR(uint2, 8u, Load2, asuint)
DOTS_VECTOR(uint3, 12u, Load3, asuint)
DOTS_VECTOR(uint4, 16u, Load4, asuint)
#undef DOTS_VECTOR

// BatchRendererGroup packs affine matrices column by column, omitting the
// homogeneous row. Restore the basis vectors and translation without padding.
float4x4 DotsRead_float3x4(uint metadata)
{
    uint address = DotsAddress(metadata, 48u);
    float4 a = asfloat(unity_DOTSInstanceData.Load4(address));
    float4 b = asfloat(unity_DOTSInstanceData.Load4(address + 16u));
    float4 c = asfloat(unity_DOTSInstanceData.Load4(address + 32u));
    return float4x4(a.x, a.w, b.z, c.y,
                    a.y, b.x, b.w, c.z,
                    a.z, b.y, c.x, c.w,
                    0, 0, 0, 1);
}

float4x4 DotsRead_float4x4(uint metadata)
{
    uint address = DotsAddress(metadata, 64u);
    return transpose(float4x4(asfloat(unity_DOTSInstanceData.Load4(address)),
                              asfloat(unity_DOTSInstanceData.Load4(address + 16u)),
                              asfloat(unity_DOTSInstanceData.Load4(address + 32u)),
                              asfloat(unity_DOTSInstanceData.Load4(address + 48u))));
}

#define DotsRead_half DotsRead_float
#define DotsRead_half2 DotsRead_float2
#define DotsRead_half3 DotsRead_float3
#define DotsRead_half4 DotsRead_float4
#define DOTS_TAG_float F4
#define DOTS_TAG_float2 F8
#define DOTS_TAG_float3 F12
#define DOTS_TAG_float4 F16
#define DOTS_TAG_half F4
#define DOTS_TAG_half2 F8
#define DOTS_TAG_half3 F12
#define DOTS_TAG_half4 F16
#define DOTS_TAG_float3x4 F48
#define DOTS_TAG_float4x4 F64
#define DOTS_TAG_int I4
#define DOTS_TAG_int2 I8
#define DOTS_TAG_int3 I12
#define DOTS_TAG_int4 I16
#define DOTS_TAG_uint U4
#define DOTS_TAG_uint2 U8
#define DOTS_TAG_uint3 U12
#define DOTS_TAG_uint4 U16
#define DOTS_JOIN(tag, name) unity_DOTSInstancing##tag##_Metadata##name
#define DOTS_NAME(tag, name) DOTS_JOIN(tag, name)
#define UNITY_DOTS_INSTANCED_METADATA_NAME(type, name) DOTS_NAME(DOTS_TAG_##type, name)
#define UNITY_DOTS_INSTANCING_START(name) cbuffer name {
#define UNITY_DOTS_INSTANCING_END(name) }
// Keep override policy compile-time constant. In particular a disabled
// property has no metadata word and must never read the zero page.
#define UNITY_DOTS_INSTANCED_PROP_OVERRIDE_SUPPORTED(type, name) \
    uint UNITY_DOTS_INSTANCED_METADATA_NAME(type, name); static const uint DotsPolicy##name = 1u;
#define UNITY_DOTS_INSTANCED_PROP_OVERRIDE_DISABLED(type, name) \
    static const uint UNITY_DOTS_INSTANCED_METADATA_NAME(type, name) = 0u; static const uint DotsPolicy##name = 0u;
#define UNITY_DOTS_INSTANCED_PROP_OVERRIDE_REQUIRED(type, name) \
    uint UNITY_DOTS_INSTANCED_METADATA_NAME(type, name); static const uint DotsPolicy##name = 2u;
#ifdef UNITY_DOTS_INSTANCED_PROP_OVERRIDE_DISABLED_BY_DEFAULT
#define UNITY_DOTS_INSTANCED_PROP(type, name) UNITY_DOTS_INSTANCED_PROP_OVERRIDE_DISABLED(type, name)
#else
#define UNITY_DOTS_INSTANCED_PROP(type, name) UNITY_DOTS_INSTANCED_PROP_OVERRIDE_SUPPORTED(type, name)
#endif

#define UNITY_ACCESS_DOTS_INSTANCED_PROP(type, name) \
    (DotsPolicy##name == 0u ? 0 : DotsRead_##type(UNITY_DOTS_INSTANCED_METADATA_NAME(type, name)))
#define UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_CUSTOM_DEFAULT(type, name, fallback) \
    ((DotsPolicy##name == 2u || (UNITY_DOTS_INSTANCED_METADATA_NAME(type, name) & kDotsArray) != 0u) \
        ? UNITY_ACCESS_DOTS_INSTANCED_PROP(type, name) : (fallback))
#define UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(type, name) UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_CUSTOM_DEFAULT(type, name, name)

// Pipeline shaders declare the built-in streams with their other metadata.
// Matrix expansion is deferred until those declarations are in scope.
#undef UNITY_MATRIX_M
#undef UNITY_MATRIX_I_M
#undef UNITY_PREV_MATRIX_M
#undef UNITY_PREV_MATRIX_I_M
#define UNITY_MATRIX_M UNITY_ACCESS_DOTS_INSTANCED_PROP(float3x4, unity_ObjectToWorld)
#define UNITY_MATRIX_I_M UNITY_ACCESS_DOTS_INSTANCED_PROP(float3x4, unity_WorldToObject)
#define UNITY_PREV_MATRIX_M UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_CUSTOM_DEFAULT(float3x4, unity_MatrixPreviousM, UNITY_MATRIX_M)
#define UNITY_PREV_MATRIX_I_M UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_CUSTOM_DEFAULT(float3x4, unity_MatrixPreviousMI, UNITY_MATRIX_I_M)

// Explicit direct draws can carry an index stream and per-command state.
// Without an index stream SV_InstanceID addresses the dense array directly.
uint _DotsVisibleOffset;
uint _DotsRenderingLayer;
float4 _DotsMotionParams, _DotsLightData, _DotsFade;
// Native BRG records share the X word with per-instance visibility.
// The renderer reserves the other words of the first two for draw state.
static const uint kDotsFlipWinding = 1u;
static const uint kDotsForceNoMotion = 2u;
static const uint kDotsCameraMotion = 4u;
static const uint kDotsMainLight = 16u;
static const uint kDotsLodCrossFade = 32u;

bool DotsNativeDraw()
{
    return _DotsVisibleOffset == 0u &&
        (any(unity_DOTSVisibleInstances[0].zw != 0u) || unity_DOTSVisibleInstances[1].w != 0u);
}

uint DotsVisibleIndex(uint slot)
{
    if (_DotsVisibleOffset != 0u)
        return unity_DOTSInstanceData.Load((slot + _DotsVisibleOffset) * 4u);
    if (!DotsNativeDraw()) return slot;
    uint source = unity_DOTSVisibleInstances[slot].x;
    return (unity_DOTSVisibleInstances[0].w & kDotsLodCrossFade) != 0u ? source & 0xffffffu : source;
}

float4 LoadDOTSInstancedData_RenderingLayer()
{
    uint mask = DotsNativeDraw() ? unity_DOTSVisibleInstances[0].z : _DotsRenderingLayer;
    return float4(asfloat(mask), 0, 0, 0);
}

float4 LoadDOTSInstancedData_MotionVectorsParams()
{
    if (!DotsNativeDraw()) return _DotsMotionParams;
    uint flags = unity_DOTSVisibleInstances[0].w;
    // BRG reports the same bias on raw and constant-buffer targets.
    const float depthBias = -0.001;
    return float4(0, (flags & kDotsForceNoMotion) == 0u, depthBias, (flags & kDotsCameraMotion) == 0u);
}

float4 LoadDOTSInstancedData_LightData()
{
    if (!DotsNativeDraw()) return _DotsLightData;
    return float4(0, 0, (unity_DOTSVisibleInstances[0].w & kDotsMainLight) != 0u, 0);
}

float4 LoadDOTSInstancedData_LODFade()
{
    if (!DotsNativeDraw()) return _DotsFade;
    if ((unity_DOTSVisibleInstances[0].w & kDotsLodCrossFade) == 0u) return 0;
    int fade = asint(unity_DOTSVisibleInstances[unity_InstanceID].x) >> 24;
    return float(fade) / 127.0;
}

#define LoadDOTSInstancedData_WorldTransformParams() float4(0, 0, 0, DotsNativeDraw() ? \
    ((unity_DOTSVisibleInstances[0].w & kDotsFlipWinding) != 0u ? -1.0 : 1.0) : sign(determinant((float3x3)UNITY_MATRIX_M)))

float4 unity_DOTS_SpecCube0_HDR;
float4 unity_DOTS_SpecCube1_HDR;
float4 unity_DOTS_ProbesOcclusion;
float4 LoadDOTSInstancedData_ProbesOcclusion()
{
    // The native transform-only batch has no packed SH stream. Its
    // uninitialized occlusion is zero even with a material override.
    // Explicit direct submissions use their supplied uniform instead.
    return DotsNativeDraw() ? float4(0, 0, 0, 0) : unity_DOTS_ProbesOcclusion;
}
float4 unity_DOTS_SHAr, unity_DOTS_SHAg, unity_DOTS_SHAb;
float4 unity_DOTS_SHBr, unity_DOTS_SHBg, unity_DOTS_SHBb, unity_DOTS_SHC;
void DotsAmbientProbe(out float4 sh[7])
{
    sh[0] = unity_DOTS_SHAr;
    sh[1] = unity_DOTS_SHAg;
    sh[2] = unity_DOTS_SHAb;
    sh[3] = unity_DOTS_SHBr;
    sh[4] = unity_DOTS_SHBg;
    sh[5] = unity_DOTS_SHBb;
    sh[6] = unity_DOTS_SHC;
}

#else
#define UNITY_DOTS_INSTANCING_START(name)
#define UNITY_DOTS_INSTANCING_END(name)
#define UNITY_DOTS_INSTANCED_PROP(type, name)
#define UNITY_DOTS_INSTANCED_PROP_OVERRIDE_SUPPORTED(type, name)
#define UNITY_DOTS_INSTANCED_PROP_OVERRIDE_REQUIRED(type, name)
#define UNITY_DOTS_INSTANCED_METADATA_NAME(type, name) 0u
#define UNITY_ACCESS_DOTS_INSTANCED_PROP(type, name) name
#define UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(type, name) name
#define UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_CUSTOM_DEFAULT(type, name, defaultVal) (defaultVal)

#define UNITY_DOTS_INSTANCED_PROP_OVERRIDE_DISABLED(type, name)
#endif
#endif
