#ifndef UNBOUND_PROBUILDER_CG_INCLUDED
#define UNBOUND_PROBUILDER_CG_INCLUDED

#include "UnityCG.cginc"

inline float4 PBClipPos(float4 pos)
{
    return UnityObjectToClipPos(pos);
}

inline float3 PBWorldNormal(float3 normalOS)
{
    return UnityObjectToWorldNormal(normalOS);
}

#endif
