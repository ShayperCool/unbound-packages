Shader "Hidden/Universal Render Pipeline/LutBuilderHdr"
{
    Properties {}
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "LutBuilderHdr"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _TONEMAP_ACES _TONEMAP_NEUTRAL
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            float _DefaultCurveHalfTexel;
            TEXTURE2D(_DefaultCurve); SAMPLER(sampler_DefaultCurve);
            float4 _Lut_Params; // x: lutSize, y: 0.5/(N*N), z: 0.5/N, w: N/(N-1)
            float4 _ColorAdjustmentsParams; // x: unused (postExposure applied in UberPost), y: contrast, z: hueShift, w: saturation
            float4 _ColorFilter;
            float4 _ColorBalance; // xyz: Von Kries CAT02 LMS white balance multipliers (default 1,1,1)
            float4 _Lift;
            float4 _Gamma;
            float4 _Gain;
            float4 _Shadows;
            float4 _Midtones;
            float4 _Highlights;
            float4 _ShaHiLimits; // x: shadowsStart, y: shadowsEnd, z: highlightsStart, w: highlightsEnd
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

            // ARRI Alexa LogC EI 1000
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

            // CAT02 Von Kries LMS (D65 sRGB <-> LMS)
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

            static const float3 kUrpAP1RGB2Y = float3(0.2722287168, 0.6740817658, 0.0536895174);

            #include "Packages/com.unity.render-pipelines.universal/Shaders/PostProcessing/NeutralTonemap.hlsl"

            // Academy ACES 1.0 AP0 and AP1 share the D60 white point.
            static const float3x3 AP0ToAP1 = float3x3(
                 1.4514393161, -0.2365107469, -0.2149285693,
                -0.0765537734,  1.1762296998, -0.0996759264,
                 0.0083161484, -0.0060324498,  0.9977163014);
            static const float3x3 AP1ToAP0 = float3x3(
                 0.6954522414, 0.1406786965, 0.1638690622,
                 0.0447945634, 0.8596711185, 0.0955343182,
                -0.0055258826, 0.0040252103, 1.0015006723);

            // SDR display transform for the HDR grading strip. Work in AP0
            // through the ACES 1.0 glow and red modifier, then grade luminance
            // in AP1. No clipping to the display gamut until final output.
            float3 DisplayFromACES(float3 ap0)
            {
                float hi = max(ap0.r, max(ap0.g, ap0.b));
                float lo = min(ap0.r, min(ap0.g, ap0.b));
                float sat = (max(hi, 1e-6) - max(lo, 1e-6)) / max(hi, 1e-2);
                float3 chroma = ap0 - ap0.gbr;
                float yc = (dot(ap0, 1.0.xxx) + 1.75 * sqrt(0.5 * dot(chroma, chroma))) / 3.0;
                float u = (sat - 0.4) / 0.2;
                float t = saturate(1.0 - 0.5 * abs(u));
                float glow = 0.025 * (1.0 + sign(u) * (1.0 - t * t));
                ap0 *= 1.0 + glow * saturate(0.08 / max(yc, 1e-6) - 0.5);
                float red = 2.0 * ap0.r - ap0.g - ap0.b;
                float hue = degrees(atan2(1.7320508 * (ap0.g - ap0.b), red + 1e-10));
                float weight = smoothstep(0.0, 1.0, 1.0 - abs(hue) / 67.5);
                ap0.r += weight * weight * sat * (0.03 - ap0.r) * 0.18;

                float3 x = max(mul(AP0ToAP1, ap0), 0.0);
                x = lerp(dot(kUrpAP1RGB2Y, x).xxx, x, 0.96);
                // Stephen Hill's published RRT/ODT rational fit.
                float3 y = (x * (x + 0.0245786) - 0.000090537) /
                           (x * (0.983729 * x + 0.432951) + 0.238081);
                float luminance = dot(kUrpAP1RGB2Y, y);
                if (luminance <= 0.0) return 0.0;
                y *= pow(luminance, 0.9811 - 1.0);
                y = lerp(dot(kUrpAP1RGB2Y, y).xxx, y, 0.93);
                // ACEScg D60 to linear Rec.709 D65, Bradford adaptation.
                return mul(float3x3(
                     1.7050515, -0.6217907, -0.0832584,
                    -0.1302571,  1.1408028, -0.0105485,
                    -0.0240033, -0.1289688,  1.1529717), y);
            }

            float3 ApplyGradingStages(float3 color, float3 lumaWeights)
            {
                // Color Filter
                color = max(color, 0.0) * _ColorFilter.rgb;

                // Split Toning (Adobe gamma 2.2 SoftLight; _SplitToningShadows.w carries balance / 100)
                float3 stShadows = _SplitToningShadows.rgb;
                float3 stHighlights = _SplitToningHighlights.rgb;
                if (any(abs(stShadows - 0.5) > 1e-3) || any(abs(stHighlights - 0.5) > 1e-3))
                {
                    float3 gCol = PositivePow(max(color, 0.0), float3(1.0 / 2.2, 1.0 / 2.2, 1.0 / 2.2));
                    float luma = saturate(dot(saturate(gCol), lumaWeights) + _SplitToningShadows.w);
                    float3 s = lerp(float3(0.5, 0.5, 0.5), stShadows, 1.0 - luma);
                    float3 h = lerp(float3(0.5, 0.5, 0.5), stHighlights, luma);
                    gCol = SoftLight(gCol, s);
                    gCol = SoftLight(gCol, h);
                    color = PositivePow(max(gCol, 0.0), float3(2.2, 2.2, 2.2));
                }

                // Channel Mixer
                color = float3(
                    dot(color, _ChannelMixerRed.rgb),
                    dot(color, _ChannelMixerGreen.rgb),
                    dot(color, _ChannelMixerBlue.rgb));
                color = max(color, 0.0);

                // Shadows, Midtones, Highlights (pre-processed by ColorUtils.PrepareShadowsMidtonesHighlights)
                float3 sha = _Shadows.rgb;
                float3 mid = _Midtones.rgb;
                float3 hi  = _Highlights.rgb;
                if (any(abs(sha - 1.0) > 1e-4) || any(abs(mid - 1.0) > 1e-4) || any(abs(hi - 1.0) > 1e-4))
                {
                    float lum = dot(color, lumaWeights);
                    float shadowsWeight = 1.0 - smoothstep(_ShaHiLimits.x, _ShaHiLimits.y, lum);
                    float highlightsWeight = smoothstep(_ShaHiLimits.z, _ShaHiLimits.w, lum);
                    float midtonesWeight = max(1.0 - shadowsWeight - highlightsWeight, 0.0);
                    color = color * sha * shadowsWeight + color * mid * midtonesWeight + color * hi * highlightsWeight;
                    color = max(color, 0.0);
                }

                // Lift, Gamma, Gain (pre-processed by ColorUtils.PrepareLiftGammaGain; _Gamma.rgb is reciprocal invgamma)
                float3 liftVal = _Lift.rgb;
                float3 invGammaVal = _Gamma.rgb;
                float3 gainVal = _Gain.rgb;
                if (any(abs(liftVal) > 1e-4) || any(abs(invGammaVal - 1.0) > 1e-4) || any(abs(gainVal - 1.0) > 1e-4))
                {
                    color = color * gainVal + liftVal;
                    color = sign(color) * PositivePow(abs(color), invGammaVal);
                    color = max(color, 0.0);
                }

                // Volume curves operate in HSV even at zero hue shift. The RGB
                // round trip preserves the measured floor for near-black channels.
                if (_DefaultCurveHalfTexel > 0.0 || abs(_ColorAdjustmentsParams.z) > 1e-4)
                {
                    float3 hsv = RgbToHsv(max(color, 0.0));
                    hsv.x = RotateHue(hsv.x + _ColorAdjustmentsParams.z, 0.0, 1.0);
                    color = max(HsvToRgb(hsv), 0.0);
                }
                if (abs(_ColorAdjustmentsParams.w - 1.0) > 1e-4)
                {
                    float luma = dot(color, lumaWeights);
                    color = max(lerp(float3(luma, luma, luma), color, _ColorAdjustmentsParams.w), 0.0);
                }
                // Direct users of the builder can omit volume curves entirely.
                float peak = max(color.r, max(color.g, color.b));
                if (_DefaultCurveHalfTexel <= 0.0)
                    return peak > 127.0 ? min(color * (128.0 / (1.0 + peak)), 127.0) : color;

                // The default 128-sample YRGB curves operate on compressed
                // values. Round the filtered curve to binary16 before expanding
                // the common peak. Bright values amplify even one curve ULP.
                float3 uv = color / (1.0 + peak) + _DefaultCurveHalfTexel;
                float3 mapped = float3(
                    SAMPLE_TEXTURE2D_LOD(_DefaultCurve, sampler_DefaultCurve, float2(uv.r, 0.5), 0).r,
                    SAMPLE_TEXTURE2D_LOD(_DefaultCurve, sampler_DefaultCurve, float2(uv.g, 0.5), 0).r,
                    SAMPLE_TEXTURE2D_LOD(_DefaultCurve, sampler_DefaultCurve, float2(uv.b, 0.5), 0).r);
                float3 steps = exp2(max(floor(log2(max(mapped, 1.0 / 32768.0))) - 10.0, -24.0));
                mapped = round(mapped / steps) * steps;
                return mapped / (1.0 - max(mapped.r, max(mapped.g, mapped.b)));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float N = max(_Lut_Params.x, 2.0);
                float invNm1 = 1.0 / (N - 1.0);
                float xIdx = floor(clamp(i.uv.x * (N * N), 0.0, N * N - 1.0));
                float bSlice = floor(xIdx / N);
                float rCoord = xIdx - bSlice * N;
                float gCoord = floor(clamp(i.uv.y * N, 0.0, N - 1.0));
                float3 uvw = saturate(float3(rCoord * invNm1, gCoord * invNm1, bSlice * invNm1));

                float3 color = UrpLogCToLinear(uvw);

                // 1. CIE D-illuminant + Von Kries CAT02 LMS White Balance in linear sRGB
                float3 wb = _ColorBalance.xyz;
                if (any(abs(wb - 1.0) > 1e-5))
                {
                    color = max(UrpLMSToLinear(UrpLinearToLMS(color) * wb), 0.0);
                }

                const float kUrpAcesccMidgray = 0.4135884;

                #if defined(_TONEMAP_ACES)
                    // 2. ACEScc Contrast -> ACEScg Grading -> AP0 -> SDR display
                    // Linear Rec.709 (D65) to AP0 (D60), Bradford adapted.
                    float3 aces = mul(float3x3(
                        0.4397010, 0.3829780, 0.1773350,
                        0.0897923, 0.8134230, 0.0967616,
                        0.0175440, 0.1115440, 0.8707040), color);
                    if (abs(_ColorAdjustmentsParams.y - 1.0) > 1e-4)
                    {
                        // ACEScc encodes a linear toe below 2^-15 before log2.
                        const float toe = 1.0 / 32768.0;
                        float3 logInput = max(aces, .5 * (aces + toe));
                        float3 cc = (log2(logInput) + 9.72) / 17.52;
                        cc = (cc - kUrpAcesccMidgray) * _ColorAdjustmentsParams.y + kUrpAcesccMidgray;
                        float3 expanded = exp2(cc * 17.52 - 9.72);
                        aces = min(expanded, 2.0 * expanded - toe);
                    }
                    float3 acescg = max(mul(AP0ToAP1, aces), 0.0);
                    acescg = ApplyGradingStages(acescg, kUrpAP1RGB2Y);
                    aces = mul(AP1ToAP0, acescg);
                    return half4(DisplayFromACES(aces), 1.0h);
                #else
                    // 2. LogC Contrast -> Linear sRGB Grading -> Optional Neutral Tonemap
                    if (abs(_ColorAdjustmentsParams.y - 1.0) > 1e-4)
                    {
                        float3 logColor = UrpLinearToLogC(max(color, 0.0));
                        logColor = (logColor - kUrpAcesccMidgray) * _ColorAdjustmentsParams.y + kUrpAcesccMidgray;
                        color = UrpLogCToLinear(logColor);
                    }
                    color = ApplyGradingStages(color, float3(0.2126729, 0.7151522, 0.0721750));
                    #if defined(_TONEMAP_NEUTRAL)
                        color = ApplyNeutralTonemap(color);
                    #endif
                #endif

                return half4((half3)max(color, 0.0), 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
