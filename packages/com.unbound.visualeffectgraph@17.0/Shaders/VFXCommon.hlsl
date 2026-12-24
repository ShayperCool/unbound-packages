#ifndef UNBOUND_VFX_COMMON_HLSL
#define UNBOUND_VFX_COMMON_HLSL

#define VFX_EPSILON 1e-5f
#define VFX_PI 3.14159265359f
#define VFX_TWO_PI 6.28318530718f
#define VFX_HALF_PI 1.57079632679f
#define VFX_DEG2RAD (VFX_PI / 180.0f)
#define VFX_RAD2DEG (180.0f / VFX_PI)

#if !defined(UNITY_COMMON_INCLUDED) && !defined(UNBOUND_URP_IDENTITY4X4_DEFINED) && !(defined(UNBOUND_CORE_COMMON_INCLUDED) && defined(SHADER_STAGE_COMPUTE))
#define UNBOUND_URP_IDENTITY4X4_DEFINED
static const float4x4 k_identity4x4 = float4x4(
    1.0, 0.0, 0.0, 0.0,
    0.0, 1.0, 0.0, 0.0,
    0.0, 0.0, 1.0, 0.0,
    0.0, 0.0, 0.0, 1.0
);
#endif

// Texture / sampler bundles for VFX helpers
struct VFXSampler2D
{
    Texture2D t;
    SamplerState s;
};

struct VFXSampler3D
{
    Texture3D t;
    SamplerState s;
};

struct VFXSampler2DArray
{
    Texture2DArray t;
    SamplerState s;
};

struct VFXSamplerCube
{
    TextureCube t;
    SamplerState s;
};

struct VFXSamplerCubeArray
{
    TextureCubeArray t;
    SamplerState s;
};

#define VFX_DECLARE_TEXTURE(type, name) Texture##type name; SamplerState sampler##name
#define VFX_GET_SAMPLER(type, name) GetVFXSampler(name, sampler##name)

VFXSampler2D GetVFXSampler(Texture2D t, SamplerState s) { VFXSampler2D r; r.t = t; r.s = s; return r; }
VFXSampler3D GetVFXSampler(Texture3D t, SamplerState s) { VFXSampler3D r; r.t = t; r.s = s; return r; }
VFXSampler2DArray GetVFXSampler(Texture2DArray t, SamplerState s) { VFXSampler2DArray r; r.t = t; r.s = s; return r; }
VFXSamplerCube GetVFXSampler(TextureCube t, SamplerState s) { VFXSamplerCube r; r.t = t; r.s = s; return r; }
VFXSamplerCubeArray GetVFXSampler(TextureCubeArray t, SamplerState s) { VFXSamplerCubeArray r; r.t = t; r.s = s; return r; }

float4 SampleTexture(VFXSampler2D tex, float2 uv, float lod = 0.0f) { return tex.t.SampleLevel(tex.s, uv, lod); }
float4 SampleTexture(VFXSampler3D tex, float3 uvw, float lod = 0.0f) { return tex.t.SampleLevel(tex.s, uvw, lod); }
float4 SampleTexture(VFXSampler2DArray tex, float3 uvw, float lod = 0.0f) { return tex.t.SampleLevel(tex.s, uvw, lod); }
float4 SampleTexture(VFXSamplerCube tex, float3 dir, float lod = 0.0f) { return tex.t.SampleLevel(tex.s, dir, lod); }
float4 SampleTexture2D(VFXSampler2D tex, float2 uv, float lod = 0.0f) { return tex.t.SampleLevel(tex.s, uv, lod); }
float4 SampleTexture3D(VFXSampler3D tex, float3 uvw, float lod = 0.0f) { return tex.t.SampleLevel(tex.s, uvw, lod); }
float4 SampleTexture2DArray(VFXSampler2DArray tex, float3 uvw, float lod = 0.0f) { return tex.t.SampleLevel(tex.s, uvw, lod); }

// Deterministic Wang hash + XorShift PRNG matching standard GPU particle hashing
uint VFXWangHash(uint seed)
{
    seed = (seed ^ 61u) ^ (seed >> 16u);
    seed *= 9u;
    seed = seed ^ (seed >> 4u);
    seed *= 0x27d4eb2du;
    seed = seed ^ (seed >> 15u);
    return seed;
}

