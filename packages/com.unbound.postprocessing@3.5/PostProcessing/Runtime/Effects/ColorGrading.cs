using System;

namespace UnityEngine.Rendering.PostProcessing
{
    public enum GradingMode
    {
        LowDefinitionRange = 0,
        HighDefinitionRange = 1,
        External = 2
    }

    public enum Tonemapper
    {
        None = 0,
        Neutral = 1,
        ACES = 2,
        Custom = 3
    }

    [Serializable]
    public sealed class GradingModeParameter : ParameterOverride<GradingMode>
    {
    }

    [Serializable]
    public sealed class TonemapperParameter : ParameterOverride<Tonemapper>
    {
    }

    [Serializable]
    [PostProcess(typeof(ColorGradingRenderer), "Unity/Color Grading", true)]
    public sealed class ColorGrading : PostProcessEffectSettings
    {
        [DisplayName("Mode")]
        [Tooltip("Select a color grading mode that fits your dynamic range and workflow. Use HDR if your camera is set to render in HDR and your target platform supports it. Use LDR for low-end mobiles or devices that don't support HDR. Use External if you prefer authoring a Log LUT in an external software.")]
        public GradingModeParameter gradingMode = new GradingModeParameter { value = GradingMode.HighDefinitionRange };

        [DisplayName("Lookup Texture")]
        [Tooltip("A custom 3D log-encoded texture.")]
        public TextureParameter externalLut = new TextureParameter { value = null };

        [DisplayName("Mode")]
        [Tooltip("Select a tonemapping algorithm to use at the end of the color grading process.")]
        public TonemapperParameter tonemapper = new TonemapperParameter { value = Tonemapper.None };

        [DisplayName("Toe Strength")]
        [Range(0f, 1f)]
        [Tooltip("Affects the transition between the toe and the mid section of the curve. A value of 0 means no toe, a value of 1 means a very hard transition.")]
        public FloatParameter toneCurveToeStrength = new FloatParameter { value = 0f };

        [DisplayName("Toe Length")]
        [Range(0f, 1f)]
        [Tooltip("Affects how much of the dynamic range is in the toe. With a small value, the toe will be very short and quickly transition into the linear section, with a larger value, the toe will be longer.")]
        public FloatParameter toneCurveToeLength = new FloatParameter { value = 0.5f };

        [DisplayName("Shoulder Strength")]
        [Range(0f, 1f)]
        [Tooltip("Affects the transition between the mid section and the shoulder of the curve. A value of 0 means no shoulder, a value of 1 means a very hard transition.")]
        public FloatParameter toneCurveShoulderStrength = new FloatParameter { value = 0f };

        [DisplayName("Shoulder Length")]
        [Min(0f)]
        [Tooltip("Affects how many F-stops (EV) to add to the dynamic range of the curve.")]
        public FloatParameter toneCurveShoulderLength = new FloatParameter { value = 0.5f };

        [DisplayName("Shoulder Angle")]
        [Range(0f, 1f)]
        [Tooltip("Affects how much overshoot to add to the shoulder.")]
        public FloatParameter toneCurveShoulderAngle = new FloatParameter { value = 0f };

        [DisplayName("Gamma")]
        [Min(0.001f)]
        [Tooltip("Applies a gamma function to the curve.")]
        public FloatParameter toneCurveGamma = new FloatParameter { value = 1f };

        [DisplayName("Lookup Texture")]
        [Tooltip("Custom lookup texture (strip format, for example 256x16) to apply before the rest of the color grading operators. If none is provided, a neutral one will be generated internally.")]
        public TextureParameter ldrLut = new TextureParameter { value = null, defaultState = TextureParameterDefault.Lut2D };

        [DisplayName("Contribution")]
        [Range(0f, 1f)]
        [Tooltip("How much of the lookup texture will contribute to the color grading effect.")]
        public FloatParameter ldrLutContribution = new FloatParameter { value = 1f };

        [DisplayName("Temperature")]
        [Range(-100f, 100f)]
        [Tooltip("Sets the white balance to a custom color temperature.")]
        public FloatParameter temperature = new FloatParameter { value = 0f };

