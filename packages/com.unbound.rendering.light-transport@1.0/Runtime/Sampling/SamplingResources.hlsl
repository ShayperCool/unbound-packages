#ifndef UNBOUND_SAMPLING_RESOURCES_HLSL
#define UNBOUND_SAMPLING_RESOURCES_HLSL

Texture2D<float> _SobolScramblingTile;
Texture2D<float> _SobolRankingTile;
Texture2D<float> _SobolOwenScrambledSequence;
StructuredBuffer<uint> _SobolMatricesBuffer;

#endif
