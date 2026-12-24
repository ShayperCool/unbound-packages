#ifndef UNBOUND_VFX_INSTANCING_HLSL
#define UNBOUND_VFX_INSTANCING_HLSL

static uint instancingCurrentIndex = 0u;
static uint instancingActiveIndex = 0u;

void VFXInitInstancing(uint currentIdx, uint activeIdx)
{
    instancingCurrentIndex = currentIdx;
    instancingActiveIndex = activeIdx;
}

uint VFXGetInstanceIndex()
{
    return instancingCurrentIndex;
}

uint VFXGetInstanceCurrentIndex()
{
    return instancingCurrentIndex;
}

uint VFXGetInstanceActiveIndex()
{
    return instancingActiveIndex;
}

#endif // UNBOUND_VFX_INSTANCING_HLSL
