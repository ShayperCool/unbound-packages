// Clean-room Unbound VectorGraphics gradient atlas evaluator (MIT License)
#ifndef UNBOUND_VECTOR_GRADIENT_INCLUDED
#define UNBOUND_VECTOR_GRADIENT_INCLUDED

float4 UnboundEvaluateGradient(float settingIndex, float2 uv, sampler2D atlas, float2 texelSize)
{
    float rowV = (settingIndex + 0.5) * texelSize.y;
    float4 settings0 = tex2Dlod(atlas, float4(0.5 * texelSize.x, rowV, 0.0, 0.0));
    float4 settings1 = tex2Dlod(atlas, float4(1.5 * texelSize.x, rowV, 0.0, 0.0));
    float4 settings2 = tex2Dlod(atlas, float4(2.5 * texelSize.x, rowV, 0.0, 0.0));

    float gradType = floor(settings0.r * 255.0 + 0.5);
    float addressMode = floor(settings0.g * 255.0 + 0.5);

    if (gradType > 0.5)
    {
        float2 focus = settings0.ba * 2.0 - 1.0;
        float2 p = uv * 2.0 - 1.0;
        float2 d = p - focus;
        float len = length(d);
        float t = 0.0;
        if (len > 1e-6)
        {
            float2 dir = d / len;
            float b = dot(focus, dir);
            float c = dot(focus, focus) - 1.0;
            float disc = max(0.0, b * b - c);
            float distToEdge = max(1e-6, -b + sqrt(disc));
            t = len / distToEdge;
        }
        uv = float2(t, 0.0);
    }

    if (addressMode < 0.5)
    {
        // AddressMode.Wrap
        uv = frac(uv);
    }
    else if (addressMode < 1.5)
    {
        // AddressMode.Clamp
        uv = saturate(uv);
    }
    else
    {
        // AddressMode.Mirror
        float2 m = frac(uv * 0.5) * 2.0;
        uv = (m > 1.0) ? (2.0 - m) : m;
    }

    float4 posBytes = floor(settings1 * 255.0 + 0.5);
    float4 sizeBytes = floor(settings2 * 255.0 + 0.5);

    float2 entryPos = float2(posBytes.x * 255.0 + posBytes.y, posBytes.z * 255.0 + posBytes.w);
    float2 entrySize = float2(sizeBytes.x * 255.0 + sizeBytes.y, sizeBytes.z * 255.0 + sizeBytes.w);

    float2 posNorm = (entryPos + 0.5) * texelSize;
    float2 sizeNorm = entrySize * texelSize;

    float2 sampleUv = uv * sizeNorm + posNorm;
    return tex2D(atlas, sampleUv);
}

#endif // UNBOUND_VECTOR_GRADIENT_INCLUDED
