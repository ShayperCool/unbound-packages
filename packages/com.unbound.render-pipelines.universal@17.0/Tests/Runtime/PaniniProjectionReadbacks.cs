using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Universal.Tests
{
    public partial class UniversalGpuParityTests
    {
        private const int PaniniWidth = 256;
        private const int PaniniHeight = 144;

        private Texture2D BuildPaniniGridTexture(bool blackBorder, float lineScale = 1f)
        {
            var tex = Own(new Texture2D(PaniniWidth, PaniniHeight, TextureFormat.RGBAFloat, false, true));
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[PaniniWidth * PaniniHeight];
            for (int y = 0; y < PaniniHeight; y++)
            {
                for (int x = 0; x < PaniniWidth; x++)
                {
                    float u = (x + 0.5f) / PaniniWidth;
                    float v = (y + 0.5f) / PaniniHeight;
                    Color c = new Color(0.14f + 0.14f * u, 0.14f + 0.14f * v, 0.24f, 1f);
                    if (x < 2 || x >= PaniniWidth - 2 || y < 2 || y >= PaniniHeight - 2)
                    {
                        c = blackBorder
                            ? new Color(0f, 0f, 0f, 1f)
                            : new Color(0.95f, 0.15f, 0.15f, 1f);
                    }
                    else if (y == 24 || y == 25 || y == 48 || y == 49 || y == 72 || y == 73 || y == 96 || y == 97 || y == 120 || y == 121)
                    {
                        c = new Color(0.95f * lineScale, 0.90f * lineScale, 0.25f * lineScale, 1f);
                    }
                    else if (x == 32 || x == 33 || x == 64 || x == 65 || x == 96 || x == 97 || x == 128 || x == 129 || x == 160 || x == 161 || x == 192 || x == 193 || x == 224 || x == 225)
                    {
                        c = new Color(0.20f * lineScale, 0.95f * lineScale, 0.95f * lineScale, 1f);
                    }
                    pixels[y * PaniniWidth + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private Camera CreatePaniniScene(
            Texture2D gridTex,
            float fov,
            bool ortho,
            out VolumeProfile profile,
            out PaniniProjection panini,
            out Bloom bloom,
            out Renderer quadRenderer)
        {
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            var cam = SetCamera(data, 64, out var asset);
            cam.targetTexture = Target(PaniniWidth, PaniniHeight, 24, RenderTextureFormat.ARGBFloat);
            cam.allowMSAA = false;
            cam.allowHDR = true;
            cam.orthographic = ortho;
            cam.aspect = (float)PaniniWidth / PaniniHeight;
            cam.fieldOfView = fov;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            asset.colorGradingMode = ColorGradingMode.HighDynamicRange;
            asset.colorGradingLutSize = 32;

            var mat = Mat("Universal Render Pipeline/Unlit");
            mat.SetTexture("_BaseMap", gridTex);
            mat.SetColor("_BaseColor", Color.white);
            quadRenderer = Quad(mat, 5f);
            if (ortho)
            {
                cam.orthographicSize = 1f;
                quadRenderer.transform.localScale = new Vector3(2f * cam.aspect, 2f, 1f);
            }
            else
            {
                float h = 2f * 5f * Mathf.Tan(0.5f * fov * Mathf.Deg2Rad);
                quadRenderer.transform.localScale = new Vector3(h * cam.aspect, h, 1f);
            }

            var volGo = Own(new GameObject("PaniniVolume"));
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 100f;
            profile = Own(ScriptableObject.CreateInstance<VolumeProfile>());
            vol.sharedProfile = profile;
            panini = profile.Add<PaniniProjection>(true);
            bloom = profile.Add<Bloom>(true);
            bloom.active = false;
            return cam;
        }

        private static Color[] SimulateAnalyticalPanini(Color[] src, int width, int height, float fovDeg, float distance, float cropToFit)
        {
            float fovY = fovDeg * Mathf.Deg2Rad;
            float extY = Mathf.Tan(0.5f * fovY);
            float extX = ((float)width / height) * extY;

            float viewDist = 1f + distance;
            float projHyp = Mathf.Sqrt(extX * extX + 1f);
            float cylDistMinusD = 1f / projHyp;
            float cylDist = cylDistMinusD + distance;
            float cropX = extX * cylDistMinusD * (viewDist / cylDist);
            float cropY = extY * cylDistMinusD * (viewDist / cylDist);
            float scaleF = Mathf.Min(cropX / extX, cropY / extY);
            float paniniS = Mathf.Lerp(1f, Mathf.Clamp01(scaleF), cropToFit);
            bool useGeneric = 1f - Mathf.Abs(distance) > float.Epsilon;

            var dst = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                float vy = (2f * v - 1f) * extY * paniniS;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float vx = (2f * u - 1f) * extX * paniniS;

                    float px, py;
                    if (useGeneric)
                    {
                        float vd = 1f + distance;
                        float vhSq = vx * vx + vd * vd;
                        float isectD = vx * distance;
                        float disc = Mathf.Max(vhSq - isectD * isectD, 0f);
                        float cdmd = (-isectD * vx + vd * Mathf.Sqrt(disc)) / vhSq;
                        float cd = cdmd + distance;
                        float denom = cd - distance;
                        if (Mathf.Abs(denom) < 1e-6f) denom = denom >= 0f ? 1e-6f : -1e-6f;
                        float factor = (cd / vd) / denom;
                        px = vx * factor;
                        py = vy * factor;
                    }
                    else
                    {
                        float vh = Mathf.Sqrt(vx * vx + 4f);
                        float ch = vh - (vx * vx) / vh;
                        float chf = ch / vh;
                        float cd = 2f * chf;
                        float denom = cd - 1f;
                        if (Mathf.Abs(denom) < 1e-6f) denom = denom >= 0f ? 1e-6f : -1e-6f;
                        float factor = chf / denom;
                        px = vx * factor;
                        py = vy * factor;
                    }

                    float cu = (px / extX) * 0.5f + 0.5f;
                    float cv = (py / extY) * 0.5f + 0.5f;

                    float fx = Mathf.Clamp(cu * width - 0.5f, 0f, width - 1f);
                    float fy = Mathf.Clamp(cv * height - 0.5f, 0f, height - 1f);
                    int x0 = Mathf.FloorToInt(fx);
                    int y0 = Mathf.FloorToInt(fy);
                    int x1 = Mathf.Min(x0 + 1, width - 1);
                    int y1 = Mathf.Min(y0 + 1, height - 1);
                    float tx = fx - x0;
                    float ty = fy - y0;

                    Color c00 = src[y0 * width + x0];
                    Color c10 = src[y0 * width + x1];
                    Color c01 = src[y1 * width + x0];
                    Color c11 = src[y1 * width + x1];
                    Color top = Color.Lerp(c00, c10, tx);
                    Color bot = Color.Lerp(c01, c11, tx);
                    dst[y * width + x] = Color.Lerp(top, bot, ty);
                }
            }
            return dst;
        }

        private static float FindYellowPeakY(Color[] pixels, int width, int height, int x, int yMin, int yMax)
        {
            float bestScore = -1f;
            int bestY = yMin;
            for (int y = yMin; y <= yMax; y++)
            {
                Color c = pixels[y * width + x];
                float yellowScore = c.r + c.g - c.b;
                if (yellowScore > bestScore)
                {
                    bestScore = yellowScore;
                    bestY = y;
                }
            }
            return bestY;
        }

        private static float MeanAbsDiff255(Color[] a, Color[] b)
        {
            double sum = 0.0;
            for (int i = 0; i < a.Length; i++)
                sum += Rgb(a[i], b[i]);
            return (float)(sum / a.Length);
        }

        [UnityTest]
        public IEnumerator PaniniProjection_UnitDistance_CurvesHorizontalLinesAndMatchesAnalyticalFormula()
        {
            var grid = BuildPaniniGridTexture(blackBorder: false);
            var cam = CreatePaniniScene(grid, 60f, ortho: false, out _, out var panini, out _, out _);

            panini.active = false;
            yield return null;
            cam.Render();
            var baseline = Read(cam.targetTexture);

            panini.active = true;
            panini.distance.Override(1.0f);
            panini.cropToFit.Override(1.0f);
            cam.Render();
            cam.Render();
            var warped = Read(cam.targetTexture);

            // Top horizontal yellow line (originally y=120..121) must curve downward near edges relative to center.
            // Search window [114, 141] isolates the top line cleanly from the second line (originally y=96..97).
            float yCenter = FindYellowPeakY(warped, PaniniWidth, PaniniHeight, PaniniWidth / 2, 114, 141);
            float yLeftEdge = FindYellowPeakY(warped, PaniniWidth, PaniniHeight, 8, 114, 141);
            float yRightEdge = FindYellowPeakY(warped, PaniniWidth, PaniniHeight, PaniniWidth - 9, 114, 141);
            Assert.Greater(yCenter - yLeftEdge, 6f, $"Expected top horizontal line to bend downward on left edge (center={yCenter}, left={yLeftEdge}).");
            Assert.Greater(yCenter - yRightEdge, 6f, $"Expected top horizontal line to bend downward on right edge (center={yCenter}, right={yRightEdge}).");

            // Full-frame parity against analytical cylindrical-stereographic Panini formula (verified MAE=0.02 vs Unity 6000.0.71f1 on Vulkan;
            // tolerance 1.5 / 6.0 accommodates software OpenGLCore llvmpipe 1/12-texel step-edge filtering while remaining >20x tighter than any warp error).
            var expected = SimulateAnalyticalPanini(baseline, PaniniWidth, PaniniHeight, 60f, 1.0f, 1.0f);
            Check("Panini d=1 crop=1", PaniniWidth, PaniniHeight, i => Rgb(warped[i], expected[i]), 1.5f, 6.0f);
        }

        [UnityTest]
        public IEnumerator PaniniProjection_GenericDistance_IntermediateCurvatureAndDiffersFromUnitDistance()
        {
            var grid = BuildPaniniGridTexture(blackBorder: false);
            var cam = CreatePaniniScene(grid, 60f, ortho: false, out _, out var panini, out _, out _);

            panini.active = false;
            yield return null;
            cam.Render();
            var baseline = Read(cam.targetTexture);

            panini.active = true;
            panini.distance.Override(0.5f);
            panini.cropToFit.Override(1.0f);
            cam.Render();
            cam.Render();
            var d05Crop1 = Read(cam.targetTexture);

            panini.distance.Override(0.5f);
            panini.cropToFit.Override(0.5f);
            cam.Render();
            cam.Render();
            var d05Crop05 = Read(cam.targetTexture);

            panini.distance.Override(1.0f);
            panini.cropToFit.Override(1.0f);
            cam.Render();
            cam.Render();
            var d1Crop1 = Read(cam.targetTexture);

            float diffFromOff = MeanAbsDiff255(d05Crop1, baseline);
            float diffFromUnit = MeanAbsDiff255(d05Crop1, d1Crop1);
            Assert.Greater(diffFromOff, 10f, "distance=0.5 (_GENERIC) must differ clearly from inactive baseline.");
            Assert.Greater(diffFromUnit, 2f, "distance=0.5 (_GENERIC) must differ clearly from distance=1.0 (_UNIT_DISTANCE).");

            float bend05 = FindYellowPeakY(d05Crop1, PaniniWidth, PaniniHeight, PaniniWidth / 2, 114, 141)
                         - FindYellowPeakY(d05Crop1, PaniniWidth, PaniniHeight, 8, 114, 141);
            float bend10 = FindYellowPeakY(d1Crop1, PaniniWidth, PaniniHeight, PaniniWidth / 2, 114, 141)
                         - FindYellowPeakY(d1Crop1, PaniniWidth, PaniniHeight, 8, 114, 141);
            Assert.Greater(bend05, 2f, "distance=0.5 must produce measurable curvature.");
            Assert.Greater(bend10, bend05, $"distance=1.0 curvature ({bend10}) must exceed distance=0.5 ({bend05}).");

            var exp05Crop1 = SimulateAnalyticalPanini(baseline, PaniniWidth, PaniniHeight, 60f, 0.5f, 1.0f);
            var exp05Crop05 = SimulateAnalyticalPanini(baseline, PaniniWidth, PaniniHeight, 60f, 0.5f, 0.5f);
            Check("Panini d=0.5 crop=1", PaniniWidth, PaniniHeight, i => Rgb(d05Crop1[i], exp05Crop1[i]), 1.5f, 6.0f);
            Check("Panini d=0.5 crop=0.5", PaniniWidth, PaniniHeight, i => Rgb(d05Crop05[i], exp05Crop05[i]), 1.5f, 6.0f);
        }

        [UnityTest]
        public IEnumerator PaniniProjection_CropToFit_EliminatesBlackCornersAndMatchesClampedEdgeControl()
        {
            // Part A: black border scene -> cropToFit=0 leaves black border corners, cropToFit=1 crops them out.
            var blackBorderGrid = BuildPaniniGridTexture(blackBorder: true);
            var cam = CreatePaniniScene(blackBorderGrid, 60f, ortho: false, out _, out var panini, out _, out var quadRenderer);
            panini.active = true;
            panini.distance.Override(1.0f);

            panini.cropToFit.Override(0.0f);
            yield return null;
            cam.Render();
            cam.Render();
            var uncropped = Read(cam.targetTexture);

            panini.cropToFit.Override(1.0f);
            cam.Render();
            cam.Render();
            var cropped = Read(cam.targetTexture);

            // Sample corner area (x=6, y=6): uncropped maps out-of-bounds to clamped black edge; cropped maps inside gradient!
            Color uncroppedCorner = uncropped[6 * PaniniWidth + 6];
            Color croppedCorner = cropped[6 * PaniniWidth + 6];
            Assert.Less(uncroppedCorner.r + uncroppedCorner.g + uncroppedCorner.b, 0.05f,
                $"Expected black corner with cropToFit=0, got {uncroppedCorner}.");
            Assert.Greater(croppedCorner.r + croppedCorner.g + croppedCorner.b, 0.35f,
                $"Expected non-black interior corner with cropToFit=1, got {croppedCorner}.");

            // Part B: red border scene -> cropToFit=0 matches Unity 6000.0.71f1 clamped-edge behavior (MAE < 0.5).
            // Disable the first global volume before swapping the scene texture so no stale priority-100 volume bleeds in.
            panini.active = false;
            var redBorderGrid = BuildPaniniGridTexture(blackBorder: false);
            quadRenderer.sharedMaterial.SetTexture("_BaseMap", redBorderGrid);
            cam.Render();
            var baselineRed = Read(cam.targetTexture);

            panini.active = true;
            panini.distance.Override(1.0f);
            panini.cropToFit.Override(0.0f);
            cam.Render();
            cam.Render();
            var uncroppedRed = Read(cam.targetTexture);

            var expectedRed = SimulateAnalyticalPanini(baselineRed, PaniniWidth, PaniniHeight, 60f, 1.0f, 0.0f);
            Check("Panini d=1 crop=0 clamped edge", PaniniWidth, PaniniHeight, i => Rgb(uncroppedRed[i], expectedRed[i]), 1.5f, 6.0f);
        }

        [UnityTest]
        public IEnumerator PaniniProjection_Controls_InactiveZeroDistanceSceneViewAndOrthographic()
        {
            var grid = BuildPaniniGridTexture(blackBorder: false);
            var cam = CreatePaniniScene(grid, 60f, ortho: false, out _, out var panini, out _, out var quadRenderer);

            panini.active = false;
            panini.distance.Override(0f);
            yield return null;
            cam.Render();
            var refOff = Read(cam.targetTexture);

            // Control 1: active=false with distance=1 -> no-op
            panini.active = false;
            panini.distance.Override(1.0f);
            panini.cropToFit.Override(1.0f);
            cam.Render();
            var disabledOut = Read(cam.targetTexture);
            Assert.Less(MeanAbsDiff255(disabledOut, refOff), 0.05f, "active=false must be a no-op.");

            // Control 2: active=true with distance=0 -> no-op
            panini.active = true;
            panini.distance.Override(0.0f);
            cam.Render();
            var zeroDistOut = Read(cam.targetTexture);
            Assert.Less(MeanAbsDiff255(zeroDistOut, refOff), 0.05f, "distance=0 must be a no-op.");

            // Control 3: CameraType.SceneView with distance=1 -> no-op (verified Unity 6000.0.71f1 MAE=0.000)
            cam.cameraType = CameraType.SceneView;
            panini.active = true;
            panini.distance.Override(1.0f);
            panini.cropToFit.Override(1.0f);
            cam.Render();
            var sceneViewOut = Read(cam.targetTexture);
            Assert.Less(MeanAbsDiff255(sceneViewOut, refOff), 0.05f, "SceneView camera must skip PaniniProjection.");

            // Control 4: Orthographic camera -> verified in Unity 6000.0.71f1 (applies Panini using camera.fieldOfView)
            // Reuse the single camera and global volume cleanly.
            cam.cameraType = CameraType.Game;
            cam.orthographic = true;
            cam.orthographicSize = 1f;
            quadRenderer.transform.localScale = new Vector3(2f * cam.aspect, 2f, 1f);

            panini.active = false;
            cam.Render();
            var orthoOff = Read(cam.targetTexture);

            panini.active = true;
            panini.distance.Override(1.0f);
            panini.cropToFit.Override(1.0f);
            cam.Render();
            cam.Render();
            var orthoOn = Read(cam.targetTexture);
            var expectedOrtho = SimulateAnalyticalPanini(orthoOff, PaniniWidth, PaniniHeight, 60f, 1.0f, 1.0f);
            Check("Panini orthographic parity", PaniniWidth, PaniniHeight, i => Rgb(orthoOn[i], expectedOrtho[i]), 1.5f, 6.0f);
        }

        [UnityTest]
        public IEnumerator PaniniProjection_FovAndDescriptorAspect_ScaleWarpAccurately()
        {
            var grid = BuildPaniniGridTexture(blackBorder: false);
            var cam = CreatePaniniScene(grid, 90f, ortho: false, out _, out var panini, out _, out _);
            // Explicitly set camera.aspect != target width/height to prove descriptor width/height is used (matching Unity 6000.0.71f1).
            cam.aspect = 1.0f;

            panini.active = false;
            yield return null;
            cam.Render();
            var baseline90 = Read(cam.targetTexture);

            panini.active = true;
            panini.distance.Override(1.0f);
            panini.cropToFit.Override(1.0f);
            cam.Render();
            cam.Render();
            var warped90 = Read(cam.targetTexture);

            var expected90 = SimulateAnalyticalPanini(baseline90, PaniniWidth, PaniniHeight, 90f, 1.0f, 1.0f);
            Check("Panini fov=90 descriptor aspect", PaniniWidth, PaniniHeight, i => Rgb(warped90[i], expected90[i]), 1.5f, 6.0f);
        }

        [UnityTest]
        public IEnumerator PaniniProjection_ExecutesBeforeBloom_PreservingHdrAndZeroAlloc()
        {
            var hdrGrid = BuildPaniniGridTexture(blackBorder: false, lineScale: 3.0f);
            var cam = CreatePaniniScene(hdrGrid, 60f, ortho: false, out _, out var panini, out var bloom, out _);
            bloom.active = true;
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(1.0f);
            bloom.scatter.Override(0.7f);

            panini.active = false;
            yield return null;
            cam.Render();
            cam.Render();
            var bloomOnly = Read(cam.targetTexture);

            panini.active = true;
            panini.distance.Override(1.0f);
            panini.cropToFit.Override(1.0f);
            bloom.active = false;
            cam.Render();
            cam.Render();
            var paniniOnly = Read(cam.targetTexture);

            bloom.active = true;
            cam.Render();
            cam.Render();
            var paniniAndBloom = Read(cam.targetTexture);

            // Must differ dramatically from bloom-only AND preserve HDR values (> 1.5) through Panini intermediate RT.
            Assert.Greater(MeanAbsDiff255(paniniAndBloom, bloomOnly), 20f, "Panini+Bloom must differ from Bloom-only.");
            Color center = paniniAndBloom[(PaniniHeight / 2) * PaniniWidth + (PaniniWidth / 2)];
            Assert.Greater(center.r, 1.5f, $"HDR intensity must pass unclipped through Panini into Bloom (center={center}).");

            // Order-sensitive Panini-before-Bloom control: isolate pure Bloom contribution (paniniAndBloom - paniniOnly)
            // at x = width/2 where the top HDR yellow line shifts from y=120..121 (unwarped) up to y~131 (warped).
            // If Bloom sampled unwarped sourceRT instead of Panini output, the Bloom halo peak would sit at y=120 instead.
            int midX = PaniniWidth / 2;
            int warpedLineY = Mathf.RoundToInt(FindYellowPeakY(paniniOnly, PaniniWidth, PaniniHeight, midX, 114, 141));
            Assert.GreaterOrEqual(warpedLineY, 128, $"Expected top HDR line to warp upward from y=120 to >=128, got y={warpedLineY}.");

            float bestBloomDelta = -1f;
            int bestBloomY = 115;
            for (int y = 115; y <= 141; y++)
            {
                int idx = y * PaniniWidth + midX;
                float delta = (paniniAndBloom[idx].r - paniniOnly[idx].r) + (paniniAndBloom[idx].g - paniniOnly[idx].g);
                if (delta > bestBloomDelta)
                {
                    bestBloomDelta = delta;
                    bestBloomY = y;
                }
            }
            float bloomAtUnwarpedY = (paniniAndBloom[120 * PaniniWidth + midX].r - paniniOnly[120 * PaniniWidth + midX].r)
                                   + (paniniAndBloom[120 * PaniniWidth + midX].g - paniniOnly[120 * PaniniWidth + midX].g);
            Assert.LessOrEqual(Mathf.Abs(bestBloomY - warpedLineY), 2,
                $"Bloom halo peak (y={bestBloomY}) must track the Panini-warped HDR line (y={warpedLineY}), not unwarped y=120.");
            Assert.Greater(bestBloomDelta, bloomAtUnwarpedY * 1.5f,
                $"Bloom delta at warped line (y={bestBloomY}, delta={bestBloomDelta:F3}) must exceed unwarped y=120 (delta={bloomAtUnwarpedY:F3}).");

            // Steady-state zero-alloc check on Panini hot-path math, activation query, and executor delta.
            using var exec = new UniversalPostProcessExecutor();
            var src = Target(PaniniWidth, PaniniHeight, 0, RenderTextureFormat.ARGBHalf);
            var dst = Target(PaniniWidth, PaniniHeight, 0, RenderTextureFormat.ARGBHalf);
            using var cmd = new CommandBuffer();
            var stack = VolumeManager.instance.stack;
            bloom.active = false;

            // Warm up both _UNIT_DISTANCE and _GENERIC paths before measuring.
            panini.distance.Override(1.0f);
            VolumeManager.instance.Update(stack, cam.transform, 1);
            exec.Execute(cmd, src, dst, stack, PaniniWidth, PaniniHeight, PaniniWidth, PaniniHeight, true);
            cmd.Clear();

            panini.distance.Override(0.5f);
            VolumeManager.instance.Update(stack, cam.transform, 1);
            exec.Execute(cmd, src, dst, stack, PaniniWidth, PaniniHeight, PaniniWidth, PaniniHeight, true);
            cmd.Clear();

            // 1. Hot-path CPU math + Volume query must allocate strictly 0 B over 500 calls.
            float acc = 0f;
            long mathBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 500; i++)
            {
                if (UniversalPostProcessExecutor.HasActivePostProcess(stack, false))
                {
                    Vector2 ve = UniversalPostProcessExecutor.CalcPaniniViewExtents(60f, PaniniWidth, PaniniHeight);
                    Vector2 ce = UniversalPostProcessExecutor.CalcPaniniCropExtents(ve, 0.5f);
                    acc += ce.x + ce.y;
                }
            }
            long mathAllocated = GC.GetAllocatedBytesForCurrentThread() - mathBefore;
            Assert.Greater(acc, 0f);
            Assert.AreEqual(0L, mathAllocated, $"Panini CPU math/query allocated {mathAllocated} bytes over 500 iterations.");

            // 2. Steady-state executor path with Panini active must allocate strictly 0 B.
            panini.active = true;
            panini.distance.Override(0.5f);
            VolumeManager.instance.Update(stack, cam.transform, 1);
            exec.Execute(cmd, src, dst, stack, PaniniWidth, PaniniHeight, PaniniWidth, PaniniHeight, true);
            cmd.Clear();

            long execBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++)
            {
                exec.Execute(cmd, src, dst, stack, PaniniWidth, PaniniHeight, PaniniWidth, PaniniHeight, true);
                cmd.Clear();
            }
            long execAllocated = GC.GetAllocatedBytesForCurrentThread() - execBefore;
            Assert.AreEqual(0L, execAllocated,
                $"Steady-state Panini executor path allocated {execAllocated} bytes over 64 Execute calls.");
        }
    }
}
