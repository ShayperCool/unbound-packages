#ifndef UNBOUND_URP_CORE_2D_INCLUDED
#define UNBOUND_URP_CORE_2D_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float4 unity_SpriteProps;

#ifndef UNITY_SET_UP_SPRITE_INSTANCE_PROPERTIES_DEFINED
#define UNITY_SET_UP_SPRITE_INSTANCE_PROPERTIES_DEFINED
void SetUpSpriteInstanceProperties()
{
}
#endif

#ifndef UNITY_FLIP_SPRITE_DEFINED
#define UNITY_FLIP_SPRITE_DEFINED
float3 UnityFlipSprite(float3 pos, half2 flip)
{
    return float3(pos.xy * flip, pos.z);
}
#endif

#if defined(SKINNED_SPRITE)
    #ifndef UNITY_SKINNED_VERTEX_INPUTS
    #define UNITY_SKINNED_VERTEX_INPUTS \
        uint vertexId : SV_VertexID;
    #endif
    StructuredBuffer<float3> _DeformedVertexBuffer;
    #ifndef UNITY_SKIN_SPRITE_DEFINED
    #define UNITY_SKIN_SPRITE_DEFINED
    float3 UnitySkinSprite(float3 positionOS, uint vertexId)
    {
        if (unity_SpriteProps.z >= 0.0)
        {
            uint offset = (uint)unity_SpriteProps.z + vertexId;
            return _DeformedVertexBuffer[offset];
        }
        return positionOS;
    }
    #endif
    #ifndef UNITY_SKINNED_VERTEX_COMPUTE
    #define UNITY_SKINNED_VERTEX_COMPUTE(input) \
        input.positionOS = UnitySkinSprite(input.positionOS, input.vertexId);
    #endif
#else
    #ifndef UNITY_SKINNED_VERTEX_INPUTS
    #define UNITY_SKINNED_VERTEX_INPUTS
    #endif
    #ifndef UNITY_SKINNED_VERTEX_COMPUTE
    #define UNITY_SKINNED_VERTEX_COMPUTE(input)
    #endif
#endif

half4 SampleSpriteTexture2D(TEXTURE2D_PARAM(tex, samp), float2 uv)
{
    return SAMPLE_TEXTURE2D(tex, samp, uv);
}

#endif