        [DisplayName("Tint")]
        [Range(-100f, 100f)]
        [Tooltip("Sets the white balance to compensate for a green or magenta tint.")]
        public FloatParameter tint = new FloatParameter { value = 0f };

        [DisplayName("Color Filter")]
        [ColorUsage(false, true)]
        [Tooltip("Tint the render by multiplying a color.")]
        public ColorParameter colorFilter = new ColorParameter { value = Color.white };

        [DisplayName("Hue Shift")]
        [Range(-180f, 180f)]
        [Tooltip("Shift the hue of all colors.")]
        public FloatParameter hueShift = new FloatParameter { value = 0f };

        [DisplayName("Saturation")]
        [Range(-100f, 100f)]
        [Tooltip("Pushes the intensity of all colors.")]
        public FloatParameter saturation = new FloatParameter { value = 0f };

        [DisplayName("Brightness")]
        [Range(-100f, 100f)]
        [Tooltip("Makes the image brighter or darker.")]
        public FloatParameter brightness = new FloatParameter { value = 0f };

        [DisplayName("Post-exposure (EV)")]
        [Tooltip("Adjusts the overall exposure of the scene in EV units. This is applied after the HDR effect and right before tonemapping so it won't affect previous effects in the chain.")]
        public FloatParameter postExposure = new FloatParameter { value = 0f };

        [DisplayName("Contrast")]
        [Range(-100f, 100f)]
        [Tooltip("Expands or shrinks the overall range of tonal values.")]
        public FloatParameter contrast = new FloatParameter { value = 0f };

        [DisplayName("Red")]
        [Range(-200f, 200f)]
        [Tooltip("Modify influence of the red channel in the overall mix.")]
        public FloatParameter mixerRedOutRedIn = new FloatParameter { value = 100f };

        [DisplayName("Green")]
        [Range(-200f, 200f)]
        [Tooltip("Modify influence of the green channel in the overall mix.")]
        public FloatParameter mixerRedOutGreenIn = new FloatParameter { value = 0f };

        [DisplayName("Blue")]
        [Range(-200f, 200f)]
        [Tooltip("Modify influence of the blue channel in the overall mix.")]
        public FloatParameter mixerRedOutBlueIn = new FloatParameter { value = 0f };

        [DisplayName("Red")]
        [Range(-200f, 200f)]
        [Tooltip("Modify influence of the red channel in the overall mix.")]
        public FloatParameter mixerGreenOutRedIn = new FloatParameter { value = 0f };

        [DisplayName("Green")]
        [Range(-200f, 200f)]
        [Tooltip("Modify influence of the green channel in the overall mix.")]
        public FloatParameter mixerGreenOutGreenIn = new FloatParameter { value = 100f };

        [DisplayName("Blue")]
        [Range(-200f, 200f)]
        [Tooltip("Modify influence of the blue channel in the overall mix.")]
        public FloatParameter mixerGreenOutBlueIn = new FloatParameter { value = 0f };

        [DisplayName("Red")]
        [Range(-200f, 200f)]
        [Tooltip("Modify influence of the red channel in the overall mix.")]
        public FloatParameter mixerBlueOutRedIn = new FloatParameter { value = 0f };

        [DisplayName("Green")]
        [Range(-200f, 200f)]
        [Tooltip("Modify influence of the green channel in the overall mix.")]
        public FloatParameter mixerBlueOutGreenIn = new FloatParameter { value = 0f };

        [DisplayName("Blue")]
        [Range(-200f, 200f)]
        [Tooltip("Modify influence of the blue channel in the overall mix.")]
        public FloatParameter mixerBlueOutBlueIn = new FloatParameter { value = 100f };

        [DisplayName("Lift")]
        [Trackball(TrackballAttribute.Mode.Lift)]
        [Tooltip("Controls the darkest portions of the render.")]
        public Vector4Parameter lift = new Vector4Parameter { value = new Vector4(1f, 1f, 1f, 0f) };

