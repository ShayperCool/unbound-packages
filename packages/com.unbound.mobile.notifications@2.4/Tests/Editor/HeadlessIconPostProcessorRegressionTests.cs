// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Unity.Notifications.Tests
{
    /// <summary>
    /// Regression tests for headless/no-shader Android notification icon encoding.
    /// Ensures TextureAssetUtils produces valid resized PNG icons on CPU without
    /// throwing ArgumentNullException when no GPU blit shader is available, and leaks
    /// zero Texture2D/RenderTexture objects.
    /// </summary>
    public class HeadlessIconPostProcessorRegressionTests
    {
        private static readonly byte[] s_PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        private static void AssertValidPngHeader(byte[] png)
        {
            Assert.IsNotNull(png, "Expected non-null PNG bytes.");
            Assert.Greater(png.Length, s_PngSignature.Length, "PNG payload too small.");
            for (int i = 0; i < s_PngSignature.Length; i++)
            {
                Assert.AreEqual(s_PngSignature[i], png[i], $"PNG header byte mismatch at index {i}.");
            }
        }

        private static Texture2D DecodePng(byte[] png)
        {
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool ok = ImageConversion.LoadImage(decoded, png, markNonReadable: false);
            Assert.IsTrue(ok, "ImageConversion.LoadImage failed on encoded notification icon PNG.");
            return decoded;
        }

        [Test]
        public void EncodeNotificationIconPng_SmallMonochrome_AllAndroidBuckets_HeadlessSafe()
        {
            Texture2D src = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            try
            {
                Color32[] pixels = new Color32[128 * 128];
                for (int y = 0; y < 128; y++)
                {
                    for (int x = 0; x < 128; x++)
                    {
                        bool inside = x >= 32 && x < 96 && y >= 32 && y < 96;
                        pixels[y * 128 + x] = inside
                            ? new Color32(40, 120, 210, 200)
                            : new Color32(10, 20, 30, 0);
                    }
                }
                src.SetPixels32(pixels);
                src.Apply(false, false);

                for (int i = 0; i < TextureAssetUtils.AndroidDensityBuckets.Length; i++)
                {
                    int targetSize = TextureAssetUtils.AndroidDensityBuckets[i].SmallSize;
                    byte[] png = TextureAssetUtils.EncodeNotificationIconPng(
                        src, targetSize, monochromeWhiteAlpha: true, allowGpuFallback: false);
                    AssertValidPngHeader(png);

                    Texture2D decoded = DecodePng(png);
                    try
                    {
                        Assert.AreEqual(targetSize, decoded.width);
                        Assert.AreEqual(targetSize, decoded.height);

                        Color32 center = decoded.GetPixel(targetSize / 2, targetSize / 2);
                        Assert.AreEqual(255, center.r);
                        Assert.AreEqual(255, center.g);
                        Assert.AreEqual(255, center.b);
                        Assert.That(center.a, Is.InRange(198, 202), $"Expected preserved alpha ~200 for bucket {targetSize}.");

                        Color32 corner = decoded.GetPixel(0, 0);
                        Assert.AreEqual(255, corner.r);
                        Assert.AreEqual(255, corner.g);
                        Assert.AreEqual(255, corner.b);
                        Assert.AreEqual(0, corner.a);
                    }
                    finally
                    {
                        Object.DestroyImmediate(decoded);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(src);
            }
        }

        [Test]
        public void EncodeNotificationIconPng_LargeColor_DownscaleUpscaleAndSameSize_HeadlessSafe()
        {
            Texture2D src = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            try
            {
                Color32[] pixels = new Color32[64 * 64];
                for (int y = 0; y < 64; y++)
                {
                    for (int x = 0; x < 64; x++)
                    {
                        pixels[y * 64 + x] = x < 32
                            ? new Color32(220, 40, 20, 255)
                            : new Color32(30, 80, 240, 255);
                    }
                }
                src.SetPixels32(pixels);
                src.Apply(false, false);

                int[] sizes = { 32, 64, 128 };
                for (int s = 0; s < sizes.Length; s++)
                {
                    int targetSize = sizes[s];
                    byte[] png = TextureAssetUtils.EncodeNotificationIconPng(
                        src, targetSize, monochromeWhiteAlpha: false, allowGpuFallback: false);
                    AssertValidPngHeader(png);

                    Texture2D decoded = DecodePng(png);
                    try
                    {
                        Assert.AreEqual(targetSize, decoded.width);
                        Assert.AreEqual(targetSize, decoded.height);

                        Color32 left = decoded.GetPixel(targetSize / 4, targetSize / 2);
                        Assert.That(left.r, Is.InRange(215, 225));
                        Assert.That(left.g, Is.InRange(35, 45));
                        Assert.That(left.b, Is.InRange(15, 25));
                        Assert.AreEqual(255, left.a);

                        Color32 right = decoded.GetPixel((targetSize * 3) / 4, targetSize / 2);
                        Assert.That(right.r, Is.InRange(25, 35));
                        Assert.That(right.g, Is.InRange(75, 85));
                        Assert.That(right.b, Is.InRange(235, 245));
                        Assert.AreEqual(255, right.a);
                    }
                    finally
                    {
                        Object.DestroyImmediate(decoded);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(src);
            }
        }

        [Test]
        public void EncodeNotificationIconPng_NonReadableInMemoryTexture_HeadlessNeverThrows()
        {
            Texture2D nonReadable = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            nonReadable.name = "NonReadableHeadlessIcon";
            try
            {
                Color32[] pixels = new Color32[32 * 32];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(100, 150, 200, 255);
                nonReadable.SetPixels32(pixels);
                nonReadable.Apply(false, makeNoLongerReadable: true);

                Assert.IsFalse(nonReadable.isReadable);

                LogAssert.Expect(LogType.Warning, new Regex("Unable to read pixels from non-readable notification icon texture"));

                byte[] result = null;
                Assert.DoesNotThrow(() =>
                {
                    result = TextureAssetUtils.EncodeNotificationIconPng(
                        nonReadable, 24, monochromeWhiteAlpha: true, allowGpuFallback: false);
                });
                Assert.IsNull(result);
            }
            finally
            {
                Object.DestroyImmediate(nonReadable);
            }
        }

        [Test]
        public void EncodeNotificationIconPng_NonReadableDiskPngAsset_HeadlessDecodesFromDisk()
        {
            string assetPath = "Assets/__TempHeadlessNotifIconTest.png";
            Texture2D seed = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            try
            {
                Color32[] pixels = new Color32[32 * 32];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(180, 90, 45, 230);
                seed.SetPixels32(pixels);
                seed.Apply(false, false);
                File.WriteAllBytes(assetPath, seed.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(seed);
            }

            try
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.isReadable = false;
                    importer.SaveAndReimport();
                }

                Texture2D assetTex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                Assert.IsNotNull(assetTex, "Failed to load temporary PNG asset.");

                byte[] png = TextureAssetUtils.EncodeNotificationIconPng(
                    assetTex, 48, monochromeWhiteAlpha: false, allowGpuFallback: false);
                AssertValidPngHeader(png);

                Texture2D decoded = DecodePng(png);
                try
                {
                    Assert.AreEqual(48, decoded.width);
                    Assert.AreEqual(48, decoded.height);
                    Color32 center = decoded.GetPixel(24, 24);
                    Assert.That(center.r, Is.InRange(175, 185));
                    Assert.That(center.g, Is.InRange(85, 95));
                    Assert.That(center.b, Is.InRange(40, 50));
                    Assert.That(center.a, Is.InRange(225, 235));
                }
                finally
                {
                    Object.DestroyImmediate(decoded);
                }
            }
            finally
            {
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath) != null)
                {
                    AssetDatabase.DeleteAsset(assetPath);
                }
                else
                {
                    if (File.Exists(assetPath))
                        File.Delete(assetPath);
                    if (File.Exists(assetPath + ".meta"))
                        File.Delete(assetPath + ".meta");
                }
            }
        }

        [Test]
        public void EncodeNotificationIconPng_RepeatedCycles_LeakZeroTexturesAndRenderTextures()
        {
            Texture2D src = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            try
            {
                Color32[] pixels = new Color32[64 * 64];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(255, 128, 64, 255);
                src.SetPixels32(pixels);
                src.Apply(false, false);

                // Warmup once
                byte[] warm = TextureAssetUtils.EncodeNotificationIconPng(
                    src, 24, monochromeWhiteAlpha: true, allowGpuFallback: false);
                AssertValidPngHeader(warm);

                int texBefore = Resources.FindObjectsOfTypeAll<Texture2D>().Length;
                int rtBefore = Resources.FindObjectsOfTypeAll<RenderTexture>().Length;

                for (int cycle = 0; cycle < 20; cycle++)
                {
                    Assert.IsTrue(TextureAssetUtils.TryReadSourcePixels(
                        src, out Color32[] srcPixels, out int w, out int h, allowGpuFallback: false));
                    for (int b = 0; b < TextureAssetUtils.AndroidDensityBuckets.Length; b++)
                    {
                        int sz = TextureAssetUtils.AndroidDensityBuckets[b].SmallSize;
                        byte[] png = TextureAssetUtils.EncodeNotificationIconPng(
                            srcPixels, w, h, sz, monochromeWhiteAlpha: true);
                        AssertValidPngHeader(png);
                    }
                }

                int texAfter = Resources.FindObjectsOfTypeAll<Texture2D>().Length;
                int rtAfter = Resources.FindObjectsOfTypeAll<RenderTexture>().Length;

                Assert.AreEqual(texBefore, texAfter, "EncodeNotificationIconPng must not leak Texture2D instances.");
                Assert.AreEqual(rtBefore, rtAfter, "EncodeNotificationIconPng must not leak RenderTexture instances.");
            }
            finally
            {
                Object.DestroyImmediate(src);
            }
        }

#if UNITY_ANDROID
        [Test]
        public void AndroidNotificationPostProcessor_OnModifyAndroidProjectFiles_HeadlessDoesNotThrow()
        {
            Texture2D smallTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            Texture2D largeTex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            try
            {
                Color32[] smallPixels = new Color32[64 * 64];
                for (int i = 0; i < smallPixels.Length; i++)
                    smallPixels[i] = new Color32(10, 200, 100, 220);
                smallTex.SetPixels32(smallPixels);
                smallTex.Apply(false, false);

                Color32[] largePixels = new Color32[128 * 128];
                for (int i = 0; i < largePixels.Length; i++)
                    largePixels[i] = new Color32(200, 50, 80, 255);
                largeTex.SetPixels32(largePixels);
                largeTex.Apply(false, false);

                NotificationSettings.AndroidSettings.ClearDrawableResources();
                NotificationSettings.AndroidSettings.AddDrawableResource("icon_small_reg", smallTex, NotificationIconType.Small);
                NotificationSettings.AndroidSettings.AddDrawableResource("icon_large_reg", largeTex, NotificationIconType.Large);

                var processor = new AndroidNotificationPostProcessor();
                var ctx = processor.Setup();
                Assert.IsNotNull(ctx);

                var projectFiles = new UnityEditor.Android.AndroidProjectFiles();
                Assert.DoesNotThrow(() => processor.OnModifyAndroidProjectFiles(projectFiles));
            }
            finally
            {
                NotificationSettings.AndroidSettings.ClearDrawableResources();
                Object.DestroyImmediate(smallTex);
                Object.DestroyImmediate(largeTex);
            }
        }
#endif
    }
}
