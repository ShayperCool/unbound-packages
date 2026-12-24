// Clean-room ColorUtils implementation for com.unbound.render-pipelines.core@17.0.
// Implements CIE D-illuminant / CAT02 Von Kries LMS chromatic adaptation, ISO 2720 EV100 exposure,
// and standard post-processing color grading trackball helpers.
using System;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public static partial class ColorUtils
    {
        public static float s_LightMeterCalibrationConstant = 12.5f;
        public static float s_LensAttenuation = 0.65f;

        public static float lensImperfectionExposureScale => 78.0f / (100.0f * s_LensAttenuation);

        // CIE Standard Illuminant D chromaticity y(x)
        public static float StandardIlluminantY(float x)
        {
            return 2.87f * x - 3.0f * x * x - 0.27509507f;
        }

        // Convert CIE 1931 (x, y) chromaticity (Y = 1) to CAT02 LMS cone responses
        public static Vector3 CIExyToLMS(float x, float y)
        {
            float Y = 1.0f;
            float X = Y * x / y;
            float Z = Y * (1.0f - x - y) / y;

            float L =  0.7328f * X + 0.4296f * Y - 0.1624f * Z;
            float M = -0.7036f * X + 1.6975f * Y + 0.0061f * Z;
            float S =  0.0030f * X + 0.0136f * Y + 0.9834f * Z;

            return new Vector3(L, M, S);
        }

        // Compute Von Kries LMS white-balance multipliers from temperature & tint in [-100, 100]
        public static Vector3 ColorBalanceToLMSCoeffs(float temperature, float tint)
        {
            float t1 = temperature / 65.0f;
            float t2 = tint / 65.0f;

            float x = 0.31271f - t1 * (t1 < 0.0f ? 0.1f : 0.05f);
            float y = StandardIlluminantY(x) + t2 * 0.05f;

            // D65 reference white in CAT02 LMS space
            var w1 = new Vector3(0.949237f, 1.03542f, 1.08728f);
            var w2 = CIExyToLMS(x, y);
            return new Vector3(w1.x / w2.x, w1.y / w2.y, w1.z / w2.z);
        }

        public static (Vector4, Vector4) PrepareSplitToning(in Vector4 inShadows, in Vector4 inHighlights, float balance)
        {
            Vector4 shadows = inShadows;
            Vector4 highlights = inHighlights;
            shadows.w = balance / 100.0f;
            highlights.w = 0.0f;
            return (shadows, highlights);
        }

        public static (Vector4, Vector4, Vector4) PrepareLiftGammaGain(in Vector4 inLift, in Vector4 inGamma, in Vector4 inGain)
        {
            Vector4 lift = inLift;
            lift.x = Mathf.Max(lift.x, 0.0f);
            lift.y = Mathf.Max(lift.y, 0.0f);
            lift.z = Mathf.Max(lift.z, 0.0f);
            float lumLift = lift.x * 0.2126729f + lift.y * 0.7151522f + lift.z * 0.0721750f;
            lift = new Vector4(
                (lift.x - lumLift) * 0.2f + lift.w,
                (lift.y - lumLift) * 0.2f + lift.w,
                (lift.z - lumLift) * 0.2f + lift.w,
                0.0f
            );

            Vector4 gamma = inGamma;
            gamma.x = Mathf.Max(gamma.x, 0.0f);
            gamma.y = Mathf.Max(gamma.y, 0.0f);
            gamma.z = Mathf.Max(gamma.z, 0.0f);
            float lumGamma = gamma.x * 0.2126729f + gamma.y * 0.7151522f + gamma.z * 0.0721750f;
            float gw = gamma.w * 0.5f + 1.0f;
            gamma = new Vector4(
                1.0f / Mathf.Max((gamma.x - lumGamma) * 0.8f + gw, 0.01f),
                1.0f / Mathf.Max((gamma.y - lumGamma) * 0.8f + gw, 0.01f),
                1.0f / Mathf.Max((gamma.z - lumGamma) * 0.8f + gw, 0.01f),
                0.0f
            );

            Vector4 gain = inGain;
            gain.x = Mathf.Max(gain.x, 0.0f);
            gain.y = Mathf.Max(gain.y, 0.0f);
            gain.z = Mathf.Max(gain.z, 0.0f);
            float lumGain = gain.x * 0.2126729f + gain.y * 0.7151522f + gain.z * 0.0721750f;
            float kw = gain.w + 1.0f;
            gain = new Vector4(
                Mathf.Max((gain.x - lumGain) * 0.8f + kw, 0.0f),
                Mathf.Max((gain.y - lumGain) * 0.8f + kw, 0.0f),
                Mathf.Max((gain.z - lumGain) * 0.8f + kw, 0.0f),
                0.0f
            );

            return (lift, gamma, gain);
        }

        public static (Vector4, Vector4, Vector4) PrepareShadowsMidtonesHighlights(in Vector4 inShadows, in Vector4 inMidtones, in Vector4 inHighlights)
        {
            Vector4 shadows = inShadows;
            shadows.x = Mathf.Max(shadows.x, 0.0f);
            shadows.y = Mathf.Max(shadows.y, 0.0f);
            shadows.z = Mathf.Max(shadows.z, 0.0f);
            float lumS = shadows.x * 0.2126729f + shadows.y * 0.7151522f + shadows.z * 0.0721750f;
            float sw = shadows.w * (Mathf.Sign(shadows.w) < 0.0f ? 0.5f : 1.0f);
            shadows = new Vector4(
                Mathf.Max((shadows.x - lumS) + 1.0f + sw, 0.0f),
                Mathf.Max((shadows.y - lumS) + 1.0f + sw, 0.0f),
                Mathf.Max((shadows.z - lumS) + 1.0f + sw, 0.0f),
                0.0f
            );

            Vector4 midtones = inMidtones;
            midtones.x = Mathf.Max(midtones.x, 0.0f);
            midtones.y = Mathf.Max(midtones.y, 0.0f);
            midtones.z = Mathf.Max(midtones.z, 0.0f);
            float lumM = midtones.x * 0.2126729f + midtones.y * 0.7151522f + midtones.z * 0.0721750f;
            float mw = midtones.w * (Mathf.Sign(midtones.w) < 0.0f ? 0.5f : 1.0f);
            midtones = new Vector4(
                Mathf.Max((midtones.x - lumM) + 1.0f + mw, 0.0f),
                Mathf.Max((midtones.y - lumM) + 1.0f + mw, 0.0f),
                Mathf.Max((midtones.z - lumM) + 1.0f + mw, 0.0f),
                0.0f
            );

            Vector4 highlights = inHighlights;
            highlights.x = Mathf.Max(highlights.x, 0.0f);
            highlights.y = Mathf.Max(highlights.y, 0.0f);
            highlights.z = Mathf.Max(highlights.z, 0.0f);
            float lumH = highlights.x * 0.2126729f + highlights.y * 0.7151522f + highlights.z * 0.0721750f;
            float hw = highlights.w * (Mathf.Sign(highlights.w) < 0.0f ? 0.5f : 1.0f);
            highlights = new Vector4(
                Mathf.Max((highlights.x - lumH) + 1.0f + hw, 0.0f),
                Mathf.Max((highlights.y - lumH) + 1.0f + hw, 0.0f),
                Mathf.Max((highlights.z - lumH) + 1.0f + hw, 0.0f),
                0.0f
            );

            return (shadows, midtones, highlights);
        }

        public static float Luminance(in Color color)
        {
            return color.r * 0.2126729f + color.g * 0.7151522f + color.b * 0.0721750f;
        }

        public static float ComputeEV100(float aperture, float shutterSpeed, float ISO)
        {
            return Mathf.Log((aperture * aperture) / Mathf.Max(shutterSpeed, 1e-6f) * 100.0f / Mathf.Max(ISO, 1e-6f), 2.0f);
        }

        public static float ConvertEV100ToExposure(float EV100)
        {
            float maxLuminance = lensImperfectionExposureScale * Mathf.Pow(2.0f, EV100);
            return 1.0f / Mathf.Max(maxLuminance, 1e-6f);
        }

        public static float ConvertExposureToEV100(float exposure)
        {
            return Mathf.Log(1.0f / Mathf.Max(lensImperfectionExposureScale * exposure, 1e-6f), 2.0f);
        }

        public static float ComputeEV100FromAvgLuminance(float avgLuminance)
        {
            float K = s_LightMeterCalibrationConstant;
            return Mathf.Log(Mathf.Max(avgLuminance, 1e-6f) * 100.0f / K, 2.0f);
        }

        public static float ComputeISO(float aperture, float shutterSpeed, float targetEV100)
        {
            return (aperture * aperture * 100.0f) / (Mathf.Max(shutterSpeed, 1e-6f) * Mathf.Pow(2.0f, targetEV100));
        }

        public static uint ToHex(Color c)
        {
            uint r = (uint)Mathf.Clamp(Mathf.RoundToInt(c.r * 255.0f), 0, 255);
            uint g = (uint)Mathf.Clamp(Mathf.RoundToInt(c.g * 255.0f), 0, 255);
            uint b = (uint)Mathf.Clamp(Mathf.RoundToInt(c.b * 255.0f), 0, 255);
            uint a = (uint)Mathf.Clamp(Mathf.RoundToInt(c.a * 255.0f), 0, 255);
            return (r << 24) | (g << 16) | (b << 8) | a;
        }

        public static Color ToRGBA(uint hex)
        {
            return new Color(
                ((hex >> 24) & 0xFFu) / 255.0f,
                ((hex >> 16) & 0xFFu) / 255.0f,
                ((hex >> 8)  & 0xFFu) / 255.0f,
                ( hex        & 0xFFu) / 255.0f
            );
        }
    }
}
