#ifndef UNBOUND_POSTFX_DISTORTION_HLSL
#define UNBOUND_POSTFX_DISTORTION_HLSL

float4 _Distortion_CenterScale;
float4 _Distortion_Amount;

float2 Distort(float2 uv)
{
#if defined(DISTORT)
    uv = (uv - 0.5) * _Distortion_Amount.z + 0.5;
    float2 ruv = _Distortion_CenterScale.zw * (uv - 0.5 - _Distortion_CenterScale.xy);
    float ru = length(float2(ruv));

    if (ru > 1e-6)
    {
        if (_Distortion_Amount.w > 0.0)
        {
            float wu = ru * _Distortion_Amount.x;
            float rScale = tan(wu) * (1.0 / (ru * _Distortion_Amount.y));
            uv = uv + ruv * (rScale - 1.0);
        }
        else
        {
            float rScale = (1.0 / ru) * _Distortion_Amount.x * atan(ru * _Distortion_Amount.y);
            uv = uv + ruv * (rScale - 1.0);
        }
    }
#endif
    return uv;
}

#endif
