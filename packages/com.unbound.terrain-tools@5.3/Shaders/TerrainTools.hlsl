#ifndef TERRAIN_TOOLS_INC
#define TERRAIN_TOOLS_INC

float4 _PcUVToHeightmapUV;
float2 _PcPixelsPerMeter;
sampler2D _TexelValidityTex;

float2 PcUvToHeightmapUv(float2 pcUV)
{
    return pcUV * _PcUVToHeightmapUV.xy + _PcUVToHeightmapUV.zw;
}

float2 HeightmapUvToPcUv(float2 heightmapUV)
{
    float2 invScale = 1.0 / max(abs(_PcUVToHeightmapUV.xy), float2(1e-6, 1e-6));
    return (heightmapUV - _PcUVToHeightmapUV.zw) * invScale;
}

float IsPcUvPartOfValidTerrainTileTexel(float2 pcUV)
{
    return step(0.5, tex2D(_TexelValidityTex, pcUV).r);
}

float IsPcUvPartOfValidTerrainTileTexelSobel(float2 pcUV, float2 offset)
{
    float v = 1.0;
    v *= IsPcUvPartOfValidTerrainTileTexel(pcUV + float2(-offset.x, -offset.y));
    v *= IsPcUvPartOfValidTerrainTileTexel(pcUV + float2( 0.0,      -offset.y));
    v *= IsPcUvPartOfValidTerrainTileTexel(pcUV + float2( offset.x, -offset.y));
    v *= IsPcUvPartOfValidTerrainTileTexel(pcUV + float2(-offset.x,  0.0));
    v *= IsPcUvPartOfValidTerrainTileTexel(pcUV);
    v *= IsPcUvPartOfValidTerrainTileTexel(pcUV + float2( offset.x,  0.0));
    v *= IsPcUvPartOfValidTerrainTileTexel(pcUV + float2(-offset.x,  offset.y));
    v *= IsPcUvPartOfValidTerrainTileTexel(pcUV + float2( 0.0,       offset.y));
    v *= IsPcUvPartOfValidTerrainTileTexel(pcUV + float2( offset.x,  offset.y));
    return v;
}

#endif