        [DisplayName("Gamma")]
        [Trackball(TrackballAttribute.Mode.Gamma)]
        [Tooltip("Power function that controls mid-range tones.")]
        public Vector4Parameter gamma = new Vector4Parameter { value = new Vector4(1f, 1f, 1f, 0f) };

        [DisplayName("Gain")]
        [Trackball(TrackballAttribute.Mode.Gain)]
        [Tooltip("Controls the lightest portions of the render.")]
        public Vector4Parameter gain = new Vector4Parameter { value = new Vector4(1f, 1f, 1f, 0f) };

        public SplineParameter masterCurve = new SplineParameter { value = new Spline(new AnimationCurve(new Keyframe(0f, 0f, 1f, 1f), new Keyframe(1f, 1f, 1f, 1f)), 0f, false, new Vector2(0f, 1f)) };
        public SplineParameter redCurve = new SplineParameter { value = new Spline(new AnimationCurve(new Keyframe(0f, 0f, 1f, 1f), new Keyframe(1f, 1f, 1f, 1f)), 0f, false, new Vector2(0f, 1f)) };
        public SplineParameter greenCurve = new SplineParameter { value = new Spline(new AnimationCurve(new Keyframe(0f, 0f, 1f, 1f), new Keyframe(1f, 1f, 1f, 1f)), 0f, false, new Vector2(0f, 1f)) };
        public SplineParameter blueCurve = new SplineParameter { value = new Spline(new AnimationCurve(new Keyframe(0f, 0f, 1f, 1f), new Keyframe(1f, 1f, 1f, 1f)), 0f, false, new Vector2(0f, 1f)) };

        public SplineParameter hueVsHueCurve = new SplineParameter { value = new Spline(new AnimationCurve(), 0.5f, true, new Vector2(0f, 1f)) };
        public SplineParameter hueVsSatCurve = new SplineParameter { value = new Spline(new AnimationCurve(), 0.5f, true, new Vector2(0f, 1f)) };
        public SplineParameter satVsSatCurve = new SplineParameter { value = new Spline(new AnimationCurve(), 0.5f, false, new Vector2(0f, 1f)) };
        public SplineParameter lumVsSatCurve = new SplineParameter { value = new Spline(new AnimationCurve(), 0.5f, false, new Vector2(0f, 1f)) };

        public override bool IsEnabledAndSupported(PostProcessRenderContext context)
        {
            if (gradingMode.value == GradingMode.External)
            {
                if (!SystemInfo.supports3DTextures || externalLut.value == null)
                    return false;
            }
            return enabled.value;
        }
    }

    sealed class ColorGradingRenderer : PostProcessEffectRenderer<ColorGrading>
    {
        Texture2D m_GradingCurves;
        readonly Color[] m_Pixels = new Color[Spline.k_Precision * 2];

        RenderTexture m_InternalLdrLut;
        const int k_Lut2DSize = 32;

        readonly HableCurve m_HableCurve = new HableCurve();

        public override void Render(PostProcessRenderContext context)
        {
            var gradingMode = settings.gradingMode.value;
            if (gradingMode == GradingMode.External)
                RenderExternalPipeline3D(context);
            else if (gradingMode == GradingMode.HighDefinitionRange)
                RenderHDRPipeline2D(context);
            else
                RenderLDRPipeline2D(context);
        }

        void RenderExternalPipeline3D(PostProcessRenderContext context)
        {
            var lut = settings.externalLut.value;
            if (lut == null)
                return;

            var uberSheet = context.uberSheet;
            uberSheet.EnableKeyword("COLOR_GRADING_HDR_3D");
            uberSheet.properties.SetTexture(ShaderIDs.Lut3D, lut);
            uberSheet.properties.SetVector(ShaderIDs.Lut3D_Params, new Vector2(1f / lut.width, lut.width - 1f));
            uberSheet.properties.SetFloat(ShaderIDs.PostExposure, RuntimeUtilities.Exp2(settings.postExposure.value));
            context.logLut = lut;
        }

