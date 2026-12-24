#ifndef UNBOUND_URP_SG_SHAREDCODE_TEMPLATE_HLSL
#define UNBOUND_URP_SG_SHAREDCODE_TEMPLATE_HLSL

#ifdef HAVE_VFX_MODIFICATION
    #if defined(VARYINGS_NEED_ELEMENT_TO_WORLD)
        float4x4 UrpBuildElementToWorld(Varyings input)
        {
            return float4x4(
                input.elementToWorld0,
                input.elementToWorld1,
                input.elementToWorld2,
                float4(0.0, 0.0, 0.0, 1.0));
        }
    #endif

    #if defined(VARYINGS_NEED_WORLD_TO_ELEMENT)
        float4x4 UrpBuildWorldToElement(Varyings input)
        {
            return float4x4(
                input.worldToElement0,
                input.worldToElement1,
                input.worldToElement2,
                float4(0.0, 0.0, 0.0, 1.0));
        }
    #endif

    void PopulateVFXSurfaceDescriptionInputs(Varyings input, inout SurfaceDescriptionInputs output)
    {
        #if defined(VFX_USE_GRAPH_VALUES) && VFX_USE_GRAPH_VALUES
            uint instanceActiveIndex = asuint(UNITY_ACCESS_INSTANCED_PROP(PerInstance, _InstanceActiveIndex));
            $splice(VFXLoadGraphValues)
        #endif
        $splice(VFXSetFragInputs)
        #if defined(VARYINGS_NEED_ELEMENT_TO_WORLD)
            output.elementToWorld = UrpBuildElementToWorld(input);
        #endif
        #if defined(VARYINGS_NEED_WORLD_TO_ELEMENT)
            output.worldToElement = UrpBuildWorldToElement(input);
        #endif
    }
#endif

void PopulateCustomInterpolatorsToSDI(Varyings input, inout SurfaceDescriptionInputs output)
{
    $splice(CustomInterpolatorCopyToSDI)
}

#endif
