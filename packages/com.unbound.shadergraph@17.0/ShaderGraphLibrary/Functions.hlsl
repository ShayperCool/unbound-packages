#ifndef UNITY_GRAPHFUNCTIONS_INCLUDED
#define UNITY_GRAPHFUNCTIONS_INCLUDED

// Clean-room Unbound Shader Graph runtime HLSL utility library.

#ifndef BUILTIN_TARGET_API
bool IsGammaSpace()
{
#ifdef UNITY_COLORSPACE_GAMMA
    return true;
#else
    return false;
#endif
}
#endif

float4 ComputeScreenPos(float4 pos, float projectionSign)
{
    float4 o = pos * 0.5f;
    o.xy = float2(o.x, o.y * projectionSign) + o.w;
    o.zw = pos.zw;
    return o;
}

struct Gradient
{
    int type;
    int colorsLength;
    int alphasLength;
    float4 colors[8];
    float2 alphas[8];
};

Gradient NewGradient(
    int type, int colorsLength, int alphasLength,
    float4 colors0, float4 colors1, float4 colors2, float4 colors3,
    float4 colors4, float4 colors5, float4 colors6, float4 colors7,
    float2 alphas0, float2 alphas1, float2 alphas2, float2 alphas3,
    float2 alphas4, float2 alphas5, float2 alphas6, float2 alphas7)
{
    Gradient g;
    g.type = type;
    g.colorsLength = colorsLength;
    g.alphasLength = alphasLength;
    g.colors[0] = colors0;
    g.colors[1] = colors1;
    g.colors[2] = colors2;
    g.colors[3] = colors3;
    g.colors[4] = colors4;
    g.colors[5] = colors5;
    g.colors[6] = colors6;
    g.colors[7] = colors7;
    g.alphas[0] = alphas0;
    g.alphas[1] = alphas1;
    g.alphas[2] = alphas2;
    g.alphas[3] = alphas3;
    g.alphas[4] = alphas4;
    g.alphas[5] = alphas5;
    g.alphas[6] = alphas6;
    g.alphas[7] = alphas7;
    return g;
}

// Bjorn Ottosson's Oklab perceptual color space transforms (public domain algorithm).
float3 LinearToOklab(float3 rgb)
{
    float l = 0.4122214708f * rgb.r + 0.5363325363f * rgb.g + 0.0514459929f * rgb.b;
    float m = 0.2119034982f * rgb.r + 0.6806995451f * rgb.g + 0.1073969566f * rgb.b;
    float s = 0.0883024619f * rgb.r + 0.2817188376f * rgb.g + 0.6299787005f * rgb.b;

    float l_ = l > 0.0f ? pow(l, 1.0f / 3.0f) : 0.0f;
    float m_ = m > 0.0f ? pow(m, 1.0f / 3.0f) : 0.0f;
    float s_ = s > 0.0f ? pow(s, 1.0f / 3.0f) : 0.0f;

    return float3(
        0.2104542553f * l_ + 0.7936177850f * m_ - 0.0040720468f * s_,
        1.9779984951f * l_ - 2.4285922050f * m_ + 0.4505937099f * s_,
        0.0259040371f * l_ + 0.7827717662f * m_ - 0.8086757660f * s_);
}

float3 OklabToLinear(float3 lab)
{
    float l_ = lab.x + 0.3963377774f * lab.y + 0.2158037573f * lab.z;
    float m_ = lab.x - 0.1055613458f * lab.y - 0.0638541728f * lab.z;
    float s_ = lab.x - 0.0894841775f * lab.y - 1.2914855480f * lab.z;

    float l = l_ * l_ * l_;
    float m = m_ * m_ * m_;
    float s = s_ * s_ * s_;

    return float3(
         4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s,
        -1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s,
        -0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s);
}

