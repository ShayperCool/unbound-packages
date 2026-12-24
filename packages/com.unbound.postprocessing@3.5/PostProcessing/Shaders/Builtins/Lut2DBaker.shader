Shader "Hidden/PostProcessing/Lut2DBaker"
{
    HLSLINCLUDE
    #include "../StdLib.hlsl"
    #include "../Colors.hlsl"

    TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
    TEXTURE2D_SAMPLER2D(_Curves, sampler_Curves);

    float4 _Lut2D_Params;
    float4 _UserLut2D_Params;
    float3 _ColorBalance;
    float4 _ColorFilter;
    float3 _HueSatCon;
    float _Brightness;
    float3 _ChannelMixerRed;
    float3 _ChannelMixerGreen;
    float3 _ChannelMixerBlue;
    float3 _Lift;
    float3 _InvGamma;
    float3 _Gain;
    float4 _CustomToneCurve;
    float4 _ToeSegmentA;
    float4 _ToeSegmentB;
    float4 _MidSegmentA;
    float4 _MidSegmentB;
    float4 _ShoSegmentA;
    float4 _ShoSegmentB;

    float3 GetLutStripValue(float2 uv, float4 params)
    {
        // params = (size, 0.5/(size*size), 0.5/size, size/(size-1))
        float size = params.x;
        float slice = floor(clamp(uv.x * size, 0.0, size - 1.0));
        float r = (uv.x * size - slice - 0.5 / size) * params.w;
        float g = (uv.y - params.z) * params.w;
        float b = slice / (size - 1.0);
        return saturate(float3(r, g, b));
    }

    float3 ColorGradeCommon(float3 colorLinear)
    {
        // White balance (CAT02 LMS chromatic adaptation)
        colorLinear = WhiteBalance(colorLinear, _ColorBalance);

        // Contrast in LogC space around 18% mid-gray (LinearToLogC(0.18) == 0.391007)
        float3 logColor = LinearToLogC(max(colorLinear, 0.0));
        logColor = (logColor - 0.391007) * _HueSatCon.z + 0.391007;
        colorLinear = LogCToLinear(logColor);

        // Color filter (linear HDR multiply)
        colorLinear *= _ColorFilter.rgb;

        // Channel mixer
        colorLinear = max(float3(
            dot(colorLinear, _ChannelMixerRed),
            dot(colorLinear, _ChannelMixerGreen),
            dot(colorLinear, _ChannelMixerBlue)
        ), 0.0);

        // Lift / Gamma / Gain
        colorLinear = colorLinear * _Gain + _Lift;
        colorLinear = sign(colorLinear) * PositivePow(abs(colorLinear), _InvGamma);

        // Hue shift & HSV secondary curves
        float3 hsv = RgbToHsv(max(colorLinear, 0.0));
        hsv.x = RotateHue(hsv.x + _HueSatCon.x, 0.0, 1.0);
        float sat = hsv.y;
        float4 cH = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(hsv.x, 0.25), 0);
        float hvh = cH.r - 0.5;
        float hvs = cH.g * 2.0;
        float svs = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(sat, 0.25), 0).b * 2.0;
        float lvs = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(saturate(Luminance(colorLinear)), 0.25), 0).a * 2.0;
        hsv.x = RotateHue(hsv.x + hvh, 0.0, 1.0);
        hsv.y = saturate(hsv.y * hvs * svs * lvs);
        colorLinear = HsvToRgb(hsv);

        // Saturation
        float luma = Luminance(colorLinear);
        colorLinear = luma.xxx + _HueSatCon.yyy * (colorLinear - luma.xxx);
        return max(colorLinear, 0.0);
    }

    float4 FragLDR(VaryingsDefault i) : SV_Target
    {
        float3 color = GetLutStripValue(i.texcoord, _Lut2D_Params);
        color = SRGBToLinear(color);
        color = ColorGradeCommon(color);
        color *= max(_Brightness, 0.0);
        color = saturate(LinearToSRGB(color));
        color.r = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(color.r, 0.75), 0).r;
        color.g = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(color.g, 0.75), 0).g;
        color.b = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(color.b, 0.75), 0).b;
        color.r = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(color.r, 0.75), 0).a;
        color.g = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(color.g, 0.75), 0).a;
        color.b = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(color.b, 0.75), 0).a;
        return float4(SRGBToLinear(saturate(color)), 1.0);
    }

    float4 FragLDRFromUserLut(VaryingsDefault i) : SV_Target
    {
        float3 color = GetLutStripValue(i.texcoord, _Lut2D_Params);
        float3 userGraded = ApplyLut2D(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), color, _UserLut2D_Params.xyz);
        color = lerp(color, userGraded, _UserLut2D_Params.w);
        color = SRGBToLinear(color);
        color = ColorGradeCommon(color);
        color *= max(_Brightness, 0.0);
        color = saturate(LinearToSRGB(color));
        color.r = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(color.r, 0.75), 0).r;
        color.g = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(color.g, 0.75), 0).g;
        color.b = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(color.b, 0.75), 0).b;
        color.r = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(color.r, 0.75), 0).a;
        color.g = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(color.g, 0.75), 0).a;
        color.b = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(color.b, 0.75), 0).a;
        return float4(SRGBToLinear(saturate(color)), 1.0);
    }

    float4 FragHDR(VaryingsDefault i) : SV_Target
    {
        float3 colorLog = GetLutStripValue(i.texcoord, _Lut2D_Params);
        float3 colorLinear = LogCToLinear(colorLog);

    #if defined(TONEMAPPING_ACES)
        // Standard HDR ACES grading order: WhiteBalance -> ColorFilter -> ChannelMixer -> Lift/Gamma/Gain
        // -> ACEScg/ACEScc Contrast (pivot 0.4135884) -> HSV/Curves -> Saturation -> AMPAS ACES 1.0.3 RRT+ODT
        colorLinear = WhiteBalance(colorLinear, _ColorBalance);
        colorLinear *= max(_ColorFilter.rgb, 0.0);
        colorLinear = max(float3(
            dot(colorLinear, _ChannelMixerRed),
            dot(colorLinear, _ChannelMixerGreen),
            dot(colorLinear, _ChannelMixerBlue)
        ), 0.0);
        colorLinear = colorLinear * _Gain + _Lift;
        colorLinear = sign(colorLinear) * PositivePow(abs(colorLinear), _InvGamma);
        float3 colorAces = LinearSRGBToAP1(max(colorLinear, 0.0));
        float3 acescc = LinearToACEScc(colorAces);
        acescc = (acescc - 0.4135884) * _HueSatCon.z + 0.4135884;
        colorAces = ACESccToLinear(acescc);
        float3 hsv = RgbToHsv(max(colorAces, 0.0));
        hsv.x = RotateHue(hsv.x + _HueSatCon.x, 0.0, 1.0);
        float sat = hsv.y;
        float4 cH = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(hsv.x, 0.25), 0);
        hsv.x = RotateHue(hsv.x + (cH.r - 0.5), 0.0, 1.0);
        float hvs = cH.g * 2.0;
        float svs = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(sat, 0.25), 0).b * 2.0;
        float lvs = SAMPLE_TEXTURE2D_LOD(_Curves, sampler_Curves, float2(saturate(dot(colorAces, k_AP1_RGB2Y)), 0.25), 0).a * 2.0;
        hsv.y = saturate(hsv.y * hvs * svs * lvs);
        colorAces = HsvToRgb(hsv);
        float lumaAces = dot(colorAces, k_AP1_RGB2Y);
        colorAces = max(lumaAces.xxx + _HueSatCon.yyy * (colorAces - lumaAces.xxx), 0.0);
        colorLinear = AcesTonemapAP0(AP1ToAP0(colorAces));
    #else
        colorLinear = ColorGradeCommon(colorLinear);
        #if defined(TONEMAPPING_NEUTRAL)
            colorLinear = NeutralTonemap(colorLinear);
        #elif defined(TONEMAPPING_CUSTOM)
            colorLinear = CustomTonemap(colorLinear, _CustomToneCurve, _ToeSegmentA, _ToeSegmentB, _MidSegmentA, _MidSegmentB, _ShoSegmentA, _ShoSegmentB);
        #endif
    #endif

        return float4(SafeHDR(colorLinear), 1.0);
    }
    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragLDR
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragHDR
            #pragma multi_compile __ TONEMAPPING_ACES TONEMAPPING_CUSTOM TONEMAPPING_NEUTRAL
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragLDRFromUserLut
            ENDHLSL
        }
    }
}
