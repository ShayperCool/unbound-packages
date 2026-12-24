using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Tests
{
    public sealed class ColorTransferTests
    {
        // Core 17.0 on 6000.0.71f1, two independent FP32 black-box readbacks.
        // Exposure advances by two stops. The values above one are intentional.
        static readonly float[] NeutralRamp = { .0001033f, .0024633f, .0214301f, .1738981f,
            .6247940f, .9106696f, .9901298f, 1.0097400f };
        static readonly Vector3[] WarmRamp = {
            Vector3.zero, new Vector3(.0029585f, -.0000378f, -.0002662f),
            new Vector3(.0181918f, .0018143f, .0002836f), new Vector3(.1344796f, .0159281f, .0030573f),
            new Vector3(.6387241f, .1552459f, .0292952f), new Vector3(1.0005230f, .6184060f, .2607748f),
            new Vector3(1.0227970f, .9099490f, .7318641f), new Vector3(1.0179540f, .9899721f, .9435323f)
        };

        [UnityTest]
        public IEnumerator HomogeneousFogRaysAgreeWithDeviceDepthReconstruction() => Check(true);

        [UnityTest]
        public IEnumerator HdrShoulderAndGradingOperateInTheExpectedPrimaries() => Check(false);

        [UnityTest]
        public IEnumerator ImplicitBiasAndGradientLeaveExplicitLodAlone()
        {
            var source = new Texture2D(64, 64, TextureFormat.RGBA32, true, true);
            source.filterMode = FilterMode.Point;
            for (int mip = 0; mip < source.mipmapCount; mip++)
            {
                int size = 64 >> mip;
                var pixels = new Color[size * size];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(mip / 8f, 0, 0);
                source.SetPixels(pixels, mip);
            }
            source.Apply(false);
            var mat = new Material(Shader.Find("Hidden/CoreSRP/Tests/MipSampling"));
            var rt = new RenderTexture(32, 8, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var tex = new Texture2D(32, 8, TextureFormat.RGBAFloat, false, true);
            var previous = RenderTexture.active;
            try
            {
                mat.SetTexture("_Mips", source);
                rt.Create();
                Graphics.Blit(Texture2D.whiteTexture, rt, mat);
                yield return null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 32, 8), 0, 0);
                tex.Apply();
                Color c = tex.GetPixel(16, 4);
                Debug.Log($"Mip levels {c.ToString("F4")}");
                Assert.AreEqual(.25f, c.r, .005f);
                Assert.AreEqual(.375f, c.a, .005f);
                Assert.AreEqual(.125f, c.g, .005f);
                Assert.AreEqual(.125f, c.b, .005f);
            }
            finally
            {
                RenderTexture.active = previous;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(mat);
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(source);
            }
        }

        [UnityTest]
        public IEnumerator RasterShaderCanSupplyItsOwnIdentity() => CheckIdentity(false);

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator ComputeIdentityPreservesHomogeneousCoordinates() => CheckIdentity(true);
#endif

        static IEnumerator CheckIdentity(bool compute)
        {
            var mat = new Material(Shader.Find("Hidden/CoreSRP/Tests/Identity"));
            var rt = new RenderTexture(32, 8, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var tex = new Texture2D(32, 8, TextureFormat.RGBAFloat, false, true);
            var previous = RenderTexture.active;
            try
            {
                rt.enableRandomWrite = compute;
                rt.Create();
#if UNITY_EDITOR
                if (compute)
                {
                    var shader = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(
                        "Packages/com.unity.render-pipelines.core/Tests/Runtime/Identity.compute");
                    Assert.IsNotNull(shader);
                    int kernel = shader.FindKernel("TransformIdentity");
                    shader.SetTexture(kernel, "_Result", rt);
                    shader.Dispatch(kernel, 32, 8, 1);
                }
                else
#endif
                    Graphics.Blit(Texture2D.whiteTexture, rt, mat);
                yield return null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 32, 8), 0, 0);
                tex.Apply();
                var v = new Color(-.5f, .25f, 2, .75f);
                Assert.AreEqual(v, tex.GetPixel(20, 4), "Untransformed control");
                Assert.AreEqual(v, tex.GetPixel(4, 4), "Identity transform");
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

        // Core 17.0, two identical FP32 captures. The fourth swatch
        // controls the transform away from the isolated basis vectors.
        [UnityTest]
        public IEnumerator RgbToLmsRecoversAxesAndMixedHighlight() => CheckBasis(0, new[]
        {
            new Color(0.390405f, 0.0708416f, 0.0231082f),
            new Color(0.549941f, 0.963172f, 0.128021f),
            new Color(0.00892632f, 0.00135775f, 0.936245f),
            new Color(1.0563384f, 0.6233541f, 0.16874221f)
        });

        [UnityTest]
        public IEnumerator LmsToRgbRecoversAxesAndMixedColor() => CheckBasis(1, new[]
        {
            new Color(2.85847f, -0.210182f, -0.041812f),
            new Color(-1.62879f, 1.1582f, -0.118169f),
            new Color(-0.024891f, 0.000324281f, 1.06867f),
            new Color(1.3232348f, 0.42154458f, 0.17672402f)
        });

        [UnityTest]
        public IEnumerator LinearToSrgbUsesMeasuredSlopeBelowKnee() => CheckBasis(2, new[]
        {
            new Color(0.038769633f, 0.012923211f, 0.025846422f),
            new Color(0.04044965f, 0.040566675f, 0.15170373f),
            new Color(0.38857284f, 0.5370987f, 0.99999994f),
            new Color(-0.012923211f, 0.0f, 0.012923211f)
        });

        [UnityTest]
        public IEnumerator HsvStabilizesBothDenominatorsNearBlack() => CheckBasis(3, new[]
        {
            new Color(0.94736844f, 0.6f, 0.0004f),
            new Color(0.27927926f, 0.74999994f, 0.0007f),
            new Color(0.62820613f, 0.86655104f, 0.75f),
            new Color(0.0f, 0.0f, 0.5f)
        });

        static IEnumerator CheckBasis(int operation, Color[] swatches)
        {
            var mat = new Material(Shader.Find("Hidden/CoreSRP/Tests/ColorBasis"));
            var rt = new RenderTexture(64, 32, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var tex = new Texture2D(64, 32, TextureFormat.RGBAFloat, false, true);
            var previous = RenderTexture.active;
            try
            {
                rt.Create();
                mat.SetFloat("_Operation", operation);
                Graphics.Blit(Texture2D.whiteTexture, rt, mat);
                yield return null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 64, 32), 0, 0);
                tex.Apply();
                ReadbackChecks.CheckTiles(tex.GetPixels(), x => swatches[(x / 8) % 4], $"Basis {operation}", 5e-7f);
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

        static IEnumerator Check(bool reconstruct)
        {
            var mat = new Material(Shader.Find("Hidden/CoreSRP/Tests/ColorTransfer"));
            var rt = new RenderTexture(56, 8, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var tex = new Texture2D(56, 8, TextureFormat.RGBAFloat, false, true);
            var previous = RenderTexture.active;
            try
            {
                rt.Create();
                Graphics.Blit(Texture2D.whiteTexture, rt, mat);
                yield return null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 56, 8), 0, 0);
                tex.Apply();
                float Error(int x, Vector3 expected)
                {
                    Color c = tex.GetPixel(x, 4);
                    return Mathf.Max(Mathf.Abs(c.r - expected.x), Mathf.Abs(c.g - expected.y), Mathf.Abs(c.b - expected.z));
                }
                if (reconstruct)
                {
                    Color clip = tex.GetPixel(44, 4), uv = tex.GetPixel(52, 4);
                    Debug.Log($"Reconstruction clip {clip.ToString("F4")} uv {uv.ToString("F4")}");
                    Assert.AreEqual(-.4f, uv.r, .0001f);
                    Assert.AreEqual(.6f, Mathf.Abs(uv.g), .0001f);
                    Assert.AreEqual(.2f, uv.b, .0001f);
                    Assert.Less(Error(44, new Vector3(uv.r, uv.g, uv.b)), .0001f);
                    yield break;
                }
                float gray = 0, warm = 0, cc = 0;
                for (int i = 0; i < 8; i++)
                {
                    gray = Mathf.Max(gray, Mathf.Abs(tex.GetPixel(i, 4).r - NeutralRamp[i]));
                    warm = Mathf.Max(warm, Error(8 + i, WarmRamp[i]));
                    var encoded = new Vector3(.5017601f, .4430141f, .3502274f) + Vector3.one * ((2*i - 8) / 17.52f);
                    cc = Mathf.Max(cc, Error(16 + i, encoded));
                }
                Debug.Log($"Transfer peak gray {gray:F7} warm {warm:F7} log {cc:F7}");
                Assert.Less(Error(36, new Vector3(.6311193f, .1996668f, .0531268f)), .0001f, "Neutral control");
                Assert.Less(Error(28, new Vector3(.5251634f, .2573150f, .0833880f)), .0001f, "AP0 round trip");
                Assert.Less(cc, .0001f, "Component-wise ACEScc encoding");
                Assert.Less(gray, .0002f, "Neutral ACES shoulder");
                Assert.Less(warm, .0003f, "Red modifier, surround and output gamut");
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
