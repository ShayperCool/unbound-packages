using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Tests
{
    public sealed class LightingKernelTests
    {
        [Test]
        public void NonFiniteReadbackFailsEvenInPartialTiles()
        {
            var data = new Color[33 * 9];
            foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
            {
                data[data.Length - 1] = new Color(0, invalid, 0);
                Assert.Throws<AssertionException>(() => ReadbackChecks.CheckImage(data, 33, 9,
                    (x, y) => Color.black, "Invalid readback", 1, 1, 1));
            }
        }

        [UnityTest] public IEnumerator PackedNormalStrength() => Check(0);
        [UnityTest] public IEnumerator RgbNormalStrength() => Check(1);
        [UnityTest] public IEnumerator RectangularOctahedralCoordinates() => Check(8);
        [UnityTest] public IEnumerator RectangularOctahedralDirections() => Check(9);
        [UnityTest] public IEnumerator AbsoluteViewDepth() => Check(10);
        [UnityTest] public IEnumerator ThreeTexelTent() => Check(3);
        [UnityTest] public IEnumerator FiveTexelTent() => Check(5);
        [UnityTest] public IEnumerator SevenTexelTent() => Check(7);

        [UnityTest] public IEnumerator PaddedReflectionAtlasBilinear() => CheckAtlas(true);
        [UnityTest] public IEnumerator PaddedReflectionAtlasNearest() => CheckAtlas(false);

        // A padded projection must preserve every interior texel. The four
        // borders continue the unpadded image across the octahedral seams.
        static IEnumerator CheckAtlas(bool bilinear)
        {
            const int size = 64;
            // Dyadic UVs keep nearest samples at exact cubemap face ties.
            int border = bilinear ? 4 : size / 2, extent = size + 2 * border;
            var previous = RenderTexture.active;
            var cube = new Cubemap(size, TextureFormat.RGBAHalf, false);
            var cmd = new CommandBuffer();
            try
            {
                var face = new Color[size * size];
                for (int f = 0; f < 6; ++f)
                {
                    for (int i = 0; i < face.Length; ++i)
                        face[i] = new Color((f + 1) / 8f, (i % size + .5f) / size, (i / size + .5f) / size);
                    cube.SetPixels(face, (CubemapFace)f);
                }
                cube.Apply(false, false);
                Color[] interior = null;
                foreach (int n in new[] { size, extent })
                {
                    var atlas = new RenderTexture(n, n, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
                    var image = new Texture2D(n, n, TextureFormat.RGBAFloat, false, true);
                    try
                    {
                        atlas.Create();
                        cmd.Clear();
                        cmd.SetRenderTarget(atlas);
                        cmd.ClearRenderTarget(false, true, Color.black);
                        Blitter.BlitCubeToOctahedral2DQuadWithPadding(cmd, cube, new Vector2(size, size),
                            new Vector4(1, 1, 0, 0), 0, bilinear, n - size);
                        Graphics.ExecuteCommandBuffer(cmd);
                        yield return null;
                        RenderTexture.active = atlas;
                        image.ReadPixels(new Rect(0, 0, n, n), 0, 0);
                        image.Apply();
                        if (n == size)
                        {
                            interior = image.GetPixels();
                            // Face identity and a non-constant ramp guard against
                            // identical failed draws on both sides of the comparison.
                            int mid = size / 2 * (size + 1);
                            Assert.AreEqual(.625f, interior[mid].r, .001f);
                            Assert.Greater(interior[mid + 8].g - interior[mid - 8].g, .25f);
                            continue;
                        }
                        ReadbackChecks.CheckImage(image.GetPixels(), n, n, (x, y) =>
                        {
                            x -= border;
                            y -= border;
                            if (x < 0 || x >= size)
                            {
                                x = x < 0 ? -1 - x : 2 * size - 1 - x;
                                y = size - 1 - y;
                            }
                            if (y < 0 || y >= size)
                            {
                                x = size - 1 - x;
                                y = y < 0 ? -1 - y : 2 * size - 1 - y;
                            }
                            return interior[y * size + x];
                        }, $"Cube padding bilinear={bilinear}", .0005f, .002f, .001f);
                    }
                    finally
                    {
                        RenderTexture.active = previous;
                        atlas.Release();
                        Object.DestroyImmediate(atlas);
                        Object.DestroyImmediate(image);
                    }
                }
            }
            finally
            {
                cmd.Release();
                Object.DestroyImmediate(cube);
            }
        }

        // Independent integral of a unit-slope triangle over a texel.
        // The antiderivative is a signed parabola, constant outside the support.
        static double Integral(double x, double radius)
        {
            double t = System.Math.Min(System.Math.Abs(x), radius);
            return System.Math.Sign(x) * t * (radius - .5 * t);
        }

        static Vector2 Tap(int width, int index, float phase)
        {
            double radius = width * .5;
            double edge = System.Math.Floor(phase + .5) - phase - (width + 1) / 2 + index * 2;
            double a = Integral(edge + 1, radius) - Integral(edge, radius);
            double b = Integral(edge + 2, radius) - Integral(edge + 1, radius);
            // Two independent reference sweeps at 16 by 32 phases confirmed
            // these normalization precisions and the tie at half a texel.
            double norm = width == 3 ? .44444 : width == 5 ? .16 : .081632;
            return new Vector2((float)((a + b) * norm), (float)(edge + .5 + b / (a + b)));
        }

        static Color Expected(int op, int x, int y)
        {
            if (op < 2)
            {
                float scale = (x / 64) * .75f;
                float a = (x % 64 + .5f) / 32 - 1;
                float b = (y + .5f) / 16 - 1;
                float z = Mathf.Sqrt(Mathf.Max(1 - a * a - b * b, 1e-32f));
                return op == 0 ? new Color(a * scale, b * scale, z) : new Color(scale, b * scale, .6f);
            }
            if (op >= 8)
            {
                float u = (x + .5f) / 128 - 1, v = (y + .5f) / 16 - 1;
                float w = x % 33 - 16;
                if (op == 10) return new Color(Mathf.Abs(w + v), 0, 0);
                if (op == 8)
                {
                    float length = Mathf.Abs(u) + Mathf.Abs(v) + Mathf.Abs(w);
                    float offset = (length - u + v) / (2 * length);
                    return new Color(w < 0 ? -offset : offset, (u + v) / length, 0);
                }
                float diagonal = 2 * Mathf.Abs(u) - 1;
                float depth = 1 - Mathf.Max(Mathf.Abs(diagonal), Mathf.Abs(v));
                Vector3 nrm = new Vector3((v - diagonal) / 2, (v + diagonal) / 2, u < 0 ? -depth : depth).normalized;
                return new Color(nrm.x, nrm.y, nrm.z);
            }
            int n = (op + 1) / 2;
            int i = Mathf.Min(x % 16, n * n - 1);
            Vector2 tapX = Tap(op, i % n, (x / 16) / 16f);
            Vector2 tapY = Tap(op, i / n, y / 32f);
            return new Color(tapX.x * tapY.x, tapX.y, tapY.y);
        }

        static IEnumerator Check(int operation)
        {
            const int width = 256, height = 32;
            var previous = RenderTexture.active;
            var mat = new Material(Shader.Find("Hidden/CoreSRP/Tests/LightingKernels"));
            var rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var tex = new Texture2D(width, height, TextureFormat.RGBAFloat, false, true);
            try
            {
                rt.Create();
                mat.SetFloat("_Operation", operation);
                Graphics.Blit(Texture2D.whiteTexture, rt, mat);
                yield return null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                var data = tex.GetPixels();
                // The first strip has zero strength. At the corner its
                // unscaled tangent also lies outside the unit disk.
                if (operation == 0) Assert.AreEqual(1e-16f, data[0].b, 1e-21f);
                ReadbackChecks.CheckImage(data, width, height, (x, y) =>
                    Expected(operation, x, y),
                    $"Lighting kernel {operation}", 1e-6f, 2e-6f, 2e-6f);
            }
            finally
            {
                RenderTexture.active = previous;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(mat);
                Object.DestroyImmediate(tex);
            }
        }
    }
}
