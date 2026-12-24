#ifndef UNBOUND_URP_LIGHTING_UTILITY_2D_INCLUDED
#define UNBOUND_URP_LIGHTING_UTILITY_2D_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_ShapeLightTexture0); SAMPLER(sampler_ShapeLightTexture0);
TEXTURE2D(_ShapeLightTexture1); SAMPLER(sampler_ShapeLightTexture1);
TEXTURE2D(_ShapeLightTexture2); SAMPLER(sampler_ShapeLightTexture2);
TEXTURE2D(_ShapeLightTexture3); SAMPLER(sampler_ShapeLightTexture3);

float4 _ShapeLightTexture0_TexelSize;
float4 _ShapeLightTexture1_TexelSize;
float4 _ShapeLightTexture2_TexelSize;
float4 _ShapeLightTexture3_TexelSize;

half4 _ShapeLightBlendFactors0;
half4 _ShapeLightBlendFactors1;
half4 _ShapeLightBlendFactors2;
half4 _ShapeLightBlendFactors3;

half4 _ShapeLightMaskFilter0;
half4 _ShapeLightMaskFilter1;
half4 _ShapeLightMaskFilter2;
half4 _ShapeLightMaskFilter3;

half4 _ShapeLightInvertedFilter0;
half4 _ShapeLightInvertedFilter1;
half4 _ShapeLightInvertedFilter2;
half4 _ShapeLightInvertedFilter3;

half4 _ShapeLightActiveMask;
half _HDREmulationScale;
half _InverseHDREmulationScale;

#if !defined(URP_GRAPH_PASS)
TEXTURE2D(_CameraSortingLayerTexture); SAMPLER(sampler_CameraSortingLayerTexture);
float4 _CameraSortingLayerTexture_TexelSize;
#endif

#ifndef SHAPE_LIGHT
#define SHAPE_LIGHT(index)
#endif

#if !defined(USE_SHAPE_LIGHT_TYPE_0) && !defined(USE_SHAPE_LIGHT_TYPE_1) && !defined(USE_SHAPE_LIGHT_TYPE_2) && !defined(USE_SHAPE_LIGHT_TYPE_3)
    #define USE_DEFAULT_LIGHT_TYPE
#endif

struct FragmentOutput
{
    #if defined(USE_DEFAULT_LIGHT_TYPE) || defined(USE_SHAPE_LIGHT_TYPE_0)
        half4 GLightBuffer0 : SV_Target0;
    #elif defined(USE_SHAPE_LIGHT_TYPE_1)
        half4 GLightBuffer1 : SV_Target1;
    #elif defined(USE_SHAPE_LIGHT_TYPE_2)
        half4 GLightBuffer2 : SV_Target2;
    #elif defined(USE_SHAPE_LIGHT_TYPE_3)
        half4 GLightBuffer3 : SV_Target3;
    #endif
};

FragmentOutput ToFragmentOutput(half4 finalColor)
{
    FragmentOutput o;
    #if defined(USE_DEFAULT_LIGHT_TYPE) || defined(USE_SHAPE_LIGHT_TYPE_0)
        o.GLightBuffer0 = finalColor;
    #elif defined(USE_SHAPE_LIGHT_TYPE_1)
        o.GLightBuffer1 = finalColor;
    #elif defined(USE_SHAPE_LIGHT_TYPE_2)
        o.GLightBuffer2 = finalColor;
    #elif defined(USE_SHAPE_LIGHT_TYPE_3)
        o.GLightBuffer3 = finalColor;
    #endif
    return o;
}

half ComputeShapeLightMaskFactor(half4 mask, half4 maskFilter, half4 invFilter)
{
    if (any(maskFilter))
    {
        half4 mProc = (1.0h - invFilter) * mask + invFilter * (1.0h - mask);
        return dot(mProc, maskFilter);
    }
    return 1.0h;
}

#endif
