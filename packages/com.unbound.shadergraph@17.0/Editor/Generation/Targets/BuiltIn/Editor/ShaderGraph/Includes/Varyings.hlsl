#ifndef BUILTIN_SG_VARYINGS_INCLUDED
#define BUILTIN_SG_VARYINGS_INCLUDED

Varyings BuildVaryings(Attributes input)
{
    Varyings output = (Varyings)0;
    float3 positionWS = TransformObjectToWorld(input.positionOS);
    output.positionCS = TransformWorldToHClip(positionWS);
    return output;
}

#endif // BUILTIN_SG_VARYINGS_INCLUDED