float4 DecodeHDRSample(float4 encoded, float4 decodeInstructions)
{
    float alpha = decodeInstructions.w * (encoded.a - 1.0f) + 1.0f;
#if defined(UNITY_COLORSPACE_GAMMA)
    return float4((decodeInstructions.x * alpha) * encoded.rgb, 1.0f);
#else
    return float4((decodeInstructions.x * PositivePow(alpha, decodeInstructions.y)) * encoded.rgb, 1.0f);
#endif
}

float shadergraph_SampleSceneDepth(float2 uv)
{
    return 1.0f;
}

float3 shadergraph_SampleSceneColor(float2 uv)
{
    return float3(0.0f, 0.0f, 0.0f);
}

float3 shadergraph_SampleSceneNormal(float2 uv)
{
    return float3(0.0f, 0.0f, 0.0f);
}

float3 shadergraph_BakedGI(
    float3 positionWS,
    float3 normalWS,
    uint2 positionSS,
    float2 uvStaticLightmap,
    float2 uvDynamicLightmap,
    bool applyScaling)
{
    return float3(0.0f, 0.0f, 0.0f);
}

float3 shadergraph_ReflectionProbe(float3 viewDir, float3 normalOS, float lod)
{
    return float3(0.0f, 0.0f, 0.0f);
}

void shadergraph_Fog(float3 position, out float4 color, out float density)
{
    color = float4(0.0f, 0.0f, 0.0f, 0.0f);
    density = 0.0f;
}

#ifndef SHADERGRAPH_SAMPLE_SCENE_DEPTH
#define SHADERGRAPH_SAMPLE_SCENE_DEPTH(uv) shadergraph_SampleSceneDepth(uv)
#endif

#ifndef SHADERGRAPH_SAMPLE_SCENE_COLOR
#define SHADERGRAPH_SAMPLE_SCENE_COLOR(uv) shadergraph_SampleSceneColor(uv)
#endif

#ifndef SHADERGRAPH_SAMPLE_SCENE_NORMAL
#define SHADERGRAPH_SAMPLE_SCENE_NORMAL(uv) shadergraph_SampleSceneNormal(uv)
#endif

#ifndef SHADERGRAPH_BAKED_GI
#define SHADERGRAPH_BAKED_GI(positionWS, normalWS, positionSS, uvStaticLightmap, uvDynamicLightmap, applyScaling) \
    shadergraph_BakedGI(positionWS, normalWS, positionSS, uvStaticLightmap, uvDynamicLightmap, applyScaling)
#endif

#ifndef SHADERGRAPH_REFLECTION_PROBE
#define SHADERGRAPH_REFLECTION_PROBE(viewDir, normalOS, lod) \
    shadergraph_ReflectionProbe(viewDir, normalOS, lod)
#endif

#ifndef SHADERGRAPH_FOG
#define SHADERGRAPH_FOG(position, color, density) \
    shadergraph_Fog(position, color, density)
#endif

#ifndef SHADERGRAPH_AMBIENT_SKY
#define SHADERGRAPH_AMBIENT_SKY float3(0.0f, 0.0f, 0.0f)
#endif

#ifndef SHADERGRAPH_AMBIENT_EQUATOR
#define SHADERGRAPH_AMBIENT_EQUATOR float3(0.0f, 0.0f, 0.0f)
#endif

#ifndef SHADERGRAPH_AMBIENT_GROUND
#define SHADERGRAPH_AMBIENT_GROUND float3(0.0f, 0.0f, 0.0f)
#endif

#ifndef SHADERGRAPH_OBJECT_POSITION
#define SHADERGRAPH_OBJECT_POSITION GetAbsolutePositionWS(UNITY_MATRIX_M._m03_m13_m23)
#endif

#ifndef SHADERGRAPH_RENDERER_BOUNDS_MIN
#define SHADERGRAPH_RENDERER_BOUNDS_MIN float3(0.0f, 0.0f, 0.0f)
#endif

#ifndef SHADERGRAPH_RENDERER_BOUNDS_MAX
#define SHADERGRAPH_RENDERER_BOUNDS_MAX float3(0.0f, 0.0f, 0.0f)
#endif

#endif // UNITY_GRAPHFUNCTIONS_INCLUDED
