// Clean-room FidelityFX Super Resolution 1.0 (EASU / RCAS) shader constant helpers.
using UnityEngine;

namespace UnityEngine.Rendering
{
    public static partial class FSRUtils
    {
        public const float kDefaultSharpnessLinear = 0.92f;
        public const float kDefaultSharpnessStops = 0.2f;

        private static readonly int s_FsrEasuConstants0 = Shader.PropertyToID("_FsrEasuConstants0");
        private static readonly int s_FsrEasuConstants1 = Shader.PropertyToID("_FsrEasuConstants1");
        private static readonly int s_FsrEasuConstants2 = Shader.PropertyToID("_FsrEasuConstants2");
        private static readonly int s_FsrEasuConstants3 = Shader.PropertyToID("_FsrEasuConstants3");
        private static readonly int s_FsrRcasConstants = Shader.PropertyToID("_FsrRcasConstants");

        public static bool IsSupported() => SystemInfo.graphicsShaderLevel >= 45;

        public static void SetEasuConstants(CommandBuffer cmd, Vector2 inputViewportSizeInPixels, Vector2 inputImageSizeInPixels, Vector2 outputImageSizeInPixels)
        {
            if (cmd == null)
                return;
            float invOutX = outputImageSizeInPixels.x > 0f ? 1f / outputImageSizeInPixels.x : 0f;
            float invOutY = outputImageSizeInPixels.y > 0f ? 1f / outputImageSizeInPixels.y : 0f;
            float invInX = inputImageSizeInPixels.x > 0f ? 1f / inputImageSizeInPixels.x : 0f;
            float invInY = inputImageSizeInPixels.y > 0f ? 1f / inputImageSizeInPixels.y : 0f;

            Vector4 con0 = new Vector4(
                inputViewportSizeInPixels.x * invOutX,
                inputViewportSizeInPixels.y * invOutY,
                0.5f * inputViewportSizeInPixels.x * invOutX - 0.5f,
                0.5f * inputViewportSizeInPixels.y * invOutY - 0.5f);
            Vector4 con1 = new Vector4(invInX, invInY, invInX, -invInY);
            Vector4 con2 = new Vector4(-invInX, 2f * invInY, invInX, 2f * invInY);
            Vector4 con3 = new Vector4(0f, 4f * invInY, 0f, 0f);

            cmd.SetGlobalVector(s_FsrEasuConstants0, con0);
            cmd.SetGlobalVector(s_FsrEasuConstants1, con1);
            cmd.SetGlobalVector(s_FsrEasuConstants2, con2);
            cmd.SetGlobalVector(s_FsrEasuConstants3, con3);
        }

        public static void SetEasuConstants(BaseCommandBuffer cmd, Vector2 inputViewportSizeInPixels, Vector2 inputImageSizeInPixels, Vector2 outputImageSizeInPixels)
        {
            SetEasuConstants(cmd?.m_WrappedCommandBuffer, inputViewportSizeInPixels, inputImageSizeInPixels, outputImageSizeInPixels);
        }

        public static void SetRcasConstants(CommandBuffer cmd, float sharpnessStops = kDefaultSharpnessStops)
        {
            if (cmd == null)
                return;
            float sharp = Mathf.Pow(2f, -Mathf.Max(0f, sharpnessStops));
            cmd.SetGlobalVector(s_FsrRcasConstants, new Vector4(sharp, 0f, 0f, 0f));
        }

        public static void SetRcasConstantsLinear(CommandBuffer cmd, float sharpnessLinear = kDefaultSharpnessLinear)
        {
            float stops = (1f - Mathf.Clamp01(sharpnessLinear)) * 2.5f;
            SetRcasConstants(cmd, stops);
        }

        public static void SetRcasConstantsLinear(RasterCommandBuffer cmd, float sharpnessLinear = kDefaultSharpnessLinear)
        {
            SetRcasConstantsLinear(cmd?.m_WrappedCommandBuffer, sharpnessLinear);
        }
    }
}
