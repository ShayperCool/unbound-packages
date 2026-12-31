using System.Collections;
using NUnit.Framework;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Universal.Tests
{
    public partial class UniversalGpuParityTests
    {
        [UnityTest]
        public IEnumerator TransparentSurfaceIgnoresOpaqueOcclusion()
        {
            const int size = 64;
            var material = Mat("Hidden/Universal Tests/Surface Visibility");
            var visibility = Pattern(size, 1, x => x < size / 2 ? Color.white * .25f : Color.white);
            visibility.filterMode = FilterMode.Point;
            var target = Target(size, size);
            material.SetTexture("_ScreenSpaceOcclusionTexture", visibility);
            material.SetVector("_AmbientOcclusionParam", new Vector4(1, 0, 0, .5f));
            foreach (bool transparent in new[] { false, true })
            {
                if (transparent) material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                Graphics.Blit(Texture2D.whiteTexture, target, material, 0);
                yield return null;
                var pixels = Read(target);
                Check("Opaque depth visibility, transparent=" + transparent, size, size, i =>
                {
                    var expected = !transparent && i % size < size / 2
                        ? new Color(.25f, .625f, 0) : new Color(1, 1, 0);
                    return Rgb(pixels[i], expected);
                }, .05f, .1f);
            }
        }

        [UnityTest]
        public IEnumerator FinalAntialiasingFiltersNarrowLinesByLocalContrast()
        {
            const int n = 64;
            var mat = Mat("Hidden/Universal Render Pipeline/FinalPost");
            var target = Target(n, n);
            // The high-contrast stripe retains 64% in a 6000.0.71f1 readback.
            // A line at 1/64 intensity is below the measured edge threshold.
            var src = Pattern(n, n, i => Color.white *
                (i % 16 == 8 ? (i % n < n / 2 ? 1 : 1f / 64f) : 0));
            src.filterMode = FilterMode.Bilinear;
            foreach (bool enabled in new[] { false, true })
            {
                if (enabled) mat.EnableKeyword("_FXAA");
                Graphics.Blit(src, target, mat);
                yield return null;
                var pixels = Read(target);
                Check("Final stripe filter, enabled=" + enabled, n, n, i =>
                {
                    int distance = Mathf.Abs(i % 16 - 8);
                    bool bright = i % n < n / 2;
                    float expected = distance == 0 ? (bright ? 1f : 1f / 64f) : 0;
                    if (enabled && bright)
                        expected = distance == 0 ? .64335f : distance == 1 ? .04369f : 0;
                    return Rgb(pixels[i], Color.white * expected);
                }, .06f, .16f);
            }
        }

        [UnityTest]
        public IEnumerator FinalPassRoundsToCameraColorPrecision()
        {
            const int n = 64;
            var target = Target(n, n);
            var reference = Target(n, n);
            var profile = Own(ScriptableObject.CreateInstance<VolumeProfile>());
            profile.Add<ColorAdjustments>(true).postExposure.Override(-.37f);
            var volume = Own(new GameObject("Fractional exposure")).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            VolumeManager.instance.Update(volume.transform, ~0);
            var stack = VolumeManager.instance.stack;
            using (var post = new UniversalPostProcessExecutor())
            using (var cmd = new CommandBuffer())
            {
                foreach (var format in new[] { RenderTextureFormat.ARGBHalf, RenderTextureFormat.RGB111110Float })
                {
                    var source = Target(n, n, 0, format);
                    var rounded = Target(n, n, 0, format);
                    var fill = Pattern(n, n, i => new Color(.67f, .45f, .25f, 1));
                    cmd.Clear();
                    cmd.Blit(fill, source);
                    // A flat field must survive enabling FXAA with just one
                    // additional camera-format store between the two passes.
                    post.Execute(cmd, source, rounded, stack, n, n, n, n, true);
                    cmd.Blit(rounded, reference);
                    Graphics.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                    post.Execute(cmd, source, target, stack, n, n, n, n, true,
                        antialiasing: AntialiasingMode.FastApproximateAntialiasing);
                    Graphics.ExecuteCommandBuffer(cmd);
                    yield return null;
                    var expected = Read(reference);
                    var actual = Read(target);
                    Assert.Greater(expected[0].r, .1f);
                    Check("Camera store " + format, n, n, i => Rgb(actual[i], expected[i]), .02f, .05f);
                }
            }
        }

        [UnityTest]
        public IEnumerator CascadeBorderFadesShadowsInSquaredDistance()
        {
            const int n = 64;
            const float depth = 8, limit = 10;
            var mat = Mat("Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0);
            Quad(mat, depth).shadowCastingMode = ShadowCastingMode.Off;
            var caster = Quad(mat, depth / 2);
            caster.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            var sun = Own(new GameObject("Cascade light")).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1;
            sun.GetUniversalAdditionalLightData().softShadowQuality = SoftShadowQuality.Medium;
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            var cam = SetCamera(data, n, out var asset);
            cam.fieldOfView = 40f;
            asset.shadowDistance = limit;
            asset.mainLightShadowmapResolution = 512;
            typeof(UniversalRenderPipelineAsset).GetField("m_SoftShadowsSupported",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(asset, true);
            foreach (int count in new[] { 1, 2 })
            {
                asset.shadowCascadeCount = count;
                asset.cascade2Split = .25f;
                caster.enabled = false;
                cam.Render();
                yield return null;
                var lit = Read(cam.targetTexture);
                caster.enabled = true;
                asset.cascadeBorder = 0;
                cam.Render();
                yield return null;
                var dark = Read(cam.targetTexture);
                Assert.Greater(lit[n*n/2].r - dark[n*n/2].r, .15f);

                asset.cascadeBorder = .00005f;
                cam.Render();
                yield return null;
                var boundary = Read(cam.targetTexture);
                Check("Tiny border cutoff", n, n, i => Rgb(boundary[i], dark[i]), .02f, .05f);
                var main = Shader.GetGlobalVector("_MainLightShadowParams");
                var local = Shader.GetGlobalVector("_AdditionalShadowFadeParams");
                Assert.AreEqual(1000f, main.z);
                Assert.AreEqual(-limit * limit * 1000f, main.w);
                Assert.AreEqual(main.z, local.x);
                Assert.AreEqual(main.w, local.y);

                asset.cascadeBorder = .4f;
                cam.Render();
                yield return null;
                var ramp = Read(cam.targetTexture);
                float span = depth * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * .5f);
                Check("Shadow ramp, cascades=" + count, n, n, i =>
                {
                    float x = (2 * (i % n + .5f) / n - 1) * span;
                    float y = (2 * (i / n + .5f) / n - 1) * span;
                    float d2 = depth*depth + x*x + y*y;
                    float fade = Mathf.InverseLerp(36, 100, d2);
                    return Rgb(ramp[i], Color.Lerp(dark[i], lit[i], fade));
                }, .25f, .6f);
                var size = Shader.GetGlobalVector("_MainLightShadowmapSize");
                Assert.AreEqual(512, size.z);
                Assert.AreEqual(512 / count, size.w);
                Assert.AreEqual(2, Shader.GetGlobalVector("_MainLightShadowParams").y);
            }
        }

        [UnityTest]
        public IEnumerator SpriteNormalBufferPreservesFilteredMagnitude()
        {
            const int n = 64;
            var mat = Mat("Hidden/Universal Tests/Surface Visibility");
            var target = Target(n, n);
            Graphics.Blit(Texture2D.whiteTexture, target, mat, 1);
            yield return null;
            var pixels = Read(target);
            Check("Sprite normal length", n, n, i =>
            {
                float z = i % n < n / 2 ? .5f : 1;
                return Rgb(pixels[i], new Color(.5f, .5f, .5f * (1 - z)));
            }, .05f, .1f);
        }

        Light2D LocalLight(out Camera camera)
        {
            var data = Own(ScriptableObject.CreateInstance<Renderer2DData>());
            data.lightBlendStyles[0] = new Light2DBlendStyle { blendMode = Light2DBlendStyle.BlendMode.Multiply };
            camera = SetCamera(data, 256, out _);
            camera.transform.position = Vector3.back * 10;
            camera.orthographic = true;
            camera.orthographicSize = 2;
            var receiver = Own(new GameObject("Light receiver")).AddComponent<SpriteRenderer>();
            receiver.sprite = Own(Sprite.Create(Pattern(8, 8, i => Color.white), new Rect(0, 0, 8, 8),
                Vector2.one * .5f, 2));
            receiver.sharedMaterial = Mat("Universal Render Pipeline/2D/Sprite-Lit-Default");
            var light = Own(new GameObject("Shape")).AddComponent<Light2D>();
            light.falloffIntensity = 64.5f / 128; // Row with a linear attenuation exponent.
            light.color = Color.white;
            light.intensity = 1;
            return light;
        }

        [UnityTest]
        public IEnumerator FreeformFalloffTracksDistanceAroundConvexCorners()
        {
            var light = LocalLight(out var cam);
            light.lightType = Light2D.LightType.Freeform;
            light.shapeLightFalloffSize = 1;
            var path = new[] { new Vector3(-.5f,-.5f), new Vector3(.5f,-.5f),
                new Vector3(.5f,.5f), new Vector3(-.5f,.5f) };
            for (int direction = 0; direction < 3; ++direction)
            {
                light.SetShapePath(direction == 2 ? new[] { path[0], path[1], path[2], path[3], path[0] } : path);
                cam.Render();
                yield return null;
                var buffer = Shader.GetGlobalTexture("_ShapeLightTexture0") as RenderTexture;
                Assert.IsNotNull(buffer);
                var pixels = Read(buffer);
                int n = buffer.width;
                // The center and straight edges control the common falloff
                // function. Corners must follow the circle of the same radius.
                Check("Freeform offset winding " + direction, n, n, i =>
                {
                    float dx = Mathf.Max(0, Mathf.Abs((i % n + .5f) * 4 / n - 2) - .5f);
                    float dy = Mathf.Max(0, Mathf.Abs((i / n + .5f) * 4 / n - 2) - .5f);
                    float t = Mathf.Clamp01(1 - Mathf.Sqrt(dx*dx + dy*dy));
                    return Rgb(pixels[i], Color.white * t);
                }, 1.8f, 4f);
                System.Array.Reverse(path);
            }
        }

        [UnityTest]
        public IEnumerator PointLightLookupClosesPositiveRim()
        {
            var light = LocalLight(out var cam);
            light.lightType = Light2D.LightType.Point;
            light.pointLightOuterRadius = 2;
            light.pointLightInnerRadius = 1.99f;
            light.pointLightInnerAngle = 360;
            light.pointLightOuterAngle = 360;
            cam.Render();
            yield return null;
            var buffer = Shader.GetGlobalTexture("_ShapeLightTexture0") as RenderTexture;
            Assert.IsNotNull(buffer);
            var pixels = Read(buffer);
            const int n = 128;
            Assert.AreEqual(n, buffer.width);
            // The 128x128 target samples odd texels of the 256x256 lookup.
            // Its final positive row and column are zero. Negative edges
            // retain the stored radius, including the inner-radius plateau.
            Check("Point light lookup", n, n, i =>
            {
                int x = i % n, y = i / n;
                float dx = 2 * x + 1 - n, dy = 2 * y + 1 - n;
                float t = x == n - 1 || y == n - 1 ? 0 :
                    Mathf.Clamp01((1 - Mathf.Sqrt(dx*dx + dy*dy) / n) / .005f);
                return Rgb(pixels[i], Color.white * t);
            }, .1f, .6f);
        }
        [UnityTest]
        public IEnumerator LitNormalUsesInterpolatedFrameAndMeshHandedness()
        {
            const int n = 64;
            var mat = Mat("Hidden/Universal Tests/Surface Visibility");
            var target = Target(n, n);
            var mesh = Own(new Mesh());
            mesh.vertices = new[] { new Vector3(-1,-1), new Vector3(-1,1),
                new Vector3(1,1), new Vector3(1,-1) };
            mesh.triangles = new[] { 0,1,2, 2,3,0 };
            using (var cmd = new CommandBuffer())
            foreach (bool curved in new[] { false, true })
            {
                Vector3 normal = curved ? Vector3.up : Vector3.forward;
                var flat = new Vector4(1, 0, 0, 1);
                var tangent = curved ? new Vector4(0, 0, 1, 1) : flat;
                mesh.normals = new[] { Vector3.forward, Vector3.forward, normal, normal };
                mesh.tangents = new[] { flat, flat, tangent, tangent };
                foreach (int sign in new[] { 1, -1 })
                {
                    cmd.Clear();
                    cmd.SetRenderTarget(target);
                    cmd.ClearRenderTarget(false, true, Color.black);
                    cmd.DrawMesh(mesh, Matrix4x4.Scale(new Vector3(sign, 1, 1)), mat, 0, 2);
                    Graphics.ExecuteCommandBuffer(cmd);
                    yield return null;
                    var pixels = Read(target);
                    Check($"Tangent frame, curved={curved}, sign={sign}", n, n, i =>
                    {
                        float t = curved ? (i % n + .5f) / n : 0;
                        var interpolatedNormal = new Vector3(0, t, 1 - t);
                        var interpolatedTangent = new Vector3(sign * (1 - t), 0, t);
                        var b = Vector3.Cross(interpolatedNormal, interpolatedTangent).normalized * sign;
                        var expected = new Color(b.x + 1, b.y + 1, b.z + 1) * .5f;
                        return Rgb(pixels[i], expected);
                    }, .15f, .35f);
                }
            }
        }

        [UnityTest]
        public IEnumerator LinearReconstructionPrecedesNonlinearGrading()
        {
            const int n = 64;
            var profile = Own(ScriptableObject.CreateInstance<VolumeProfile>());
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            var volume = Own(new GameObject("Reconstruction")).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            VolumeManager.instance.Update(volume.transform, ~0);
            var stack = VolumeManager.instance.stack;
            var filtered = Target(n, n);
            var reference = Target(n, n);
            var target = Target(n, n);
            using (var post = new UniversalPostProcessExecutor())
            using (var cmd = new CommandBuffer())
            foreach (int size in new[] { 48, 32 })
            {
                var input = Target(size, size);
                var pattern = Pattern(size, size, i => Color.white * (i % 2 == 0 ? 0 : 3));
                Graphics.Blit(pattern, input);
                foreach (var selection in new[] { UpscalingFilterSelection.Linear, UpscalingFilterSelection.Auto })
                {
                    // The automatic filter is nearest only at integral scale.
                    bool nearest = selection == UpscalingFilterSelection.Auto && size == 32;
                    input.filterMode = nearest ? FilterMode.Point : FilterMode.Bilinear;
                    Graphics.Blit(input, filtered);
                    cmd.Clear();
                    post.Execute(cmd, filtered, reference, stack, n, n, n, n, true);
                    Graphics.ExecuteCommandBuffer(cmd);
                    yield return null;
                    var expected = Read(reference);
                    input.filterMode = FilterMode.Bilinear;
                    cmd.Clear();
                    post.Execute(cmd, input, target, stack, size, size, n, n, true, upscalingFilter: selection);
                    Graphics.ExecuteCommandBuffer(cmd);
                    yield return null;
                    var actual = Read(target);
                    Assert.Greater(expected[2].r - expected[0].r, .1f);
                    Check($"Reconstruct {size} {selection}", n, n, i => Rgb(actual[i], expected[i]), .3f, .6f);
                }
            }
        }

        [UnityTest]
        public IEnumerator AntialiasingRetainsSharpenedCenterContribution()
        {
            const int n = 64;
            var mat = Mat("Hidden/Universal Render Pipeline/FinalPost");
            var target = Target(n, n);
            var pattern = Pattern(n, n, i => i % 16 == 8 && i / n % 16 == 8 ? Color.white : Color.black);
            pattern.filterMode = FilterMode.Bilinear;
            mat.EnableKeyword("_FXAA");
            foreach (bool sharp in new[] { false, true })
            {
                if (sharp) mat.EnableKeyword("_RCAS");
                mat.SetFloat("_FsrRcasConstants", .2f);
                Graphics.Blit(pattern, target, mat);
                yield return null;
                var image = Read(target);
                Check("Sharpened impulse " + sharp, n, n, i =>
                {
                    int x = Mathf.Abs(i % 16 - 8), y = Mathf.Abs(i / n % 16 - 8);
                    // Isolated impulse retains 35% of its center after filtering.
                    float v = x + y == 0 ? .35f * (sharp ? 1.12f : 1) : x + y == 1 ? .00357f : 0;
                    return Rgb(image[i], Color.white * v);
                }, .04f, .13f);
            }
        }

        [UnityTest]
        public IEnumerator TemporalInputRespectsCameraPrecision()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            var cam = SetCamera(data, n, out var asset);
            cam.allowMSAA = false;
            asset.upscalingFilter = UpscalingFilterSelection.STP;
            asset.hdrColorBufferPrecision = HDRColorBufferPrecision._32Bits;
            var material = Mat("Universal Render Pipeline/Unlit");
            material.SetColor("_BaseColor", new Color(.675f, .927f, .789f, 1));
            Quad(material, 5);
            var renderer = asset.GetRenderer(0);
            var pass = new CameraProbe();
            var source = typeof(ScriptableRenderer).GetField("m_IntermediateColorRT",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(source);
            foreach (var format in new[] { RenderTextureFormat.ARGBHalf, RenderTextureFormat.RGB111110Float })
            {
                cam.targetTexture = Target(n, n, 24, format);
                asset.upscalingFilter = UpscalingFilterSelection.Linear;
                asset.renderScale = .75f;
                cam.Render();
                yield return null;
                var linear = Read((RenderTexture)source.GetValue(renderer));
                asset.upscalingFilter = UpscalingFilterSelection.STP;
                renderer.EnqueuePass(pass);
                cam.Render();
                yield return null;
                var temporal = Read((RenderTexture)source.GetValue(renderer));
                Assert.AreEqual(48 * 48, temporal.Length);
                Assert.Greater(linear[0].g, .5f);
                Check("Temporal input " + format, 48, 48, i => Rgb(temporal[i], linear[i]), .05f, .1f);
                Assert.AreEqual(cam.targetTexture.graphicsFormat, pass.format);
            }
        }

        [UnityTest]
        public IEnumerator BloomPreservesDimHighlightsAtBothCameraPrecisions()
        {
            const int n = 64;
            var profile = Own(ScriptableObject.CreateInstance<VolumeProfile>());
            var volume = Own(new GameObject("Bright stripes")).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.11f);
            bloom.highQualityFiltering.Override(false);
            bloom.scatter.Override(.72f);
            bloom.maxIterations.Override(3);
            var stripes = Pattern(n, n, i => i % 16 < 8 ? Color.black : Color.white);
            var output = Target(n, n);
            using (var post = new UniversalPostProcessExecutor())
            using (var cmd = new CommandBuffer())
            {
                foreach (float intensity in new[] { 0f, 3f })
                {
                    bloom.intensity.Override(intensity);
                    VolumeManager.instance.Update(volume.transform, ~0);
                    Color[] control = null;
                    foreach (bool hdr in new[] { true, false })
                    {
                        // Black and white stripes are exactly representable in both
                        // formats. Only bloom creates values between the endpoints.
                        var src = Target(n, n, 0, hdr ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32);
                        cmd.Clear();
                        cmd.Blit(stripes, src);
                        post.Execute(cmd, src, output, VolumeManager.instance.stack, n, n, n, n, hdr,
                            ColorGradingMode.LowDynamicRange);
                        Graphics.ExecuteCommandBuffer(cmd);
                        yield return null;
                        var pixels = Read(output);
                        if (hdr)
                        {
                            control = pixels;
                            if (intensity == 0) Assert.Less(control[2].r, .01f);
                            else Assert.Greater(control[2].r, .1f);
                        }
                        else
                            Check("Bloom precision " + intensity, n, n, i => Rgb(pixels[i], control[i]), .02f, .05f);
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator SortingLayerCopyReadsSceneColorWithoutPostProcessing()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<Renderer2DData>());
            var copy = typeof(Renderer2DData).GetField("m_UseCameraSortingLayersTexture",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            copy.SetValue(data, true);
            var cam = SetCamera(data, n, out var asset);
            cam.allowHDR = asset.supportsHDR = false;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            cam.orthographic = true;
            cam.backgroundColor = Color.red;
            var target = cam.targetTexture;
            var renderer = asset.GetRenderer(0);
            var intermediate = typeof(ScriptableRenderer).GetField("m_IntermediateColorRT",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            foreach (bool screen in new[] { false, true })
            {
                cam.targetTexture = screen ? null : target;
                cam.pixelRect = new Rect(0, 0, n, n);
                cam.backgroundColor = screen ? Color.green : Color.red;
                cam.Render();
                yield return null;
                var texture = Shader.GetGlobalTexture("_CameraSortingLayerTexture") as RenderTexture;
                var pixels = Read(texture);
                var expected = screen ? Color.green : Color.red;
                Check("Sorting layer, screen=" + screen, texture.width, texture.height,
                    i => Rgb(pixels[i], expected), .05f, .1f);
                if (!screen) Assert.IsNull(intermediate.GetValue(renderer), "An explicit target can be sampled directly");
                if (screen)
                {
                    var color = (RenderTexture)intermediate.GetValue(renderer);
                    Assert.AreEqual(n, color.width);
                    Assert.AreEqual(n, color.height);
                    var scene = Read(color);
                    Check("Readable screen color", n, n, i => Rgb(scene[i], expected), .05f, .1f);
                }
            }
        }

        [UnityTest]
        public IEnumerator OverlaySortingLayerUsesReadableBaseColor()
        {
            const int n = 64;
            var plain = Own(ScriptableObject.CreateInstance<Renderer2DData>());
            var sampled = Own(ScriptableObject.CreateInstance<Renderer2DData>());
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            typeof(Renderer2DData).GetField("m_UseCameraSortingLayersTexture", flags).SetValue(sampled, true);
            var cam = SetCamera(plain, n, out var asset);
            typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", flags)
                .SetValue(asset, new ScriptableRendererData[] { plain, sampled });
            cam.allowHDR = asset.supportsHDR = false;
            cam.targetTexture = null;
            cam.pixelRect = new Rect(0, 0, n, n);
            cam.orthographic = true;
            cam.backgroundColor = Color.blue;
            var overlay = Own(new GameObject("Sorting layer overlay")).AddComponent<Camera>();
            overlay.orthographic = true;
            overlay.pixelRect = cam.pixelRect;
            var od = overlay.GetUniversalAdditionalCameraData();
            od.renderType = CameraRenderType.Overlay;
            od.SetRenderer(1);
            cam.GetUniversalAdditionalCameraData().cameraStack.Add(overlay);
            var renderer = asset.GetRenderer(0);
            var source = typeof(ScriptableRenderer).GetField("m_IntermediateColorRT", flags);
            overlay.enabled = false;
            cam.Render();
            yield return null;
            Assert.IsNull(source.GetValue(renderer), "An inactive overlay cannot request scene color");
            overlay.enabled = true;
            cam.Render();
            yield return null;
            var copy = Shader.GetGlobalTexture("_CameraSortingLayerTexture") as RenderTexture;
            var image = Read(copy);
            Check("Overlay sorting copy", copy.width, copy.height, i => Rgb(image[i], Color.blue), .05f, .1f);
            Assert.IsNotNull(source.GetValue(renderer));
        }

        [UnityTest]
        public IEnumerator SameRenderer3DOverlayLitMeshMatchesBaseForwardPass()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            var baseCam = SetCamera(data, n, out var asset);
            asset.supportsHDR = false;
            baseCam.allowHDR = false;
            baseCam.allowMSAA = false;
            baseCam.orthographic = true;
            baseCam.orthographicSize = 1f;
            baseCam.transform.position = new Vector3(0f, 0f, -5f);
            baseCam.clearFlags = CameraClearFlags.SolidColor;
            var bg = new Color(0.05f, 0.08f, 0.18f, 1f);
            baseCam.backgroundColor = bg;
            baseCam.cullingMask = 1 << 0;

            var overlayCam = Own(new GameObject("SameRenderer3DOverlay")).AddComponent<Camera>();
            overlayCam.orthographic = true;
            overlayCam.orthographicSize = 1f;
            overlayCam.transform.position = baseCam.transform.position;
            overlayCam.nearClipPlane = baseCam.nearClipPlane;
            overlayCam.farClipPlane = baseCam.farClipPlane;
            overlayCam.cullingMask = 1 << 14;
            var overlayData = overlayCam.GetUniversalAdditionalCameraData();
            overlayData.renderType = CameraRenderType.Overlay;
            baseCam.GetUniversalAdditionalCameraData().cameraStack.Add(overlayCam);

            // Overlay-only directional light (culled out of Base camera layer 0)
            var lightGo = Own(new GameObject("OverlayDirLight"));
            lightGo.layer = 14;
            lightGo.transform.rotation = Quaternion.identity;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Color.white;
            light.intensity = 1.0f;
            light.shadows = LightShadows.None;
            light.cullingMask = 1 << 14;

            // Split two-tone BaseMap texture on URP/Lit (which defines both UniversalForward and Universal2D passes)
            var tex = Pattern(n, n, i => (i % n) < n / 2
                ? new Color(0.15f, 0.55f, 0.70f, 1f)
                : new Color(0.80f, 0.45f, 0.15f, 1f));
            tex.filterMode = FilterMode.Point;
            var litMat = Mat("Universal Render Pipeline/Lit");
            litMat.SetTexture("_BaseMap", tex);
            litMat.SetColor("_BaseColor", Color.white);
            litMat.SetFloat("_Smoothness", 0.1f);

            var litQuad = Own(GameObject.CreatePrimitive(PrimitiveType.Quad));
            litQuad.layer = 14;
            litQuad.transform.position = Vector3.zero;
            litQuad.transform.localScale = new Vector3(2.2f, 2.2f, 1f);
            litQuad.GetComponent<Renderer>().sharedMaterial = litMat;

            // 1. Render Base + Same-Renderer Overlay stack
            baseCam.Render();
            yield return null;
            var overlayPixels = Read(baseCam.targetTexture);

            // 2. Render identical geometry + light on a Base camera as ground-truth UniversalForward control
            var refRt = Target(n, n, 24);
            baseCam.GetUniversalAdditionalCameraData().cameraStack.Clear();
            overlayCam.enabled = false;
            baseCam.cullingMask = 1 << 14;
            baseCam.targetTexture = refRt;
            baseCam.Render();
            yield return null;
            var refPixels = Read(refRt);

            // Both halves must match the UniversalForward lit control (never overwritten solid white by Universal2D)
            Check("Same-renderer 3D overlay Lit matches Base UniversalForward", n, n,
                i => Rgb(overlayPixels[i], refPixels[i]), .03f, .08f);

            var leftCenter = overlayPixels[(n / 2) * n + (n / 4)];
            var rightCenter = overlayPixels[(n / 2) * n + (3 * n / 4)];
            Assert.Less(leftCenter.r, 0.50f, $"Left Lit half must not be overwritten white, got {leftCenter}");
            Assert.Greater(leftCenter.b, leftCenter.r + 0.15f, $"Left Lit half must preserve teal albedo, got {leftCenter}");
            Assert.Greater(rightCenter.r, rightCenter.b + 0.25f, $"Right Lit half must preserve warm albedo, got {rightCenter}");
            Assert.Less(rightCenter.b, 0.45f, $"Right Lit half must not be overwritten white, got {rightCenter}");

            // 3. Control: semi-transparent Sprite-Unlit-Default (which has BOTH Universal2D and UniversalForward passes)
            // on a 3D overlay camera must blend ONCE over the base background, never double-drawn.
            litQuad.SetActive(false);
            var spriteGo = Own(new GameObject("OverlayAlphaSprite"));
            spriteGo.layer = 14;
            spriteGo.transform.position = Vector3.zero;
            spriteGo.transform.localScale = new Vector3(4f, 4f, 1f);
            var sr = spriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = Own(Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), Vector2.one * 0.5f, Texture2D.whiteTexture.width));
            var spriteColor = new Color(0.80f, 0.10f, 0.10f, 0.50f);
            sr.color = spriteColor;
            sr.sharedMaterial = Mat("Universal Render Pipeline/2D/Sprite-Unlit-Default");

            var blendRt = Target(n, n, 24);
            baseCam.targetTexture = blendRt;
            baseCam.cullingMask = 1 << 0;
            overlayCam.enabled = true;
            baseCam.GetUniversalAdditionalCameraData().cameraStack.Add(overlayCam);
            baseCam.Render();
            yield return null;
            var blendPixels = Read(blendRt);
            bool isLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Color bgW = isLinear ? bg.linear : bg;
            Color spW = isLinear ? spriteColor.linear : spriteColor;
            var expectedOnce = new Color(
                bgW.r * (1f - spriteColor.a) + spW.r * spriteColor.a,
                bgW.g * (1f - spriteColor.a) + spW.g * spriteColor.a,
                bgW.b * (1f - spriteColor.a) + spW.b * spriteColor.a,
                1f);
            Check("Same-renderer 3D overlay transparent sprite draws once", n, n,
                i => Rgb(blendPixels[i], expectedOnce), .05f, .10f);
        }

        [UnityTest]
        public IEnumerator SameRenderer2DOverlayUsesUniversal2DPassAndLitUniversal2DSamplesBaseMap()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<Renderer2DData>());
            var baseCam = SetCamera(data, n, out var asset);
            asset.supportsHDR = false;
            baseCam.allowHDR = false;
            baseCam.allowMSAA = false;
            baseCam.orthographic = true;
            baseCam.orthographicSize = 1f;
            baseCam.transform.position = new Vector3(0f, 0f, -5f);
            baseCam.clearFlags = CameraClearFlags.SolidColor;
            var bg = new Color(0.05f, 0.10f, 0.25f, 1f);
            baseCam.backgroundColor = bg;
            baseCam.cullingMask = 1 << 0;

            var overlayCam = Own(new GameObject("SameRenderer2DOverlay")).AddComponent<Camera>();
            overlayCam.orthographic = true;
            overlayCam.orthographicSize = 1f;
            overlayCam.transform.position = baseCam.transform.position;
            overlayCam.nearClipPlane = baseCam.nearClipPlane;
            overlayCam.farClipPlane = baseCam.farClipPlane;
            overlayCam.cullingMask = 1 << 5;
            var overlayData = overlayCam.GetUniversalAdditionalCameraData();
            overlayData.renderType = CameraRenderType.Overlay;
            baseCam.GetUniversalAdditionalCameraData().cameraStack.Add(overlayCam);

            // Left half: semi-transparent Sprite-Unlit-Default (must blend ONCE via Universal2D, never double-drawn)
            var spriteColor = new Color(0.85f, 0.15f, 0.10f, 0.50f);
            var spriteGo = Own(new GameObject("Overlay2DAlphaSprite"));
            spriteGo.layer = 5;
            spriteGo.transform.position = new Vector3(-0.5f, 0f, 0f);
            spriteGo.transform.localScale = new Vector3(1.0f, 2.0f, 1f);
            var sr = spriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = Own(Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), Vector2.one * 0.5f, Texture2D.whiteTexture.width));
            sr.color = spriteColor;
            sr.sharedMaterial = Mat("Universal Render Pipeline/2D/Sprite-Unlit-Default");

            // Right half: URP/Lit quad rendered under Renderer2D must run Universal2D and sample _BaseMap * _BaseColor (not solid white)
            var greenTex = Pattern(8, 8, _ => new Color(0.40f, 0.90f, 0.50f, 1f));
            var tint = new Color(0.50f, 0.80f, 0.60f, 1f);
            var litMat = Mat("Universal Render Pipeline/Lit");
            litMat.SetTexture("_BaseMap", greenTex);
            litMat.SetColor("_BaseColor", tint);
            var litQuad = Own(GameObject.CreatePrimitive(PrimitiveType.Quad));
            litQuad.layer = 5;
            litQuad.transform.position = new Vector3(0.5f, 0f, 0f);
            litQuad.transform.localScale = new Vector3(1.0f, 2.0f, 1f);
            litQuad.GetComponent<Renderer>().sharedMaterial = litMat;

            baseCam.Render();
            yield return null;
            var pixels = Read(baseCam.targetTexture);

            bool isLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Color bgW = isLinear ? bg.linear : bg;
            Color spW = isLinear ? spriteColor.linear : spriteColor;
            Color tintW = isLinear ? tint.linear : tint;
            var expectedLeft = new Color(
                bgW.r * (1f - spriteColor.a) + spW.r * spriteColor.a,
                bgW.g * (1f - spriteColor.a) + spW.g * spriteColor.a,
                bgW.b * (1f - spriteColor.a) + spW.b * spriteColor.a,
                1f);
            var expectedRight = new Color(0.40f * tintW.r, 0.90f * tintW.g, 0.50f * tintW.b, 1f);

            // Exclude the 2px seam at x == n/2
            Check("Same-renderer 2D overlay draws Universal2D once and samples Lit _BaseMap*_BaseColor", n, n, i =>
            {
                int x = i % n;
                if (x >= n / 2 - 1 && x <= n / 2 + 1) return 0f;
                return Rgb(pixels[i], x < n / 2 ? expectedLeft : expectedRight);
            }, .05f, .10f);

            // Control: Light2D + Sprite-Lit-Default on same-renderer 2D overlay exercises 2D lighting & keyword cleanup
            litQuad.SetActive(false);
            spriteGo.transform.position = Vector3.zero;
            spriteGo.transform.localScale = new Vector3(2.2f, 2.2f, 1f);
            sr.color = Color.white;
            sr.sharedMaterial = Mat("Universal Render Pipeline/2D/Sprite-Lit-Default");
            var globalLightGo = Own(new GameObject("Overlay2DGlobalLight"));
            globalLightGo.layer = 5;
            var light2D = globalLightGo.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            var lightColor = new Color(0.20f, 0.70f, 0.35f, 1f);
            light2D.color = lightColor;
            light2D.intensity = 1f;

            baseCam.Render();
            yield return null;
            var lit2DPixels = Read(baseCam.targetTexture);
            Color expectedLit2D = isLinear ? lightColor.linear : lightColor;
            // 2D light texture is 8-bit ARGB32 in LDR, so allow ~1.5/255 quantization error.
            Check("Same-renderer 2D overlay Light2D illuminates Sprite-Lit-Default", n, n,
                i => Rgb(lit2DPixels[i], expectedLit2D), 1.5f, 2.0f);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator SpriteGraphScreenGradientAndVertexScale()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<Renderer2DData>());
            var cam = SetCamera(data, n, out _);
            cam.orthographic = true;
            cam.orthographicSize = 1;
            var target = cam.targetTexture;
            var path = UnityEditor.AssetDatabase.GUIDToAssetPath("44326c9f1bcc4f3fa769026adee18a52");
            var shader = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>(path);
            Assert.IsNotNull(shader, path);
            var mat = Own(new Material(shader));
            var obj = Own(new GameObject("Gradient")).AddComponent<SpriteRenderer>();
            var white = Texture2D.whiteTexture;
            obj.sprite = Own(Sprite.Create(white, new Rect(0, 0, white.width, white.height),
                Vector2.one * .5f, white.width * .5f));
            obj.sharedMaterial = mat;
            obj.transform.position = Vector3.forward * 2;
            cam.Render();
            yield return null;
            var image = Read(target);
            Check("Sprite screen gradient", n, n, i =>
            {
                int x = i % n, y = i / n;
                var expected = x >= 16 && x < 48 && y >= 16 && y < 48
                    ? new Color((x + .5f) / n, (y + .5f) / n, 0) : Color.black;
                return Rgb(image[i], expected);
            }, .1f, .25f);
            Assert.AreEqual("Universal2D", mat.shader.FindPassTagValue(0, new ShaderTagId("LightMode")).name);
            Assert.AreEqual("NormalsRendering", mat.shader.FindPassTagValue(1, new ShaderTagId("LightMode")).name);
            var spot = Own(new GameObject("Flat graph light")).AddComponent<Light2D>();
            spot.lightType = Light2D.LightType.Point;
            spot.pointLightOuterRadius = 6;
            spot.pointLightInnerRadius = 5;
            spot.transform.position = obj.transform.position;
            typeof(Light2D).GetField("m_NormalMapQuality", System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance).SetValue(spot, Light2D.NormalMapQuality.Accurate);
            // Allow the new light to register and render its first normal buffer.
            yield return null;
            cam.Render();
            yield return null;
            cam.Render();
            yield return null;
            var lit = Read(target);
            var control = Mat("Universal Render Pipeline/2D/Sprite-Lit-Default");
            var flat = Own(new Texture2D(1, 1, TextureFormat.RGBAFloat, false, true));
            flat.SetPixel(0, 0, new Color(.5f, .5f, 1, 1));
            flat.Apply();
            control.SetTexture("_NormalMap", flat);
            obj.sharedMaterial = control;
            obj.transform.localScale = new Vector3(.5f, .5f, 1);
            cam.Render();
            yield return null;
            // A flat texture supplies the same normal as the graph default,
            // including the half-resolution light buffer's edge filtering.
            var baseline = Read(target);
            Assert.Greater(baseline[n * n / 2 + n / 2].r, .9f);
            Check("Graph default tangent normal", n, n, i => Rgb(lit[i], image[i] * baseline[i]), .2f, .5f);
        }
#endif
    }
}
