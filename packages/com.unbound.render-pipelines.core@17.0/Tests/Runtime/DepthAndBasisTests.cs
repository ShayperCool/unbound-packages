using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Tests
{
    public sealed class DepthAndBasisTests
    {
        [UnityTest] public IEnumerator CameraRelativeProbeNoise() => Check(0);
        [UnityTest] public IEnumerator SkewedNormalUsesDualBasis() => Check(1);
        [UnityTest] public IEnumerator SkewedNormalRetainsUnscaledLength() => Check(2);
        [UnityTest] public IEnumerator SkewedTangentDirectionUsesInverse() => Check(3);
        [UnityTest] public IEnumerator WorldDirectionUsesDirectProjection() => Check(4);

        [UnityTest] public IEnumerator SoftIntersectionUsesScaledDepthViewport() => Check(5);
        [UnityTest] public IEnumerator GuardTexelsUseAllocationCoordinates() => Check(6);

        [UnityTest] public IEnumerator ScalingHeaderWorksWithoutCameraGlobals() => Check(7);

        [UnityTest] public IEnumerator ProbeNoiseWithoutSpaceTransformsKeepsPosition() => Check(8);

        static float Fract(float x) => x - Mathf.Floor(x);

        static Color Expected(int operation, int x, int y)
        {
            if (operation == 0)
            {
                float noise = Fract(52.9829189f * Fract(x * .06711056f));
                return new Color(0, noise * (Fract(noise * 100) - .5f),
                    noise * (1 + .5f * (Fract(noise * 1000) - .5f)));
            }
            float u = (x - 32) / 32f, v = (y - 16) / 16f;
            float flip = u < 0 ? -1 : 1, scale = 1 + .5f * u;
            if (operation == 5)
                return new Color(Mathf.Min(u + .5f, 31f / 32) * .625f, Mathf.Min(v + .5f, 15f / 16) * .75f,
                    Mathf.Clamp01(64f / 29 - (1.5f + v)));
            if (operation == 6)
                return new Color(Mathf.Min(u + .5f, .5625f), Mathf.Min(v + .5f, .625f), Mathf.Min(v + .5f, 1) * .75f);
            if (operation == 8) return new Color(u, v, .75f);
            if (operation == 7)
                return new Color(Mathf.Clamp(u + .5f, .0625f, .9375f), Mathf.Clamp(v + .5f, .125f, .875f),
                    Mathf.Clamp01(u + .5f) + Mathf.Clamp01(v + .5f));
            // Solve the triangular systems by substitution, independently
            // of the cofactor expansion used by the shader.
            Vector3 result;
            if (operation <= 2)
            {
                float a = u / flip, b = v - v * a;
                result = new Vector3(a, b, (1 - u * b) / scale);
                if (operation == 1) result.Normalize();
            }
            else if (operation == 3)
            {
                float c = 1 / scale, b = v - u * c;
                result = new Vector3((u - v * b) / flip, b, c);
            }
            else result = new Vector3(flip * u + v * v, v + u, scale);
            return new Color(result.x, result.y, result.z);
        }

        static IEnumerator Check(int operation)
        {
            const int width = 64, height = 32;
            var previous = RenderTexture.active;
            var noise = Shader.GetGlobalVector("_MinEntryPos_Noise");
            var frame = Shader.GetGlobalVector("_FrameIndex_Weights");
            var pool = Shader.GetGlobalVector("_PoolDim_MinBrickSize");
            var mat = new Material(Shader.Find(operation == 8
                ? "Hidden/CoreSRP/Tests/StandaloneProbe" : operation == 7
                ? "Hidden/CoreSRP/Tests/StandaloneScaling" : "Hidden/CoreSRP/Tests/DepthAndBasis"));
            var rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var tex = new Texture2D(width, height, TextureFormat.RGBAFloat, false, true);
            try
            {
                rt.Create();
                if (operation < 7) mat.SetFloat("_Operation", operation);
                Shader.SetGlobalVector("_MinEntryPos_Noise", new Vector4(0, 0, 0, 1));
                Shader.SetGlobalVector("_FrameIndex_Weights", Vector4.zero);
                Shader.SetGlobalVector("_PoolDim_MinBrickSize", new Vector4(16, 16, 16, 3));
                Graphics.Blit(Texture2D.whiteTexture, rt, mat);
                yield return null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                ReadbackChecks.CheckImage(tex.GetPixels(), width, height,
                    (x, y) => Expected(operation, x, y), $"Basis operation {operation}",
                    1e-6f, 2e-6f, 2e-6f);
            }
            finally
            {
                Shader.SetGlobalVector("_MinEntryPos_Noise", noise);
                Shader.SetGlobalVector("_FrameIndex_Weights", frame);
                Shader.SetGlobalVector("_PoolDim_MinBrickSize", pool);
                RenderTexture.active = previous;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(mat);
                Object.DestroyImmediate(tex);
            }
        }
    }
}