        void RenderHDRPipeline2D(PostProcessRenderContext context)
        {
            CheckInternalStripLut();

            var sheet = context.propertySheets.Get(context.resources.shaders.lut2DBaker);
            sheet.ClearKeywords();
            sheet.properties.SetVector(ShaderIDs.Lut2D_Params, new Vector4(k_Lut2DSize, 0.5f / (k_Lut2DSize * k_Lut2DSize), 0.5f / k_Lut2DSize, k_Lut2DSize / (k_Lut2DSize - 1f)));

            var colorBalance = ColorUtilities.ComputeColorBalance(settings.temperature.value, settings.tint.value);
            sheet.properties.SetVector(ShaderIDs.ColorBalance, colorBalance);
            sheet.properties.SetVector(ShaderIDs.ColorFilter, settings.colorFilter.value.linear);

            float hue = settings.hueShift.value / 360f;
            float sat = settings.saturation.value / 100f + 1f;
            float con = settings.contrast.value / 100f + 1f;
            sheet.properties.SetVector(ShaderIDs.HueSatCon, new Vector3(hue, sat, con));

            var channelMixerR = new Vector3(settings.mixerRedOutRedIn, settings.mixerRedOutGreenIn, settings.mixerRedOutBlueIn);
            var channelMixerG = new Vector3(settings.mixerGreenOutRedIn, settings.mixerGreenOutGreenIn, settings.mixerGreenOutBlueIn);
            var channelMixerB = new Vector3(settings.mixerBlueOutRedIn, settings.mixerBlueOutGreenIn, settings.mixerBlueOutBlueIn);
            sheet.properties.SetVector(ShaderIDs.ChannelMixerRed, channelMixerR / 100f);
            sheet.properties.SetVector(ShaderIDs.ChannelMixerGreen, channelMixerG / 100f);
            sheet.properties.SetVector(ShaderIDs.ChannelMixerBlue, channelMixerB / 100f);

            sheet.properties.SetVector(ShaderIDs.Lift, ColorUtilities.ColorToLift(settings.lift.value));
            sheet.properties.SetVector(ShaderIDs.InvGamma, ColorUtilities.ColorToInverseGamma(settings.gamma.value));
            sheet.properties.SetVector(ShaderIDs.Gain, ColorUtilities.ColorToGain(settings.gain.value));

            sheet.properties.SetTexture(ShaderIDs.Curves, GetCurveTexture(true));

            var tonemapper = settings.tonemapper.value;
            if (tonemapper == Tonemapper.Custom)
            {
                sheet.EnableKeyword("TONEMAPPING_CUSTOM");
                m_HableCurve.Init(
                    settings.toneCurveToeStrength.value,
                    settings.toneCurveToeLength.value,
                    settings.toneCurveShoulderStrength.value,
                    settings.toneCurveShoulderLength.value,
                    settings.toneCurveShoulderAngle.value,
                    settings.toneCurveGamma.value
                );
                sheet.properties.SetVector(ShaderIDs.CustomToneCurve, m_HableCurve.uniforms.curve);
                sheet.properties.SetVector(ShaderIDs.ToeSegmentA, m_HableCurve.uniforms.toeSegmentA);
                sheet.properties.SetVector(ShaderIDs.ToeSegmentB, m_HableCurve.uniforms.toeSegmentB);
                sheet.properties.SetVector(ShaderIDs.MidSegmentA, m_HableCurve.uniforms.midSegmentA);
                sheet.properties.SetVector(ShaderIDs.MidSegmentB, m_HableCurve.uniforms.midSegmentB);
                sheet.properties.SetVector(ShaderIDs.ShoSegmentA, m_HableCurve.uniforms.shoSegmentA);
                sheet.properties.SetVector(ShaderIDs.ShoSegmentB, m_HableCurve.uniforms.shoSegmentB);
            }
            else if (tonemapper == Tonemapper.ACES)
            {
                sheet.EnableKeyword("TONEMAPPING_ACES");
            }
            else if (tonemapper == Tonemapper.Neutral)
            {
                sheet.EnableKeyword("TONEMAPPING_NEUTRAL");
            }

            var cmd = context.command;
            cmd.BeginSample("HdrColorGradingLut2D");
            cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, m_InternalLdrLut, sheet, 1);
            cmd.EndSample("HdrColorGradingLut2D");

