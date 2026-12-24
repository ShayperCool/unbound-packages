// Clean-room APV Spherical Harmonics decoding matching SPEC_V8_3D.md Section 2.1.5.
#ifndef UNBOUND_CORE_RUNTIME_LIGHTING_PROBEVOLUME_DECODESH_HLSL_INCLUDED
#define UNBOUND_CORE_RUNTIME_LIGHTING_PROBEVOLUME_DECODESH_HLSL_INCLUDED

#define APV_L1_ENCODING_SCALE 2.0
#define APV_L2_ENCODING_SCALE 3.5777088

void DecodeSH(float L0, inout float3 L1)
{
    L1 = (L1 - 0.5) * (2.0 * APV_L1_ENCODING_SCALE * L0);
}

void DecodeSH(float L0, inout float4 L2)
{
    L2 = (L2 - 0.5) * (APV_L2_ENCODING_SCALE * L0);
}

void DecodeSH(inout float3 L0, inout float3 L1_R, inout float3 L1_G, inout float3 L1_B)
{
    DecodeSH(L0.r, L1_R);
    DecodeSH(L0.g, L1_G);
    DecodeSH(L0.b, L1_B);
}

void DecodeSH(
    inout float3 L0,
    inout float3 L1_R, inout float3 L1_G, inout float3 L1_B,
    inout float4 L2_R, inout float4 L2_G, inout float4 L2_B, inout float3 L2_C)
{
    DecodeSH(L0, L1_R, L1_G, L1_B);
    DecodeSH(L0.r, L2_R);
    DecodeSH(L0.g, L2_G);
    DecodeSH(L0.b, L2_B);
    L2_C = (L2_C - 0.5) * (APV_L2_ENCODING_SCALE * L0);

    L0 -= float3(L2_R.z, L2_G.z, L2_B.z);
    L2_R.z *= 3.0;
    L2_G.z *= 3.0;
    L2_B.z *= 3.0;
}

#endif
