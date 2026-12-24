Shader "Hidden/Universal Render Pipeline/LutBuilderLdr"
{
    Properties {}
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "LutBuilderLdr"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            float4 _Lut_Params; // x: lutSize, y: 0.5/(N*N), z: 0.5/N, w: N/(N-1)
            float4 _ColorAdjustmentsParams; // x: unused (postExposure applied in UberPost), y: contrast, z: hueShift, w: saturation
            float4 _ColorFilter;
            float4 _ColorBalance; // xyz: Von Kries CAT02 LMS white balance multipliers
            float4 _Lift;
            float4 _Gamma;
            float4 _Gain;
            float4 _Shadows;
            float4 _Midtones;
            float4 _Highlights;
            float4 _ShaHiLimits;
            float4 _SplitToningShadows;
            float4 _SplitToningHighlights;
            float4 _ChannelMixerRed;
            float4 _ChannelMixerGreen;
            float4 _ChannelMixerBlue;

            struct Attributes { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.uv = v.uv;
                return o;
            }

            float3 UrpLinearToLogC(float3 x)
            {
                const float a = 5.555556;
                const float b = 0.047996;
                const float c = 0.244161;
                const float d = 0.386036;
                return c * log10(max(a * x + b, 1e-6)) + d;
            }

            float3 UrpLogCToLinear(float3 x)
            {
                const float a = 5.555556;
                const float b = 0.047996;
                const float c = 0.244161;
                const float d = 0.386036;
                return max((pow(10.0, (x - d) / c) - b) / a, 0.0);
            }

            float3 UrpLinearToLMS(float3 c)
            {
                static const float3x3 kLinToLMS = float3x3(
                    0.3904725, 0.5499044, 0.0089016,
                    0.0709259, 0.9631074, 0.0013581,
                    0.0231427, 0.1280122, 0.9360519
                );
                return mul(kLinToLMS, c);
            }

            float3 UrpLMSToLinear(float3 lms)
            {
                static const float3x3 kLMSToLin = float3x3(
                     2.8583111, -1.6287080, -0.0248187,
                    -0.2104348,  1.1584149,  0.0003205,
                    -0.0418895, -0.1181543,  1.0688866
                );
                return mul(kLMSToLin, lms);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float N = max(_Lut_Params.x, 2.0);
                float invNm1 = 1.0 / (N - 1.0);
                float xIdx = floor(clamp(i.uv.x * (N * N), 0.0, N * N - 1.0));
                float bSlice = floor(xIdx / N);
                float rCoord = xIdx - bSlice * N;
                float gCoord = floor(clamp(i.uv.y * N, 0.0, N - 1.0));
                float3 color = saturate(float3(rCoord * invNm1, gCoord * invNm1, bSlice * invNm1));

                // 1. CIE D-illuminant + Von Kries CAT02 LMS White Balance
                float3 wb = _ColorBalance.xyz;
                if (any(abs(wb - 1.0) > 1e-5))
                {
                    color = max(UrpLMSToLinear(UrpLinearToLMS(color) * wb), 0.0);
                }

                // 2. Contrast in LogC space around ACEScc midgray (0.4135884)
                if (abs(_ColorAdjustmentsParams.y - 1.0) > 1e-4)
                {
                    const float kUrpAcesccMidgray = 0.4135884;
                    float3 logColor = UrpLinearToLogC(max(color, 0.0));
                    logColor = (logColor - kUrpAcesccMidgray) * _ColorAdjustmentsParams.y + kUrpAcesccMidgray;
                    color = UrpLogCToLinear(logColor);
                }

                // 3. Color Filter
                color = max(color, 0.0) * _ColorFilter.rgb;

                // 4. Split Toning (Adobe gamma 2.2 SoftLight; _SplitToningShadows.w carries balance / 100)
                float3 stShadows = _SplitToningShadows.rgb;
                float3 stHighlights = _SplitToningHighlights.rgb;
                if (any(abs(stShadows - 0.5) > 1e-3) || any(abs(stHighlights - 0.5) > 1e-3))
                {
                    float3 gCol = PositivePow(max(color, 0.0), float3(1.0 / 2.2, 1.0 / 2.2, 1.0 / 2.2));
                    float luma = saturate(dot(saturate(gCol), float3(0.2126729, 0.7151522, 0.0721750)) + _SplitToningShadows.w);
                    float3 s = lerp(float3(0.5, 0.5, 0.5), stShadows, 1.0 - luma);
                    float3 h = lerp(float3(0.5, 0.5, 0.5), stHighlights, luma);
                    gCol = SoftLight(gCol, s);
                    gCol = SoftLight(gCol, h);
                    color = PositivePow(max(gCol, 0.0), float3(2.2, 2.2, 2.2));
                }

                // 5. Channel Mixer
                color = float3(
                    dot(color, _ChannelMixerRed.rgb),
                    dot(color, _ChannelMixerGreen.rgb),
                    dot(color, _ChannelMixerBlue.rgb));
                color = max(color, 0.0);

                // 6. Shadows, Midtones, Highlights (pre-processed by ColorUtils.PrepareShadowsMidtonesHighlights)
                float3 sha = _Shadows.rgb;
                float3 mid = _Midtones.rgb;
                float3 hi  = _Highlights.rgb;
                if (any(abs(sha - 1.0) > 1e-4) || any(abs(mid - 1.0) > 1e-4) || any(abs(hi - 1.0) > 1e-4))
                {
                    float lum = dot(color, float3(0.2126729, 0.7151522, 0.0721750));
                    float shadowsWeight = 1.0 - smoothstep(_ShaHiLimits.x, _ShaHiLimits.y, lum);
                    float highlightsWeight = smoothstep(_ShaHiLimits.z, _ShaHiLimits.w, lum);
                    float midtonesWeight = max(1.0 - shadowsWeight - highlightsWeight, 0.0);
                    color = color * sha * shadowsWeight + color * mid * midtonesWeight + color * hi * highlightsWeight;
                    color = max(color, 0.0);
                }

                // 7. Lift, Gamma, Gain (pre-processed by ColorUtils.PrepareLiftGammaGain; _Gamma.rgb is reciprocal invgamma)
                float3 liftVal = _Lift.rgb;
                float3 invGammaVal = _Gamma.rgb;
                float3 gainVal = _Gain.rgb;
                if (any(abs(liftVal) > 1e-4) || any(abs(invGammaVal - 1.0) > 1e-4) || any(abs(gainVal - 1.0) > 1e-4))
                {
                    color = color * gainVal + liftVal;
                    color = sign(color) * PositivePow(abs(color), invGammaVal);
                    color = max(color, 0.0);
                }

                // 8. Hue Shift (HSV RotateHue) & Saturation (LDR tonemapping runs in UberPost BEFORE LUT lookup)
                if (abs(_ColorAdjustmentsParams.z) > 1e-4)
                {
                    float3 hsv = RgbToHsv(max(color, 0.0));
                    hsv.x = RotateHue(hsv.x + _ColorAdjustmentsParams.z, 0.0, 1.0);
                    color = max(HsvToRgb(hsv), 0.0);
                }
                if (abs(_ColorAdjustmentsParams.w - 1.0) > 1e-4)
                {
                    float luma = dot(color, float3(0.2126729, 0.7151522, 0.0721750));
                    color = max(lerp(float3(luma, luma, luma), color, _ColorAdjustmentsParams.w), 0.0);
                }

                // The default 128-sample master and RGB curves contain samples
                // at i/128. Clamp filtering extends the last sample to 1.
                const float lastCurveSample = 127.0 / 128.0;
                color = min(color, lastCurveSample);
                return half4((half3)saturate(color), 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