uint VFXFixedRandHash(uint hash)
{
    hash = ((hash >> 16u) ^ hash) * 0x45d9f3bu;
    hash = ((hash >> 16u) ^ hash) * 0x45d9f3bu;
    hash = (hash >> 16u) ^ hash;
    return hash;
}

float FixedRand(uint seed)
{
    return asfloat((VFXFixedRandHash(seed) >> 9u) | 0x3f800000u) - 1.0f;
}

float FixedRandHash(uint seed)
{
    return FixedRand(seed);
}

// Standard 32-bit LCG/XOR-shift PRNG
uint VFXRandStep(inout uint seed)
{
    seed ^= 0x9e3779b9u;
    seed = (seed ^ 61u) ^ (seed >> 16u);
    seed *= 9u;
    seed = seed ^ (seed >> 4u);
    seed *= 0x27d4eb2du;
    seed = seed ^ (seed >> 15u);
    return seed;
}

float Rand(inout uint seed)
{
    return asfloat((VFXRandStep(seed) >> 9u) | 0x3f800000u) - 1.0f;
}

#define RAND Rand(seed)
#define RAND2 float2(RAND, RAND)
#define RAND3 float3(RAND, RAND, RAND)
#define RAND4 float4(RAND, RAND, RAND, RAND)

// Rotation & transform matrix helpers (Unity ZXY Euler order)
float3x3 GetEulerMatrix(float3 anglesDeg)
{
    float3 rad = anglesDeg * VFX_DEG2RAD;
    float sx, cx, sy, cy, sz, cz;
    sincos(rad.x, sx, cx);
    sincos(rad.y, sy, cy);
    sincos(rad.z, sz, cz);

    // Unity Euler order: R = Ry * Rx * Rz
    return float3x3(
        cy * cz + sy * sx * sz,  -cy * sz + sy * sx * cz,  sy * cx,
        cx * sz,                  cx * cz,                 -sx,
        -sy * cz + cy * sx * sz,  sy * sz + cy * sx * cz,  cy * cx
    );
}

float4x4 GetScaleMatrix(float3 scale)
{
    return float4x4(
        scale.x, 0.0f,    0.0f,    0.0f,
        0.0f,    scale.y, 0.0f,    0.0f,
        0.0f,    0.0f,    scale.z, 0.0f,
        0.0f,    0.0f,    0.0f,    1.0f
    );
}

float4x4 GetElementToVFXMatrix(float3 axisX, float3 axisY, float3 axisZ, float3 anglesDeg, float3 pivot, float3 size, float3 position)
{
    float3x3 rot = GetEulerMatrix(anglesDeg);
    float3x3 basis = float3x3(
        axisX.x, axisY.x, axisZ.x,
        axisX.y, axisY.y, axisZ.y,
        axisX.z, axisY.z, axisZ.z
    );
    float3x3 m = mul(basis, rot);
    float3 col0 = float3(m[0][0], m[1][0], m[2][0]) * size.x;
    float3 col1 = float3(m[0][1], m[1][1], m[2][1]) * size.y;
    float3 col2 = float3(m[0][2], m[1][2], m[2][2]) * size.z;
    float3 trans = position - (col0 * pivot.x + col1 * pivot.y + col2 * pivot.z);
    return float4x4(
        col0.x, col1.x, col2.x, trans.x,
        col0.y, col1.y, col2.y, trans.y,
        col0.z, col1.z, col2.z, trans.z,
        0.0f,   0.0f,   0.0f,   1.0f
    );
}

float4x4 GetVFXToElementMatrix(float3 axisX, float3 axisY, float3 axisZ, float3 anglesDeg, float3 pivot, float3 size, float3 position)
{
    float3x3 rot = GetEulerMatrix(anglesDeg);
    float3x3 basis = float3x3(
        axisX.x, axisY.x, axisZ.x,
        axisX.y, axisY.y, axisZ.y,
        axisX.z, axisY.z, axisZ.z
    );
    float3x3 m = transpose(mul(basis, rot));
    float3 invSize = rcp(max(abs(size), float3(VFX_EPSILON, VFX_EPSILON, VFX_EPSILON))) * sign(size + VFX_EPSILON);
    float3 row0 = m[0] * invSize.x;
    float3 row1 = m[1] * invSize.y;
    float3 row2 = m[2] * invSize.z;
    float3 trans = float3(-dot(row0, position), -dot(row1, position), -dot(row2, position)) + pivot;
    return float4x4(
        row0.x, row0.y, row0.z, trans.x,
        row1.x, row1.y, row1.z, trans.y,
        row2.x, row2.y, row2.z, trans.z,
        0.0f,   0.0f,   0.0f,   1.0f
    );
}