            var uberSheet = context.uberSheet;
            uberSheet.EnableKeyword("COLOR_GRADING_HDR_2D");
            uberSheet.properties.SetVector(ShaderIDs.Lut2D_Params, new Vector3(1f / m_InternalLdrLut.width, 1f / m_InternalLdrLut.height, m_InternalLdrLut.height - 1f));
            uberSheet.properties.SetTexture(ShaderIDs.Lut2D, m_InternalLdrLut);
            uberSheet.properties.SetFloat(ShaderIDs.PostExposure, RuntimeUtilities.Exp2(settings.postExposure.value));
        }

        void RenderLDRPipeline2D(PostProcessRenderContext context)
        {
            CheckInternalStripLut();

            var sheet = context.propertySheets.Get(context.resources.shaders.lut2DBaker);
            sheet.ClearKeywords();
            sheet.properties.SetVector(ShaderIDs.Lut2D_Params, new Vector4(k_Lut2DSize, 0.5f / (k_Lut2DSize * k_Lut2DSize), 0.5f / k_Lut2DSize, k_Lut2DSize / (k_Lut2DSize - 1f)));

            var colorBalance = ColorUtilities.ComputeColorBalance(settings.temperature.value, settings.tint.value);
            sheet.properties.SetVector(ShaderIDs.ColorBalance, colorBalance);
            sheet.properties.SetVector(ShaderIDs.ColorFilter, settings.colorFilter.value.linear);

            float hue = settings.hueShift.value / 360f;
            float sat = settings.saturation.value / 100f + 1f;
            float con = settings.contrast.value / 100f + 1f;
            sheet.properties.SetVector(ShaderIDs.HueSatCon, new Vector3(hue, sat, con));
            sheet.properties.SetFloat(ShaderIDs.Brightness, (settings.brightness.value + 100f) / 100f);

            var channelMixerR = new Vector3(settings.mixerRedOutRedIn, settings.mixerRedOutGreenIn, settings.mixerRedOutBlueIn);
            var channelMixerG = new Vector3(settings.mixerGreenOutRedIn, settings.mixerGreenOutGreenIn, settings.mixerGreenOutBlueIn);
            var channelMixerB = new Vector3(settings.mixerBlueOutRedIn, settings.mixerBlueOutGreenIn, settings.mixerBlueOutBlueIn);
            sheet.properties.SetVector(ShaderIDs.ChannelMixerRed, channelMixerR / 100f);
            sheet.properties.SetVector(ShaderIDs.ChannelMixerGreen, channelMixerG / 100f);
            sheet.properties.SetVector(ShaderIDs.ChannelMixerBlue, channelMixerB / 100f);

            sheet.properties.SetVector(ShaderIDs.Lift, ColorUtilities.ColorToLift(settings.lift.value));
            sheet.properties.SetVector(ShaderIDs.InvGamma, ColorUtilities.ColorToInverseGamma(settings.gamma.value));
            sheet.properties.SetVector(ShaderIDs.Gain, ColorUtilities.ColorToGain(settings.gain.value));
            sheet.properties.SetTexture(ShaderIDs.Curves, GetCurveTexture(false));

            var cmd = context.command;
            cmd.BeginSample("LdrColorGradingLut2D");
            var userLut = settings.ldrLut.value;
            if (userLut == null)
                cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, m_InternalLdrLut, sheet, 0);
            else
            {
                sheet.properties.SetVector(ShaderIDs.UserLut2D_Params, new Vector4(1f / userLut.width, 1f / userLut.height, userLut.height - 1f, settings.ldrLutContribution.value));
                cmd.BlitFullscreenTriangle(userLut, m_InternalLdrLut, sheet, 2);
            }
            cmd.EndSample("LdrColorGradingLut2D");

