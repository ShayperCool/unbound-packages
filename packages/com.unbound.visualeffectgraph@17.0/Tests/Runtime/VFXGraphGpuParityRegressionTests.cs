using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.VFX;
using Object = UnityEngine.Object;

namespace UnityEngine.VFX.Tests
{
    [TestFixture]
    public class VFXGraphGpuParityRegressionTests
    {
        private const int RenderSize = 128;

        private static VisualEffectAsset LoadRegressionVfx(string name)
        {
            var asset = Resources.Load<VisualEffectAsset>("VfxRegression/" + name);
            Assert.IsNotNull(asset, $"Failed to load Resources/VfxRegression/{name}");
            return asset;
        }

        private static Camera CreateTestCamera(out GameObject camGo, Vector3 pos, Vector3 lookAt)
        {
            camGo = new GameObject("VFXRegressionCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 1f);
            cam.orthographic = false;
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt);
            return cam;
        }

        private static Texture2D RenderCameraToTexture(Camera cam, int size)
        {
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 1;
            rt.Create();
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            tex.Apply(false, false);
            cam.targetTexture = null;
            RenderTexture.active = prevActive;
            rt.Release();
            Object.Destroy(rt);
            return tex;
        }

        private static void ComputeBlackDiffStats(
            Texture2D tex,
            out double globalMae,
            out double maxTile32Diff,
            out int nonBlackPixels,
            out int greenDominantPixels)
        {
            Color32[] pixels = tex.GetPixels32();
            int w = tex.width;
            int h = tex.height;
            double absSum = 0.0;
            nonBlackPixels = 0;
            greenDominantPixels = 0;

            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                absSum += p.r + p.g + p.b;
                int m = Math.Max(p.r, Math.Max(p.g, p.b));
                if (m > 8)
                    nonBlackPixels++;
                if (p.g > 60 && p.g > p.r + 30 && p.g > p.b + 30)
                    greenDominantPixels++;
            }
            globalMae = absSum / (pixels.Length * 3.0 * 255.0);

            maxTile32Diff = 0.0;
            for (int ty = 0; ty < h; ty += 32)
            {
                int th = Math.Min(32, h - ty);
                for (int tx = 0; tx < w; tx += 32)
                {
                    int tw = Math.Min(32, w - tx);
                    double tileSum = 0.0;
                    for (int y = ty; y < ty + th; y++)
                    {
                        int row = y * w;
                        for (int x = tx; x < tx + tw; x++)
                        {
                            var p = pixels[row + x];
                            tileSum += p.r + p.g + p.b;
                        }
                    }
                    double tileDiff = tileSum / (tw * th * 3.0 * 255.0);
                    if (tileDiff > maxTile32Diff)
                        maxTile32Diff = tileDiff;
                }
            }
        }

        [UnityTest]
        public IEnumerator DisabledSpawner_RendersZeroGhostPixels_GlobalAndTile32()
        {
            var asset = LoadRegressionVfx("DisabledSpawnerRegression");
            var cam = CreateTestCamera(out var camGo, new Vector3(0f, 0f, -5f), Vector3.zero);
            var go = new GameObject("DisabledSpawnerVFX");
            var vfx = go.AddComponent<VisualEffect>();
            vfx.visualEffectAsset = asset;
            vfx.Play();

            for (int f = 0; f < 12; f++)
                yield return null;

            int alive = vfx.aliveParticleCount;
            var frame = RenderCameraToTexture(cam, RenderSize);
            try
            {
                ComputeBlackDiffStats(frame, out double mae, out double maxTile32, out int nonBlack, out _);
                Assert.LessOrEqual(alive, 0, $"Disabled spawner (_vfx_enabled=false) must spawn 0 particles, got {alive}.");
                Assert.LessOrEqual(mae, 0.001, $"Disabled spawner ghost burst global MAE={mae:F5} exceeds 0.001.");
                Assert.LessOrEqual(maxTile32, 0.001, $"Disabled spawner ghost burst maxTile32={maxTile32:F5} exceeds 0.001 (nonBlack={nonBlack}).");
            }
            finally
            {
                Object.Destroy(frame);
                Object.Destroy(go);
                Object.Destroy(camGo);
            }
        }

