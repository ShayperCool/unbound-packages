#ifndef BUILTIN_SG_DEPTH_ONLY_PASS_INCLUDED
#define BUILTIN_SG_DEPTH_ONLY_PASS_INCLUDED

PackedVaryings vert(Attributes input)
{
    return PackVaryings(BuildVaryings(input));
}

half4 frag(PackedVaryings packedInput) : SV_Target
{
    return half4(0.0h, 0.0h, 0.0h, 1.0h);
}

#endif // BUILTIN_SG_DEPTH_ONLY_PASS_INCLUDED