            var uberSheet = context.uberSheet;
            uberSheet.EnableKeyword("COLOR_GRADING_LDR_2D");
            uberSheet.properties.SetVector(ShaderIDs.Lut2D_Params, new Vector3(1f / m_InternalLdrLut.width, 1f / m_InternalLdrLut.height, m_InternalLdrLut.height - 1f));
            uberSheet.properties.SetTexture(ShaderIDs.Lut2D, m_InternalLdrLut);
        }

        void CheckInternalStripLut()
        {
            if (m_InternalLdrLut == null || !m_InternalLdrLut.IsCreated())
            {
                RuntimeUtilities.Destroy(m_InternalLdrLut);
                var format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
                    ? RenderTextureFormat.ARGBHalf
                    : RenderTextureFormat.ARGB32;
                m_InternalLdrLut = new RenderTexture(k_Lut2DSize * k_Lut2DSize, k_Lut2DSize, 0, format, RenderTextureReadWrite.Linear)
                {
                    name = "Color Grading Strip Lut",
                    hideFlags = HideFlags.DontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    anisoLevel = 0,
                    autoGenerateMips = false,
                    useMipMap = false
                };
                m_InternalLdrLut.Create();
            }
        }

        Texture2D GetCurveTexture(bool hdr)
        {
            if (m_GradingCurves == null)
            {
                var format = SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf) ? TextureFormat.RGBAHalf : TextureFormat.RGBA32;
                m_GradingCurves = new Texture2D(Spline.k_Precision, 2, format, false, true)
                {
                    name = "Internal Curves Texture",
                    hideFlags = HideFlags.DontSave,
                    anisoLevel = 0,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
            }

            int frame = Time.renderedFrameCount;
            var hueVsHue = settings.hueVsHueCurve.value;
            var hueVsSat = settings.hueVsSatCurve.value;
            var satVsSat = settings.satVsSatCurve.value;
            var lumVsSat = settings.lumVsSatCurve.value;
            var master = settings.masterCurve.value;
            var red = settings.redCurve.value;
            var green = settings.greenCurve.value;
            var blue = settings.blueCurve.value;

            hueVsHue?.Cache(frame);
            hueVsSat?.Cache(frame);
            satVsSat?.Cache(frame);
            lumVsSat?.Cache(frame);
            if (!hdr)
            {
                master?.Cache(frame);
                red?.Cache(frame);
                green?.Cache(frame);
                blue?.Cache(frame);
            }

            for (int i = 0; i < Spline.k_Precision; i++)
            {
                float x = hueVsHue != null && hueVsHue.cachedData != null ? hueVsHue.cachedData[i] : 0.5f;
                float y = hueVsSat != null && hueVsSat.cachedData != null ? hueVsSat.cachedData[i] : 0.5f;
                float z = satVsSat != null && satVsSat.cachedData != null ? satVsSat.cachedData[i] : 0.5f;
                float w = lumVsSat != null && lumVsSat.cachedData != null ? lumVsSat.cachedData[i] : 0.5f;
                m_Pixels[i] = new Color(x, y, z, w);

                if (!hdr)
                {
                    float m = master != null && master.cachedData != null ? master.cachedData[i] : (float)i * Spline.k_Step;
                    float r = red != null && red.cachedData != null ? red.cachedData[i] : (float)i * Spline.k_Step;
                    float g = green != null && green.cachedData != null ? green.cachedData[i] : (float)i * Spline.k_Step;
                    float b = blue != null && blue.cachedData != null ? blue.cachedData[i] : (float)i * Spline.k_Step;
                    m_Pixels[i + Spline.k_Precision] = new Color(r, g, b, m);
                }
                else
                {
                    float id = (float)i * Spline.k_Step;
                    m_Pixels[i + Spline.k_Precision] = new Color(id, id, id, id);
                }
            }

            m_GradingCurves.SetPixels(m_Pixels);
            m_GradingCurves.Apply(false, false);
            return m_GradingCurves;
        }

        public override void Release()
        {
            RuntimeUtilities.Destroy(m_InternalLdrLut);
            m_InternalLdrLut = null;
            RuntimeUtilities.Destroy(m_GradingCurves);
            m_GradingCurves = null;
        }
    }
}
