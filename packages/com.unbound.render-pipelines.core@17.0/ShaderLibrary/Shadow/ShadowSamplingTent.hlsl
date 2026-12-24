// Clean-room bilinear-optimized PCF tent shadow sampling weights and UV offsets (3x3, 5x5, 7x7).
#ifndef UNBOUND_CORE_SHADOW_SAMPLING_TENT_INCLUDED
#define UNBOUND_CORE_SHADOW_SAMPLING_TENT_INCLUDED

// Integrate max(radius - abs(x), 0) across each texel. The grid is
// anchored to the nearest texel boundary, with the peak at offset f in
// [-1/2, 1/2). The outermost texel contains a triangle. The texel that
// spans the peak loses a triangle on either side of the extended slope.
// Combine adjacent samples at their center of mass for bilinear PCF.
void CoreTentEdge(float2 f, out float2 outside, out float2 inside)
{
    float2 extent = 0.5 - f;
    outside = 0.5 * extent * extent;
    inside = 1.0 - f;
}

void CoreTentPair(float2 a, float2 b, float origin, float2 baseCenter, float2 invSize,
                  float normalization, out float2 weight, out float2 uv)
{
    float2 sum = a + b;
    weight = sum * normalization;
    uv = (baseCenter + (origin + b / sum)) * invSize;
}

void SampleShadow_ComputeSamples_Tent_3x3(float4 shadowMapTexture_TexelSize, float2 coord, out float fetchesWeights[4], out float2 fetchesUV[4])
{
    float2 center = coord * shadowMapTexture_TexelSize.zw;
    float2 grid = floor(center + 0.5);
    float2 f = center - grid;
    float2 left, leftInner, right, rightInner;
    CoreTentEdge(f, left, leftInner);
    CoreTentEdge(-f, right, rightInner);
    float2 leftCut = min(f, 0.0);
    float2 rightCut = max(f, 0.0);
    // Reciprocal tent area (radius 1.5), at the precision of the measured weights.
    const float normalization = 0.44444;
    float2 w[2], uv[2];
    CoreTentPair(left, leftInner - leftCut * leftCut, -1.5, grid, shadowMapTexture_TexelSize.xy, normalization, w[0], uv[0]);
    CoreTentPair(rightInner - rightCut * rightCut, right, 0.5, grid, shadowMapTexture_TexelSize.xy, normalization, w[1], uv[1]);

    [unroll] for (int y = 0; y < 2; ++y)
    {
        [unroll] for (int x = 0; x < 2; ++x)
        {
            fetchesWeights[y * 2 + x] = w[x].x * w[y].y;
            fetchesUV[y * 2 + x] = float2(uv[x].x, uv[y].y);
        }
    }
}

void SampleShadow_ComputeSamples_Tent_5x5(float4 shadowMapTexture_TexelSize, float2 coord, out float fetchesWeights[9], out float2 fetchesUV[9])
{
    float2 center = coord * shadowMapTexture_TexelSize.zw;
    float2 grid = floor(center + 0.5);
    float2 f = center - grid;
    float2 left, leftInner, right, rightInner;
    CoreTentEdge(f, left, leftInner);
    CoreTentEdge(-f, right, rightInner);
    float2 leftCut = min(f, 0.0);
    float2 rightCut = max(f, 0.0);
    // Reciprocal tent area (radius 2.5), at the precision of the measured weights.
    const float normalization = 0.16;
    float2 w[3], uv[3];
    CoreTentPair(left, leftInner, -2.5, grid, shadowMapTexture_TexelSize.xy, normalization, w[0], uv[0]);
    CoreTentPair(2.0 - f - leftCut * leftCut, 2.0 + f - rightCut * rightCut, -0.5, grid, shadowMapTexture_TexelSize.xy, normalization, w[1], uv[1]);
    CoreTentPair(rightInner, right, 1.5, grid, shadowMapTexture_TexelSize.xy, normalization, w[2], uv[2]);

    [unroll] for (int y = 0; y < 3; ++y)
    {
        [unroll] for (int x = 0; x < 3; ++x)
        {
            fetchesWeights[y * 3 + x] = w[x].x * w[y].y;
            fetchesUV[y * 3 + x] = float2(uv[x].x, uv[y].y);
        }
    }
}

void SampleShadow_ComputeSamples_Tent_7x7(float4 shadowMapTexture_TexelSize, float2 coord, out float fetchesWeights[16], out float2 fetchesUV[16])
{
    float2 center = coord * shadowMapTexture_TexelSize.zw;
    float2 grid = floor(center + 0.5);
    float2 f = center - grid;
    float2 left, leftInner, right, rightInner;
    CoreTentEdge(f, left, leftInner);
    CoreTentEdge(-f, right, rightInner);
    float2 leftCut = min(f, 0.0);
    float2 rightCut = max(f, 0.0);
    // Reciprocal tent area (radius 3.5), at the precision of the measured weights.
    const float normalization = 0.081632;
    float2 w[4], uv[4];
    CoreTentPair(left, leftInner, -3.5, grid, shadowMapTexture_TexelSize.xy, normalization, w[0], uv[0]);
    CoreTentPair(2.0 - f, 3.0 - f - leftCut * leftCut, -1.5, grid, shadowMapTexture_TexelSize.xy, normalization, w[1], uv[1]);
    CoreTentPair(3.0 + f - rightCut * rightCut, 2.0 + f, 0.5, grid, shadowMapTexture_TexelSize.xy, normalization, w[2], uv[2]);
    CoreTentPair(rightInner, right, 2.5, grid, shadowMapTexture_TexelSize.xy, normalization, w[3], uv[3]);

    [unroll] for (int y = 0; y < 4; ++y)
    {
        [unroll] for (int x = 0; x < 4; ++x)
        {
            fetchesWeights[y * 4 + x] = w[x].x * w[y].y;
            fetchesUV[y * 4 + x] = float2(uv[x].x, uv[y].y);
        }
    }
}

#define SampleShadow_ComputeSamples_Tent_Filter_5x5(type, shadowMapTexture_TexelSize, coord, fetchesWeights, fetchesUV) \
    SampleShadow_ComputeSamples_Tent_5x5(shadowMapTexture_TexelSize, coord, fetchesWeights, fetchesUV)

#define SampleShadow_ComputeSamples_Tent_Filter_7x7(type, shadowMapTexture_TexelSize, coord, fetchesWeights, fetchesUV) \
    SampleShadow_ComputeSamples_Tent_7x7(shadowMapTexture_TexelSize, coord, fetchesWeights, fetchesUV)

#endif
