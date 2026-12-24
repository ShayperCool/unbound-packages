using System.Collections;
using NUnit.Framework;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Tests
{
    public sealed class STPReconstructionTests
    {
        const int Width = 64, Height = 48, OutWidth = 80, OutHeight = 60;
        const float Period = 4f;

        sealed class TestAsset : RenderPipelineAsset<Pipeline>
        {
            public System.Action<ScriptableRenderContext, Camera> draw;
            protected override RenderPipeline CreatePipeline() => new Pipeline(this);
        }

        sealed class Pipeline : RenderPipeline
        {
            readonly TestAsset asset;
            public Pipeline(TestAsset asset) => this.asset = asset;
            protected override void Render(ScriptableRenderContext context, Camera[] cameras)
            {
                foreach (var camera in cameras)
                    asset.draw(context, camera);
            }
        }

        [UnityTest]
        public IEnumerator OppositeHaltonPhasesReconstructTheSamePixelCenters() =>
            CheckSequence(Vector2.zero, true, false);

        [UnityTest]
        public IEnumerator StationaryFineLinesRetainContrastOverHistory() =>
            CheckSequence(Vector2.zero, false, true);

        [UnityTest]
        public IEnumerator MovingVerticalLinesRetainContrastAtHalfPixelSteps() =>
            CheckSequence(new Vector2(0.5f, 0f), false, true, true);

        [UnityTest]
        public IEnumerator ReprojectedEdgesTrackHorizontalAndVerticalMotion() =>
            CheckSequence(new Vector2(1f, -1f), false, false);

        [UnityTest]
        public IEnumerator MovingAndStationaryPhasesAtFourFifthsScale() =>
            CheckCameraPan(1024, 64, new[] { .0087f, -.3107f, -.0144f, -.3284f });

        [UnityTest]
        public IEnumerator MovingAndStationaryPhasesAtNativeScale() =>
            CheckCameraPan(1280, 80, new[] { .0139f, -.3245f, -.0290f, -.3121f });

        [UnityTest]
        public IEnumerator PeakNormalizedHdrAndColorSurviveResolve() =>
            CheckCameraPan(1280, 80, null, FieldSequence.Reset);

        [UnityTest]
        public IEnumerator RepeatedFlickerConvergesButAnIsolatedFlashClears() =>
            CheckCameraPan(1280, 80, null, FieldSequence.Alternating);

        [UnityTest]
        public IEnumerator HdrStepDoesNotAmplifyCubicOvershootAfterReset() =>
            CheckCameraPan(1280, 80, null, FieldSequence.Edge);

        [UnityTest]
        public IEnumerator FractionalPanSuppressesPersistentHighFrequencyHalos() =>
            CheckCameraPan(1280, 80, null, FieldSequence.Fractional);

        [UnityTest]
        public IEnumerator StaticColorGratingAtFourFifthsScale() =>
            CheckCameraPan(64, 64, null, FieldSequence.Grating);

        [UnityTest]
        public IEnumerator StaticColorGratingAtNativeScale() =>
            CheckCameraPan(80, 80, null, FieldSequence.Grating);

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator OppositeMotionBinsRetainExactBoundaries()
        {
            // The reference pan changes plateaus immediately after each
            // squared boundary on both sides of zero. Exercise the sample
            // below, the exact tie and the sample above at half precision.
            const int width = 64, height = 32;
            var setup = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(
                "Packages/com.unity.render-pipelines.core/Runtime/STP/StpSetup.compute");
            Assert.IsNotNull(setup);
            var flow = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true);
            var image = new Texture2D(width, height, TextureFormat.RGBAFloat, false, true);
            var encoded = new RenderTexture(width, height, 0, RenderTextureFormat.ARGBHalf,
                RenderTextureReadWrite.Linear) { enableRandomWrite = true };
            var velocity = new RenderTexture(width, height, 0, RenderTextureFormat.RGHalf,
                RenderTextureReadWrite.Linear) { enableRandomWrite = true };
            var previous = RenderTexture.active;
            try
            {
                var input = new Color[width * height];
                for (int y = 0; y < height; ++y)
                for (int x = 0; x < width; ++x)
                {
                    int root = 64 + 4 * (x / 8);
                    float speed = (root * root + 8 * (x % 8 - 3)) / 1048576f;
                    if (x % 8 == 0) speed = 0;
                    input[y * width + x] = new Color(speed, -speed, 0, 1);
                }
                flow.SetPixels(input);
                flow.Apply();
                encoded.Create();
                velocity.Create();
                int kernel = setup.FindKernel("StpSetup");
                setup.SetVector("_StpSizeParams", new Vector4(width, height, width, height));
                setup.SetVector("_StpPlatformParams", new Vector4(0, 0, 1, 0));
                setup.SetTexture(kernel, "_StpInputColor", flow);
                setup.SetTexture(kernel, "_StpInputMotion", flow);
                setup.SetTexture(kernel, "_StpInputDepth", Texture2D.blackTexture);
                setup.SetTexture(kernel, "_StpSetupOut", encoded);
                setup.SetTexture(kernel, "_StpVelocityOut", velocity);
                setup.Dispatch(kernel, width / 8, height / 8, 1);
                yield return null;
                RenderTexture.active = velocity;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                // Only RG are defined by the velocity format.
                var samples = image.GetPixels();
                for (int i = 0; i < samples.Length; ++i) samples[i].b = 0;
                ReadbackChecks.CheckImage(samples, width, height, (x, y) =>
                {
                    if (x % 8 == 0) return Color.black;
                    int bin = 64 + 4 * (x / 8) - (x % 8 <= 3 ? 1 : 0);
                    float pos = bin / 1024f, neg = (bin + 1) / 1024f;
                    return new Color(pos * pos, -neg * neg, 0);
                }, "Signed motion", 4e-6f, 5e-6f, 5e-6f);
            }
            finally
            {
                RenderTexture.active = previous;
                encoded.Release();
                velocity.Release();
                Object.DestroyImmediate(velocity);
                Object.DestroyImmediate(encoded);
                Object.DestroyImmediate(image);
                Object.DestroyImmediate(flow);
            }
        }
#endif

        enum FieldSequence { None, Reset, Alternating, Edge, Fractional, Grating }

        // Two independent FP16 readbacks of the 60th frame were identical.
        // Every row has a left border transient, followed by repetitions of
        // one 32-pixel period. The scale preserves every sampled value exactly.
        static readonly ushort[] FractionalPan = {
            10808, 8848, 8688, 8800, 8164, 6832, 6880, 7636, 7948, 8656, 8624, 8192, 10776, 10536, 7712, 7372,
            8136, 7648, 6824, 6132, 4496, 5024, 6612, 4352, 2362, 4740, 6864, 6604, 6976, 7336, 8560, 10624,
            9864, 7516, 8568, 10256, 8360, 6408, 6488, 7084, 8056, 8248, 6828, 6968, 10240, 10544, 8328, 8256,
            9336, 9240, 8064, 5392, 3802, 5104, 5480, 2926, 1865, 4360, 6500, 6332, 6588, 7148, 8624, 10848,
            9712, 7536, 8616, 10320, 8368, 6368, 6436, 7116, 8112, 8304, 6740, 6996, 10296, 10680, 8248, 8176,
            9496, 9272, 8024, 5348, 3838, 5180, 5568, 2898, 1843, 4384, 6552, 6300, 6524, 7276, 8680, 10480,
            9656, 7644, 8600, 10128, 8344, 6404, 6520, 7240, 7860, 8036, 7028, 7132, 10144, 10520, 8440, 8208,
            9432, 9296, 7712, 5468, 4156, 4756, 4956, 3118, 2170, 4496, 6456, 6376, 6524, 7436, 8872, 10328,
            9488, 7888, 8640, 9616, 8160, 6480, 6580, 7260, 7752, 7812, 7088, 7652, 9984, 10080, 8536, 8472,
            9256, 9048, 7580, 5308, 4168, 4644, 4676, 3156, 2630, 4696, 6320, 6352, 6696, 7604, 9040, 10224,
            9360, 8104, 8584, 9256, 7944, 6544, 6688, 7300, 7528, 7716, 7316, 7776, 9600, 9888, 8624, 8504,
            9224, 8856, 7192, 5400, 4316, 4420, 4432, 3366, 2850, 4740, 6312, 6396, 6780, 7756, 9040, 9912,
            9360, 8224, 8528, 8960, 7848, 6628, 6748, 7356, 7496, 7612, 7412, 7992, 9600, 9632, 8688, 8680,
            9256, 8808, 7096, 5300, 4376, 4448, 4240, 3256, 3058, 4864, 6276, 6396, 6772, 7848, 9168, 9912,
            9184, 8240, 8648, 8904, 7776, 6708, 6764, 7356, 7500, 7560, 7360, 7988, 9648, 9696, 8640, 8672,
            9256, 8808, 7100, 5260, 4372, 4448, 4240, 3256, 3058, 4864, 6272, 6412, 6740, 7840, 9176, 9848,
            9120, 8232, 8648, 8904, 7868, 6724, 6760, 7396, 7556, 7560, 7316, 7984, 9592, 9688, 8640, 8616,
            9296, 8880, 7072, 5184, 4324, 4444, 4240, 3284, 3056, 4864, 6276, 6396, 6728, 7884, 9232, 9912,
            9184, 8192, 8632, 8960, 7828, 6720, 6716, 7344, 7552, 7560, 7316, 7984, 9592, 9688, 8640, 8624,
            9240, 8864, 7112, 5228, 4332, 4444, 4236, 3312, 3086, 4864, 6356, 6444, 6692, 7828, 9224, 9848,
            9120, 8240, 8600, 8904, 7776, 6712, 6720, 7348, 7500, 7560, 7360, 8040, 9600, 9744, 8704, 8632,
            9232, 8920, 7120, 5228, 4332, 4444, 4236, 3312, 3086, 4864, 6356, 6444, 6692, 7828, 9224, 9848
        };

        // Flat fields from two independent linear FP16 reference captures.
        // Saturated and unequal channels distinguish a shared RGB peak from
        // applying three separate transfer curves. Check the complete frame.
        static bool CheckFrame(Color[] data, int width, int height, Color expected, float tolerance = 0, bool edge = false, bool fractional = false)
        {
            float total = 0, worst8 = 0, worst32 = 0;
            for (int by = 0; by < height; by += 32)
            for (int bx = 0; bx < width; bx += 32)
            {
                float tile = 0;
                int bottom = Mathf.Min(height, by + 32);
                int right = Mathf.Min(width, bx + 32);
                for (int y = by; y < bottom; y += 8)
                for (int x = bx; x < right; x += 8)
                {
                    float patch = 0;
                    for (int j = y; j < y + 8; j++)
                    for (int i = x; i < x + 8; i++)
                    {
                        // At the first Halton phase the reference step has
                        // one intermediate column on the bright side.
                        Color target = edge && i >= width / 2 - 1
                            ? (i == width / 2 - 1 ? Color.white * .24975586f : Color.black)
                            : expected;
                        if (fractional)
                            target = Color.white * (FractionalPan[i < 320 ? i : 320 + i % 32] / 16384f);
                        Color delta = data[j * width + i] - target;
                        patch += (Mathf.Abs(delta.r) + Mathf.Abs(delta.g) + Mathf.Abs(delta.b)) / 3f;
                    }
                    worst8 = Mathf.Max(worst8, patch / 64);
                    tile += patch;
                }
                worst32 = Mathf.Max(worst32, tile / ((right - bx) * (bottom - by)));
                total += tile;
            }
            float mae = total / (width * height);
            // One half-precision step near the reference peak, with an
            // absolute floor for dim values. No registration or cropping.
            float unit = tolerance > 0 ? tolerance : Mathf.Max(0.0001f, expected.maxColorComponent / 1024f);
            Debug.Log($"STP frame {expected} mean {mae:G5} tile8 {worst8:G5} tile32 {worst32:G5}");
            if (fractional)
                return mae < .043f && worst8 < .065f && worst32 < .049f;
            if (edge)
                return mae < .025f && worst8 < .16f && worst32 < .07f;
            return mae < unit && worst8 < 2 * unit && worst32 < 2 * unit;
        }

        // Fourier phase of a translating, band-limited test chart. The reference
        // values are measured in output pixels relative to the ideal projection.
        // Opposite velocities distinguish signed encoding from a fixed UV offset.
        static IEnumerator CheckCameraPan(int width, int height, float[] reference, FieldSequence fields = FieldSequence.None)
        {
            const int outputHeight = 80, bands = 4;
            int outputWidth = fields == FieldSequence.Grating ? 80 : 1280;
            const int start = 320, length = 640, tileSize = 32;
            const float frequency = 2 * Mathf.PI / tileSize;
            int[] speeds = { 0, 8, -8, 5 };
            var previous = GraphicsSettings.defaultRenderPipeline;
            var target = RenderTexture.active;
            var asset = ScriptableObject.CreateInstance<TestAsset>();
            var go = new GameObject("Phase camera");
            var camera = go.AddComponent<Camera>();
            camera.enabled = false;
            var graph = new RenderGraph("Pan");
            var history = new STP.HistoryContext();
            var handles = new RTHandleSystem();
            handles.Initialize(outputWidth, outputHeight);
            var source = handles.Alloc(width, height, colorFormat: GraphicsFormat.R16G16B16A16_SFloat);
            var velocity = handles.Alloc(width, height, colorFormat: GraphicsFormat.R16G16_SFloat);
            var depth = handles.Alloc(width, height, colorFormat: GraphicsFormat.R32_SFloat);
            var output = handles.Alloc(outputWidth, outputHeight, colorFormat: GraphicsFormat.R16G16B16A16_SFloat, enableRandomWrite: true);
            var input = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true);
            var result = new Texture2D(outputWidth, outputHeight, TextureFormat.RGBAFloat, false, true);
            var pixels = new Color[width * height];
            var info = new STP.HistoryUpdateInfo
            {
                preUpscaleSize = new Vector2Int(width, height),
                postUpscaleSize = new Vector2Int(outputWidth, outputHeight)
            };
            var views = new STP.PerViewConfig[1];
            int frame = 0;
            try
            {
                asset.draw = (context, cam) =>
                {
                    if (cam != camera) return;
                    var cmd = CommandBufferPool.Get("Pan");
                    try
                    {
                        bool valid = history.Update(ref info);
                        graph.BeginRecording(new RenderGraphParameters
                        {
                            executionName = "Pan", scriptableRenderContext = context,
                            commandBuffer = cmd, currentFrameIndex = frame
                        });
                        var view = cam.worldToCameraMatrix;
                        var proj = cam.nonJitteredProjectionMatrix;
                        views[0] = new STP.PerViewConfig
                        {
                            currentView = view, lastView = view, lastLastView = view,
                            currentProj = proj, lastProj = proj, lastLastProj = proj
                        };
                        var config = new STP.Config
                        {
                            inputColor = graph.ImportTexture(source), inputMotion = graph.ImportTexture(velocity),
                            inputDepth = graph.ImportTexture(depth), destination = graph.ImportTexture(output),
                            historyContext = history, currentImageSize = info.preUpscaleSize,
                            priorImageSize = info.preUpscaleSize, outputImageSize = info.postUpscaleSize,
                            frameIndex = frame, hasValidHistory = valid && fields != FieldSequence.Reset && !(fields == FieldSequence.Alternating && frame == 8), numActiveViews = 1,
                            perViewConfigs = views, enableMotionScaling = true, noiseTexture = Texture2D.grayTexture,
                            nearPlane = cam.nearClipPlane, farPlane = cam.farClipPlane,
                            deltaTime = 1f / 60, lastDeltaTime = 1f / 60
                        };
                        STP.Execute(graph, ref config);
                        graph.EndRecordingAndExecute();
                        graph.EndFrame();
                        context.ExecuteCommandBuffer(cmd);
                        context.Submit();
                    }
                    finally { CommandBufferPool.Release(cmd); }
                };
                GraphicsSettings.defaultRenderPipeline = asset;
                yield return null;
                if (fields == FieldSequence.Grating)
                {
                    Graphics.Blit(Texture2D.blackTexture, velocity.rt);
                    Graphics.Blit(Texture2D.grayTexture, depth.rt);
                    // A stationary chart with independent horizontal and vertical
                    // phases. Keep the outer pixels, including clipped footprints.
                    Color[] prior = null;
                    var errors = new Color[outputWidth * outputHeight];
                    for (; frame <= 24; ++frame)
                    {
                        Vector2 jitter = STP.Jit16(frame);
                        for (int y = 0; y < height; ++y)
                        for (int x = 0; x < width; ++x)
                        {
                            float u = (x + .5f + jitter.x) * outputWidth / width - .5f;
                            float v = (y + .5f + jitter.y) * outputHeight / height - .5f;
                            float r = .5f + .4f * Mathf.Cos(Mathf.PI * u / 8);
                            float g = .5f + .4f * Mathf.Sin(Mathf.PI * v / 8);
                            pixels[y * width + x] = new Color(r, g, (r + g) * .5f, 1);
                        }
                        input.SetPixels(pixels);
                        input.Apply();
                        Graphics.CopyTexture(input, source.rt);
                        camera.Render();
                        yield return null;
                        if (frame < 8) continue;
                        RenderTexture.active = output.rt;
                        result.ReadPixels(new Rect(0, 0, outputWidth, outputHeight), 0, 0);
                        result.Apply();
                        var current = result.GetPixels();
                        int center = outputWidth * (outputHeight / 2) + outputWidth / 2;
                        Assert.Greater(Mathf.Abs(current[center].r - current[center + 8].r), .4f);
                        if (prior != null)
                        {
                            for (int i = 0; i < current.Length; ++i)
                            {
                                Color d = current[i] - prior[i];
                                errors[i] += new Color(Mathf.Abs(d.r), Mathf.Abs(d.g), Mathf.Abs(d.b)) * (255f / 16);
                            }
                        }
                        prior = current;
                    }
                    ReadbackChecks.CheckImage(errors, outputWidth, outputHeight, (x, y) => Color.black,
                        $"Static grating {width}", .45f, .8f, .8f);
                    yield break;
                }
                bool fractional = fields == FieldSequence.Fractional;
                if (!fractional && fields != FieldSequence.None)
                {
                    Graphics.Blit(Texture2D.blackTexture, velocity.rt);
                    Graphics.Blit(Texture2D.grayTexture, depth.rt);
                    var swatches = new (Color input, Color expected)[]
                    {
                        (Color.black, Color.black),
                        (Color.gray, Color.gray),
                        (Color.white, Color.white * 0.9970703125f),
                        (new Color(.125f, .875f, .0625f), new Color(.12512207f, .87255859f, .06262207f)),
                        (Color.white * 8, Color.white * 7.984375f),
                        (Color.white * 64, Color.white * 63.03125f),
                        (Color.white * 512, Color.white * 508.75f)
                    };
                    // Native-scale FP16 readback at 60 Hz. The first two
                    // cycles include startup. Reset on frame eight, hold still,
                    // then flash once. A blend on the return would leave a trail.
                    float[] playback = { .5f, .99561f, .62549f, .79102f, .64502f, .79102f, .65723f, .75668f,
                                         .5f, .5f, .5f, .5f, .99707f, .50049f };
                    bool alternate = fields == FieldSequence.Alternating;
                    bool edge = fields == FieldSequence.Edge;
                    bool withinLimits = true;
                    for (; frame < (edge ? 1 : alternate ? playback.Length : swatches.Length); ++frame)
                    {
                        bool bright = frame < 8 ? frame % 2 == 1 : frame == 12;
                        var value = alternate ? (bright ? Color.white : Color.gray) : swatches[frame].input;
                        var expected = alternate ? Color.white * playback[frame] : swatches[frame].expected;
                        if (edge) expected = Color.white * 63.03125f;
                        for (int i = 0; i < pixels.Length; i++)
                            pixels[i] = edge ? (i % width < width / 2 ? Color.white * 64 : Color.black) : value;
                        input.SetPixels(pixels);
                        input.Apply();
                        Graphics.CopyTexture(input, source.rt);
                        camera.Render();
                        yield return null;
                        RenderTexture.active = output.rt;
                        result.ReadPixels(new Rect(0, 0, outputWidth, outputHeight), 0, 0);
                        result.Apply();
                        RenderTexture.active = target;
                        // Feedback varies with sample phase. Limit the
                        // approximation to 12% of the 0.5 radiance step.
                        float error = alternate ? (frame >= 2 && frame < 8 ? .06f : .004f) : 0;
                        withinLimits &= CheckFrame(result.GetPixels(), outputWidth, outputHeight, expected, error, edge);
                    }
                    Assert.IsTrue(withinLimits, "A field exceeded its full-frame or tile error limit. See the per-frame metrics.");
                    yield break;
                }
                int bandSize = pixels.Length / bands;
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color((fractional ? 3.25f : speeds[i / bandSize]) / outputWidth, 0, 0, 1);
                input.SetPixels(pixels);
                input.Apply();
                Graphics.Blit(input, velocity.rt);
                Graphics.Blit(Texture2D.grayTexture, depth.rt);
                for (; frame < (fractional ? 60 : 8); frame++)
                {
                    float jitter = HaltonSequence.Get(frame, 2) - .5f;
                    for (int b = 0; b < bands; b++)
                    {
                        for (int x = 0; x < width; x++)
                        {
                            float u = (x + .5f + jitter) * outputWidth / width;
                            float value = .5f + .2f * Mathf.Sin((u - frame * speeds[b]) * frequency);
                            if (fractional)
                            {
                                // A translating comb with both low and high frequencies.
                                float wave = (u - 3.25f * frame) * 2 * Mathf.PI / 32;
                                value = .45f + .10f * Mathf.Sin(wave) + .12f * Mathf.Cos(2 * wave)
                                    + .1f * Mathf.Cos(7 * wave) + .09f * Mathf.Sin(10 * wave);
                            }
                            pixels[b * bandSize + x] = new Color(value, value, value, 1);
                        }
                        for (int i = width; i < bandSize; i += width)
                            System.Array.Copy(pixels, b * bandSize, pixels, b * bandSize + i, width);
                    }
                    input.SetPixels(pixels);
                    input.Apply();
                    Graphics.CopyTexture(input, source.rt);
                    camera.Render();
                    yield return null;
                }
                RenderTexture.active = output.rt;
                result.ReadPixels(new Rect(0, 0, outputWidth, outputHeight), 0, 0);
                result.Apply();
                var data = result.GetPixels();
                if (fractional)
                {
                    Assert.IsTrue(CheckFrame(data, outputWidth, outputHeight, default, fractional: true));
                    yield break;
                }
                float worstPhase = 0, minContrast = float.PositiveInfinity, total = 0, worstTile = 0;
                for (int b = 0; b < bands; b++)
                {
                    float re = 0, im = 0;
                    for (int left = start; left < start + length; left += tileSize)
                    {
                        float tile = 0;
                        for (int x = left; x < left + tileSize; x++)
                        {
                            float a = (x + .5f - (frame - 1) * speeds[b]) * frequency;
                            float expected = .5f + .2f * Mathf.Sin(a - frequency * reference[b]);
                            int row = b * (outputHeight / bands) + 10;
                            float value = data[row * outputWidth + x].r - .5f;
                            re += value * Mathf.Sin(a);
                            im += value * Mathf.Cos(a);
                            for (int y = row - 4; y < row + 4; y++)
                            {
                                Color c = data[y * outputWidth + x];
                                tile += (Mathf.Abs(c.r - expected) + Mathf.Abs(c.g - expected) + Mathf.Abs(c.b - expected)) / 3;
                            }
                        }
                        total += tile;
                        worstTile = Mathf.Max(worstTile, tile / (8 * tileSize));
                    }
                    float phase = -Mathf.Atan2(im, re) / frequency;
                    float contrast = Mathf.Sqrt(re * re + im * im) / (.1f * length);
                    worstPhase = Mathf.Max(worstPhase, Mathf.Abs(phase - reference[b]));
                    minContrast = Mathf.Min(minContrast, contrast);
                    Debug.Log($"Pan {width} speed {speeds[b]} phase {phase:F4} expected {reference[b]:F4} contrast {contrast:F4}");
                }
                float mae = total / (length * bands * 8);
                Debug.Log($"Pan {width} phase error {worstPhase:F4} mean {mae:F5} tile {worstTile:F5}");
                Assert.Less(worstPhase, .1f);
                Assert.Greater(minContrast, .98f);
                Assert.Less(mae, .004f);
                Assert.Less(worstTile, .007f);
            }
            finally
            {
                RenderTexture.active = target;
                GraphicsSettings.defaultRenderPipeline = previous;
                graph.Cleanup();
                history.Dispose();
                source.Release();
                velocity.Release();
                depth.Release();
                output.Release();
                handles.Dispose();
                Object.DestroyImmediate(input);
                Object.DestroyImmediate(result);
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(asset);
            }
        }

        // Sample a continuous scene at the perspective projection's shifted input centers.
        // Its edges have a one-input-texel coverage ramp. Integrating the step measures
        // subpixel edge displacement without depending on which sample wins a threshold tie.
        static float Pattern(float x, float y, float edgeX, float edgeY, bool stripes, bool vertical)
        {
            if (stripes)
                return 0.5f + 0.4f * Mathf.Sin((vertical ? x - edgeX : y) * (2f * Mathf.PI / Period));
            return 0.5f * (Mathf.Clamp01((x - edgeX) * Width / OutWidth + 0.5f)
                         + Mathf.Clamp01((y - edgeY) * Height / OutHeight + 0.5f));
        }

        static IEnumerator CheckSequence(Vector2 step, bool reset, bool stripes, bool vertical = false)
        {
            var oldPipeline = GraphicsSettings.defaultRenderPipeline;
            var oldTarget = RenderTexture.active;
            var asset = ScriptableObject.CreateInstance<TestAsset>();
            var go = new GameObject("Reconstruction Camera");
            var camera = go.AddComponent<Camera>();
            camera.enabled = false;
            var graph = new RenderGraph("Reconstruction");
            var history = new STP.HistoryContext();
            var handles = new RTHandleSystem();
            handles.Initialize(OutWidth, OutHeight);
            var source = handles.Alloc(Width, Height, colorFormat: GraphicsFormat.R16G16B16A16_SFloat);
            var motion = handles.Alloc(Width, Height, colorFormat: GraphicsFormat.R16G16_SFloat);
            var output = handles.Alloc(OutWidth, OutHeight, colorFormat: GraphicsFormat.R16G16B16A16_SFloat, enableRandomWrite: true);
            var upload = new Texture2D(Width, Height, TextureFormat.RGBAHalf, false, true) { filterMode = FilterMode.Point };
            var readback = new Texture2D(OutWidth, OutHeight, TextureFormat.RGBAFloat, false, true);
            var pixels = new Color[Width * Height];
            var info = new STP.HistoryUpdateInfo
            {
                preUpscaleSize = new Vector2Int(Width, Height),
                postUpscaleSize = new Vector2Int(OutWidth, OutHeight)
            };
            int frame = 1;
            try
            {
                asset.draw = (context, cam) =>
                {
                    if (cam != camera) return;
                    var cmd = CommandBufferPool.Get("Reconstruction");
                    try
                    {
                        bool valid = history.Update(ref info);
                        graph.BeginRecording(new RenderGraphParameters
                        {
                            executionName = "Reconstruction",
                            scriptableRenderContext = context,
                            commandBuffer = cmd,
                            currentFrameIndex = frame
                        });
                        var config = new STP.Config
                        {
                            inputColor = graph.ImportTexture(source),
                            inputMotion = graph.ImportTexture(motion),
                            destination = graph.ImportTexture(output),
                            historyContext = history,
                            currentImageSize = info.preUpscaleSize,
                            priorImageSize = info.preUpscaleSize,
                            outputImageSize = info.postUpscaleSize,
                            frameIndex = frame,
                            hasValidHistory = valid && !reset
                        };
                        STP.Execute(graph, ref config);
                        graph.EndRecordingAndExecute();
                        graph.EndFrame();
                        context.ExecuteCommandBuffer(cmd);
                        context.Submit();
                    }
                    finally { CommandBufferPool.Release(cmd); }
                };
                GraphicsSettings.defaultRenderPipeline = asset;
                yield return null;
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color(step.x / OutWidth, step.y / OutHeight, 0f, 0f);
                upload.SetPixels(pixels);
                upload.Apply();
                Graphics.Blit(upload, motion.rt);
                float worstX = 0f, worstY = 0f, minContrast = float.PositiveInfinity, maxContrast = 0f;
                float worstMean = 0f, worstBlock = 0f;
                for (; frame <= 16; frame++)
                {
                    float jx = HaltonSequence.Get(frame - 1, 2) - 0.5f;
                    float jy = HaltonSequence.Get(frame - 1, 3) - 0.5f;
                    float edgeX = 32.25f + (frame - 1) * step.x;
                    float edgeY = 37.75f + (frame - 1) * step.y;
                    for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++)
                    {
                        float u = (x + 0.5f + jx) * OutWidth / Width;
                        float v = (y + 0.5f + jy) * OutHeight / Height;
                        float value = Pattern(u, v, edgeX, edgeY, stripes, vertical);
                        pixels[y * Width + x] = new Color(value, value, value, 1f);
                    }
                    upload.SetPixels(pixels);
                    upload.Apply();
                    // Copy exactly. A filtered upload can attenuate the very frequencies being tested.
                    Graphics.CopyTexture(upload, source.rt);
                    camera.Render();
                    yield return null;
                    RenderTexture.active = output.rt;
                    readback.ReadPixels(new Rect(0, 0, OutWidth, OutHeight), 0, 0);
                    readback.Apply();
                    RenderTexture.active = oldTarget;
                    if (stripes ? frame < 8 : !reset && frame == 1) continue;

                    // Compare the whole interior, including the intersection. Exclude
                    // clamped borders and cover complete periods with 8x8 blocks.
                    var result = readback.GetPixels();
                    float error = 0f, response = 0f;
                    const int area = 64 * 40;
                    for (int by = 10; by < 50; by += 8)
                    for (int bx = 8; bx < 72; bx += 8)
                    {
                        float block = 0f;
                        for (int y = by; y < by + 8; y++)
                        for (int x = bx; x < bx + 8; x++)
                        {
                            float expected = Pattern(x + 0.5f, y + 0.5f, edgeX, edgeY, stripes, vertical);
                            Color c = result[y * OutWidth + x];
                            block += (Mathf.Abs(c.r - expected) + Mathf.Abs(c.g - expected) + Mathf.Abs(c.b - expected)) / 3f;
                            response += ((c.r + c.g + c.b) / 3f - 0.5f) * (expected - 0.5f);
                        }
                        worstBlock = Mathf.Max(worstBlock, block / 64f);
                        error += block;
                    }
                    worstMean = Mathf.Max(worstMean, error / area);
                    if (stripes)
                    {
                        // Project onto the known phase. Aliasing cannot count as contrast.
                        float contrast = response / (area * 0.5f * 0.4f * 0.4f);
                        minContrast = Mathf.Min(minContrast, contrast);
                        maxContrast = Mathf.Max(maxContrast, contrast);
                    }
                    else
                    {
                        float measuredX = OutWidth - 8, measuredY = OutHeight - 8;
                        for (int x = 8; x < OutWidth - 8; x++)
                            measuredX -= 2f * result[8 * OutWidth + x].r;
                        for (int y = 8; y < OutHeight - 8; y++)
                            measuredY -= 2f * result[y * OutWidth + 8].r;
                        worstX = Mathf.Max(worstX, Mathf.Abs(measuredX - edgeX));
                        worstY = Mathf.Max(worstY, Mathf.Abs(measuredY - edgeY));
                    }
                }
                Debug.Log(stripes
                    ? $"STP contrast {minContrast:F4}..{maxContrast:F4}, mean {worstMean:F4}, block {worstBlock:F4}"
                    : $"STP edges {worstX:F4}, {worstY:F4}, mean {worstMean:F4}, block {worstBlock:F4}");
                if (stripes)
                {
                    // A steady view has enough independent samples to resolve
                    // the pattern without repeated fractional history filtering.
                    Assert.GreaterOrEqual(minContrast, step == Vector2.zero ? 0.90f : 0.80f, "In-phase contrast at a four-pixel period");
                    Assert.LessOrEqual(maxContrast, 1.10f, "Four-pixel contrast overshoot");
                }
                else
                {
                    Assert.Less(worstX, 0.25f, "Horizontal edge displacement in output pixels");
                    Assert.Less(worstY, 0.25f, "Vertical edge displacement in output pixels");
                }
                // A one-pixel offset of a half-intensity edge costs 0.0625
                // per intersected tile, and at least 0.0078 across the interior.
                Assert.Less(worstMean, stripes ? 0.08f : 0.0078f, "Interior RGB MAE");
                Assert.Less(worstBlock, stripes ? 0.10f : 0.0625f, "Worst 8x8 RGB MAE");
            }
            finally
            {
                RenderTexture.active = oldTarget;
                GraphicsSettings.defaultRenderPipeline = oldPipeline;
                graph.Cleanup();
                history.Dispose();
                source.Release();
                motion.Release();
                output.Release();
                handles.Dispose();
                Object.DestroyImmediate(upload);
                Object.DestroyImmediate(readback);
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(asset);
            }
        }
    }
}
