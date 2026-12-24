#ifndef UNBOUND_CORE_GLOBAL_SAMPLERS_INCLUDED
#define UNBOUND_CORE_GLOBAL_SAMPLERS_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

SAMPLER(sampler_PointClamp);
SAMPLER(sampler_LinearClamp);
SAMPLER(sampler_PointRepeat);
SAMPLER(sampler_LinearRepeat);
SAMPLER(sampler_PointMirror);
SAMPLER(sampler_LinearMirror);
SAMPLER(sampler_TrilinearClamp);
SAMPLER(sampler_TrilinearRepeat);

#endif
