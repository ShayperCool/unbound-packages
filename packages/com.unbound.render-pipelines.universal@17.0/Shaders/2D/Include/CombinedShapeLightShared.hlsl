#ifndef UNBOUND_URP_COMBINED_SHAPE_LIGHT_SHARED_INCLUDED
#define UNBOUND_URP_COMBINED_SHAPE_LIGHT_SHARED_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/SurfaceData2D.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/InputData2D.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"

half4 CombinedShapeLightShared(SurfaceData2D surfaceData, InputData2D inputData)
{
    half4 main = half4(surfaceData.albedo, surfaceData.alpha);
    if (main.a == 0.0h)
        discard;

    half hdrScale = _HDREmulationScale > 0.0001h ? _HDREmulationScale : 1.0h;

    #if defined(USE_SHAPE_LIGHT_TYPE_0) || defined(USE_SHAPE_LIGHT_TYPE_1) || defined(USE_SHAPE_LIGHT_TYPE_2) || defined(USE_SHAPE_LIGHT_TYPE_3)
        half3 finalMod = half3(0.0h, 0.0h, 0.0h);
        half3 finalAdd = half3(0.0h, 0.0h, 0.0h);

        #if defined(USE_SHAPE_LIGHT_TYPE_0)
        {
            half4 l0 = SAMPLE_TEXTURE2D(_ShapeLightTexture0, sampler_ShapeLightTexture0, inputData.lightingUV);
            l0 *= ComputeShapeLightMaskFactor(surfaceData.mask, _ShapeLightMaskFilter0, _ShapeLightInvertedFilter0);
            finalMod += l0.rgb * _ShapeLightBlendFactors0.x;
            finalAdd += l0.rgb * _ShapeLightBlendFactors0.y;
        }
        #endif

        #if defined(USE_SHAPE_LIGHT_TYPE_1)
        {
            half4 l1 = SAMPLE_TEXTURE2D(_ShapeLightTexture1, sampler_ShapeLightTexture1, inputData.lightingUV);
            l1 *= ComputeShapeLightMaskFactor(surfaceData.mask, _ShapeLightMaskFilter1, _ShapeLightInvertedFilter1);
            finalMod += l1.rgb * _ShapeLightBlendFactors1.x;
            finalAdd += l1.rgb * _ShapeLightBlendFactors1.y;
        }
        #endif

        #if defined(USE_SHAPE_LIGHT_TYPE_2)
        {
            half4 l2 = SAMPLE_TEXTURE2D(_ShapeLightTexture2, sampler_ShapeLightTexture2, inputData.lightingUV);
            l2 *= ComputeShapeLightMaskFactor(surfaceData.mask, _ShapeLightMaskFilter2, _ShapeLightInvertedFilter2);
            finalMod += l2.rgb * _ShapeLightBlendFactors2.x;
            finalAdd += l2.rgb * _ShapeLightBlendFactors2.y;
        }
        #endif

        #if defined(USE_SHAPE_LIGHT_TYPE_3)
        {
            half4 l3 = SAMPLE_TEXTURE2D(_ShapeLightTexture3, sampler_ShapeLightTexture3, inputData.lightingUV);
            l3 *= ComputeShapeLightMaskFactor(surfaceData.mask, _ShapeLightMaskFilter3, _ShapeLightInvertedFilter3);
            finalMod += l3.rgb * _ShapeLightBlendFactors3.x;
            finalAdd += l3.rgb * _ShapeLightBlendFactors3.y;
        }
        #endif

        half3 outRgb = hdrScale * (main.rgb * finalMod + finalAdd);
        return half4(max(outRgb, half3(0.0h, 0.0h, 0.0h)), main.a);
    #else
        // Unlit fallback when no USE_SHAPE_LIGHT_TYPE_* keyword is active
        return max(main, half4(0.0h, 0.0h, 0.0h, 0.0h));
    #endif
}

#endif
