using System;

namespace UnityEngine.Rendering.PostProcessing
{
    public static class ColorUtilities
    {
        const float k_LogCCut = 0.011361f;
        const float k_LogCA = 5.555556f;
        const float k_LogCB = 0.047996f;
        const float k_LogCC = 0.244161f;
        const float k_LogCD = 0.386036f;
        const float k_LogCE = 5.301883f;
        const float k_LogCF = 0.092819f;

        public static float StandardIlluminantY(float x)
        {
            return 2.87f * x - 3f * x * x - 0.27509507f;
        }

        public static Vector3 CIExyToLMS(float x, float y)
        {
            float Y = 1f;
            float X = Y * x / y;
            float Z = Y * (1f - x - y) / y;

            float L = 0.7328f * X + 0.4296f * Y - 0.1624f * Z;
            float M = -0.7036f * X + 1.6975f * Y + 0.0061f * Z;
            float S = 0.0030f * X + 0.0136f * Y + 0.9834f * Z;

            return new Vector3(L, M, S);
        }

        public static Vector3 ComputeColorBalance(float temperature, float tint)
        {
            float t1 = temperature / 60f;
            float t2 = tint / 60f;

            float x = 0.31271f - t1 * (t1 < 0f ? 0.1f : 0.05f);
            float y = StandardIlluminantY(x) + t2 * 0.05f;

            // D65 reference white in CAT02 LMS
            var w1 = new Vector3(0.949237f, 1.03542f, 1.08728f);
            var w2 = CIExyToLMS(x, y);
            return new Vector3(w1.x / w2.x, w1.y / w2.y, w1.z / w2.z);
        }

        public static Vector3 ColorToLift(Vector4 color)
        {
            var s = new Vector3(color.x, color.y, color.z);
            float lum = s.x * 0.2126f + s.y * 0.7152f + s.z * 0.0722f;
            s.x -= lum;
            s.y -= lum;
            s.z -= lum;

            float liftOffset = color.w;
            return new Vector3(s.x + liftOffset, s.y + liftOffset, s.z + liftOffset);
        }

        public static Vector3 ColorToInverseGamma(Vector4 color)
        {
            var s = new Vector3(color.x, color.y, color.z);
            float lum = s.x * 0.2126f + s.y * 0.7152f + s.z * 0.0722f;
            s.x -= lum;
            s.y -= lum;
            s.z -= lum;

            float gammaOffset = color.w + 1f;
            return new Vector3(
                1f / Mathf.Max(s.x + gammaOffset, 1e-3f),
                1f / Mathf.Max(s.y + gammaOffset, 1e-3f),
                1f / Mathf.Max(s.z + gammaOffset, 1e-3f)
            );
        }

        public static Vector3 ColorToGain(Vector4 color)
        {
            var s = new Vector3(color.x, color.y, color.z);
            float lum = s.x * 0.2126f + s.y * 0.7152f + s.z * 0.0722f;
            s.x -= lum;
            s.y -= lum;
            s.z -= lum;

            float gainOffset = color.w + 1f;
            return new Vector3(
                Mathf.Max(s.x + gainOffset, 0f),
                Mathf.Max(s.y + gainOffset, 0f),
                Mathf.Max(s.z + gainOffset, 0f)
            );
        }

        public static float LinearToLogC(float x)
        {
            return k_LogCC * Mathf.Log10(k_LogCA * x + k_LogCB) + k_LogCD;
        }

        public static float LogCToLinear(float x)
        {
            return (Mathf.Pow(10f, (x - k_LogCD) / k_LogCC) - k_LogCB) / k_LogCA;
        }

        public static uint ToHex(Color c)
        {
            return ((uint)(c.a * 255f) << 24)
                 | ((uint)(c.r * 255f) << 16)
                 | ((uint)(c.g * 255f) << 8)
                 | (uint)(c.b * 255f);
        }

        public static Color ToRGBA(uint hex)
        {
            return new Color(
                ((hex >> 16) & 0xFF) / 255f,
                ((hex >> 8) & 0xFF) / 255f,
                (hex & 0xFF) / 255f,
                ((hex >> 24) & 0xFF) / 255f
            );
        }
    }
}