// Space conversion helpers (VFX_LOCAL_SPACE vs VFX_WORLD_SPACE)
float3 TransformPositionVFXToWorld(float3 pos)
{
#if defined(VFX_LOCAL_SPACE)
    return mul(VFXGetObjectToWorldMatrix(), float4(pos, 1.0f)).xyz;
#else
    return pos;
#endif
}

float3 TransformDirectionVFXToWorld(float3 dir)
{
#if defined(VFX_LOCAL_SPACE)
    return mul((float3x3)VFXGetObjectToWorldMatrix(), dir);
#else
    return dir;
#endif
}

float3 TransformPositionWorldToVFX(float3 pos)
{
#if defined(VFX_LOCAL_SPACE)
    return mul(VFXGetWorldToObjectMatrix(), float4(pos, 1.0f)).xyz;
#else
    return pos;
#endif
}

float3 TransformDirectionWorldToVFX(float3 dir)
{
#if defined(VFX_LOCAL_SPACE)
    return mul((float3x3)VFXGetWorldToObjectMatrix(), dir);
#else
    return dir;
#endif
}

// Baked Curve & Gradient Sampling matching VFXBakedTexture.cs layout
// Curve params float4: x = packed half2(1/range, -start/range), y = scale, z = rowV, w = asfloat(channel | clampFlags)
float SampleCurve(Texture2D bakedTex, SamplerState bakedSamp, float4 curveParams, float t)
{
    uint packed = asuint(curveParams.x);
    float invRange = f16tof32(packed & 0xFFFFu);
    float negStartOverRange = f16tof32(packed >> 16u);
    float u = t * invRange + negStartOverRange;

    uint flags = asuint(curveParams.w);
    uint channel = flags & 3u;
    bool clampAfter = (flags & 4u) != 0u;
    bool clampBefore = (flags & 8u) != 0u;

    if (clampBefore && u < 0.0f) u = 0.0f;
    if (clampAfter && u > 1.0f) u = 1.0f;

    if (clampBefore || clampAfter)
        u = u * (127.0f / 128.0f) + (0.5f / 128.0f);

    float4 s = bakedTex.SampleLevel(bakedSamp, float2(u, curveParams.z), 0.0f);
    float val = channel == 0u ? s.r : (channel == 1u ? s.g : (channel == 2u ? s.b : s.a));
    return val * curveParams.y;
}

// Gradient params float3: x = rowV, y = isFixed (0 or 1), z = scale
float4 SampleGradient(Texture2D bakedTex, SamplerState bakedSamp, float3 gradParams, float t)
{
    float u = saturate(t);
    if (gradParams.y > 0.5f)
        u = (floor(u * 127.0f) + 0.5f) / 128.0f;
    else
        u = u * (127.0f / 128.0f) + (0.5f / 128.0f);

    float4 c = bakedTex.SampleLevel(bakedSamp, float2(u, gradParams.x), 0.0f);
    c.rgb *= gradParams.z;
    return c;
}

// Color conversions
float3 VFXHSVToRGB(float3 hsv)
{
    float4 K = float4(1.0f, 2.0f / 3.0f, 1.0f / 3.0f, 3.0f);
    float3 p = abs(frac(hsv.xxx + K.xyz) * 6.0f - K.www);
    return hsv.z * lerp(K.xxx, saturate(p - K.xxx), hsv.y);
}

float3 VFXRGBToHSV(float3 rgb)
{
    float4 K = float4(0.0f, -1.0f / 3.0f, 2.0f / 3.0f, -1.0f);
    float4 p = lerp(float4(rgb.bg, K.wz), float4(rgb.gb, K.xy), step(rgb.b, rgb.g));
    float4 q = lerp(float4(p.xyw, rgb.r), float4(rgb.r, p.yzx), step(p.x, rgb.r));
    float d = q.x - min(q.w, q.y);
    float e = 1.0e-10f;
    return float3(abs(q.z + (q.w - q.y) / (6.0f * d + e)), d / (q.x + e), q.x);
}

#endif // UNBOUND_VFX_COMMON_HLSL