        [UnityTest]
        public IEnumerator ZeroAlphaShaderGraphVector4_RendersZeroGhostPixels_GlobalAndTile32()
        {
            var asset = LoadRegressionVfx("ZeroAlphaShaderGraphRegression");
            var cam = CreateTestCamera(out var camGo, new Vector3(0f, 0f, -5f), Vector3.zero);
            var go = new GameObject("ZeroAlphaSGVFX");
            var vfx = go.AddComponent<VisualEffect>();
            vfx.visualEffectAsset = asset;
            vfx.Play();

            for (int f = 0; f < 12; f++)
                yield return null;

            var frame = RenderCameraToTexture(cam, RenderSize);
            try
            {
                ComputeBlackDiffStats(frame, out double mae, out double maxTile32, out int nonBlack, out _);
                Assert.LessOrEqual(mae, 0.001, $"Zero-alpha ShaderGraph Vector4 property leaked visible pixels: MAE={mae:F5}.");
                Assert.LessOrEqual(maxTile32, 0.001, $"Zero-alpha ShaderGraph Vector4 property leaked tile pixels: maxTile32={maxTile32:F5} (nonBlack={nonBlack}).");
            }
            finally
            {
                Object.Destroy(frame);
                Object.Destroy(go);
                Object.Destroy(camGo);
            }
        }

        [UnityTest]
        public IEnumerator WorldSpaceSystem_LocalPositionSlot_NoOriginGhostAndRendersAtObjectPosition()
        {
            var asset = LoadRegressionVfx("WorldSpaceLocalSlotRegression");
            var originCam = CreateTestCamera(out var originCamGo, new Vector3(0f, 0f, -5f), Vector3.zero);
            var targetPos = new Vector3(6f, 0f, 0f);
            var targetCam = CreateTestCamera(out var targetCamGo, targetPos + new Vector3(0f, 0f, -5f), targetPos);

            var go = new GameObject("WorldSpaceLocalSlotVFX");
            go.transform.position = targetPos;
            var vfx = go.AddComponent<VisualEffect>();
            vfx.visualEffectAsset = asset;
            vfx.Play();

            for (int f = 0; f < 12; f++)
                yield return null;

            var originFrame = RenderCameraToTexture(originCam, RenderSize);
            var targetFrame = RenderCameraToTexture(targetCam, RenderSize);
            try
            {
                ComputeBlackDiffStats(originFrame, out double origMae, out double origTile32, out int origNonBlack, out _);
                ComputeBlackDiffStats(targetFrame, out _, out double tgtTile32, out int tgtNonBlack, out int tgtGreen);

                Assert.LessOrEqual(origMae, 0.001,
                    $"WorldSpace system with Local position slot leaked stray particles at world origin (0,0,0): MAE={origMae:F5}, nonBlack={origNonBlack}.");
                Assert.LessOrEqual(origTile32, 0.001,
                    $"WorldSpace system with Local position slot leaked localized origin tile: maxTile32={origTile32:F5}.");
                Assert.GreaterOrEqual(tgtNonBlack, 100,
                    $"WorldSpace system with Local position slot failed to render particles at GameObject position (6,0,0): nonBlack={tgtNonBlack}.");
                Assert.GreaterOrEqual(tgtGreen, 80,
                    $"Expected bright green particles at GameObject position (6,0,0), got greenPixels={tgtGreen}.");
                Assert.GreaterOrEqual(tgtTile32, 0.10,
                    $"Expected strong localized signal at GameObject position (6,0,0), got maxTile32={tgtTile32:F5}.");
            }
            finally
            {
                Object.Destroy(originFrame);
                Object.Destroy(targetFrame);
                Object.Destroy(go);
                Object.Destroy(originCamGo);
                Object.Destroy(targetCamGo);
            }
        }

        [UnityTest]
        public IEnumerator ActiveGreenBurst_PositiveControl_RendersBrightGreenParticles()
        {
            var asset = LoadRegressionVfx("ActiveGreenBurstControl");
            var cam = CreateTestCamera(out var camGo, new Vector3(0f, 0f, -5f), Vector3.zero);
            var go = new GameObject("ActiveGreenControlVFX");
            var vfx = go.AddComponent<VisualEffect>();
            vfx.visualEffectAsset = asset;
            vfx.Play();

            for (int f = 0; f < 12; f++)
                yield return null;

            var frame = RenderCameraToTexture(cam, RenderSize);
            try
            {
                ComputeBlackDiffStats(frame, out _, out double maxTile32, out int nonBlack, out int greenPixels);
                Assert.GreaterOrEqual(nonBlack, 150,
                    $"Positive control active VFX must render visible particles (got nonBlack={nonBlack}).");
                Assert.GreaterOrEqual(greenPixels, 100,
                    $"Positive control active VFX must render bright green particles (got greenPixels={greenPixels}).");
                Assert.GreaterOrEqual(maxTile32, 0.08,
                    $"Positive control localized tile signal too weak (got maxTile32={maxTile32:F5}).");
            }
            finally
            {
                Object.Destroy(frame);
                Object.Destroy(go);
                Object.Destroy(camGo);
            }
        }
    }
}
