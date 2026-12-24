#ifndef BUILTIN_SG_LIGHTING_META_PASS_INCLUDED
#define BUILTIN_SG_LIGHTING_META_PASS_INCLUDED

PackedVaryings vert(Attributes input)
{
    return PackVaryings(BuildVaryings(input));
}

half4 frag(PackedVaryings packedInput) : SV_Target
{
    Varyings unpacked = UnpackVaryings(packedInput);
    SurfaceDescriptionInputs sdi = BuildSurfaceDescriptionInputs(unpacked);
    SurfaceDescription sd = SurfaceDescriptionFunction(sdi);
    return half4(sd.BaseColor + sd.Emission, 1.0h);
}

#endif // BUILTIN_SG_LIGHTING_META_PASS_INCLUDED
