#ifndef UNBOUND_URP_CORE_INCLUDED
#define UNBOUND_URP_CORE_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/TextureStack.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/TextureXR.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Version.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityInput.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/UnityInstancing.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UniversalDOTSInstancing.hlsl"
#ifdef HAVE_VFX_MODIFICATION
    #include "Packages/com.unity.visualeffectgraph/Shaders/VFXMatricesOverride.hlsl"
#endif
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderVariablesFunctions.hlsl"

// Ordinary surface samples use output-pixel derivatives. Leave explicitly
// selected levels, explicit biases, and non-fragment stages alone.
#if defined(SHADER_STAGE_FRAGMENT) && defined(SAMPLE_TEXTURE2D_BIAS)
    #undef SAMPLE_TEXTURE2D
    #define SAMPLE_TEXTURE2D(tex, samp, uv) SAMPLE_TEXTURE2D_BIAS(tex, samp, uv, _GlobalMipBias.x)
#endif

#endif
