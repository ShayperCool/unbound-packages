using System.Collections;
using NUnit.Framework;
using UnityEngine.Experimental.Rendering;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Universal.Tests
{
    public partial class UniversalGpuParityTests
    {
        [UnityTest]
        public IEnumerator ConservativeCascadeCoversWideFrustumCorners()
        {
            const int n = 96;
            const float depth = 6, limit = 10;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out var asset);
            cam.fieldOfView = 90;
            asset.shadowDistance = limit;
            asset.shadowCascadeCount = 1;
            asset.cascadeBorder = 0;
            asset.mainLightShadowmapResolution = 512;
            asset.numIterationsEnclosingSphere = 64;
            var mat = Mat("Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0);
            Quad(mat, depth).shadowCastingMode = ShadowCastingMode.Off;
            var caster = Quad(mat, depth / 2);
            caster.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            var sun = Own(new GameObject("Diagonal shadow map")).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(0, 0, 45);
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 1;
            caster.enabled = false;
            sun.enabled = false;
            cam.Render();
            yield return null;
            var indirect = Read(cam.targetTexture);
            sun.enabled = true;
            cam.Render();
            yield return null;
            var lit = Read(cam.targetTexture);
            caster.enabled = true;
            asset.conservativeEnclosingSphere = false;
            cam.Render();
            yield return null;
            var legacy = Read(cam.targetTexture);
            float small = Shader.GetGlobalVector("_CascadeShadowSplitSpheres0").w;
            asset.conservativeEnclosingSphere = true;
            cam.Render();
            yield return null;
            var covered = Read(cam.targetTexture);
            float large = Shader.GetGlobalVector("_CascadeShadowSplitSpheres0").w;
            float peak = 0;
            for (int i = 0; i < covered.Length; ++i)
                peak = Mathf.Max(peak, legacy[i].r - covered[i].r);
            // At this FOV half the wall span equals its depth. The rotated
            // light puts the widest receiver diagonal on a shadow atlas axis.
            // Only the radial shadow distance should expose the lit wall.
            Check("Diagonal coverage", n, n, i =>
            {
                float x = (2 * (i % n + .5f) / n - 1) * depth;
                float y = (2 * (i / n + .5f) / n - 1) * depth;
                return Rgb(covered[i], depth * depth + x*x + y*y < limit*limit ? indirect[i] : lit[i]);
            }, .05f, .2f);
            Assert.Greater(peak, .15f);
            Assert.Greater(large, small);
        }

        [UnityTest]
        public IEnumerator MovingOpaqueSurfaceOverridesCameraVelocity()
        {
            const int n = 96;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out var asset);
            asset.upscalingFilter = UpscalingFilterSelection.STP;
            foreach (string name in new[] { "Unlit", "Lit", "Simple Lit" })
            {
                var mat = Mat("Universal Render Pipeline/" + name);
                var panel = Quad(mat, 8);
                panel.motionVectorGenerationMode = MotionVectorGenerationMode.Object;
                cam.Render();
                yield return null;
                cam.Render();
                yield return null;
                var rt = Shader.GetGlobalTexture("_MotionVectorTexture") as RenderTexture;
                var v = Read(rt);
                Assert.AreEqual(GraphicsFormat.R16G16_SFloat, rt.graphicsFormat);
                Check("Stationary " + name, n, n, i => n * Mathf.Max(
                    Mathf.Abs(v[i].r), Mathf.Abs(v[i].g)), 0.02f, 0.06f);
                panel.transform.position += new Vector3(0.6f, -0.25f, 0);
                cam.Render();
                yield return null;
                v = Read(rt);
                float scale = 0.5f * n * cam.nonJitteredProjectionMatrix.m11 / 8f;
                Check("Object velocity " + name, n, n, i => Mathf.Max(
                    Mathf.Abs(v[i].r * n - 0.6f * scale),
                    Mathf.Abs(v[i].g * n + 0.25f * scale)), 0.03f, 0.08f);
                panel.enabled = false;
            }
        }

        [UnityTest]
        public IEnumerator RotatedTemporalCameraTracksWorldOrigins()
        {
            const int n = 96;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out var asset);
            asset.upscalingFilter = UpscalingFilterSelection.STP;
            var mat = Mat("Universal Render Pipeline/Unlit");
            mat.SetColor("_BaseColor", Color.green);
            var panel = Quad(mat, 8);
            panel.transform.rotation = cam.transform.rotation = Quaternion.Euler(0, 90, 0);
            var start = new Vector3(2, -1, 3);
            panel.transform.position = start + cam.transform.forward * 8;
            cam.transform.position = start;
            for (int frame = 0; frame < 3; ++frame)
            {
                cam.transform.position = start + Vector3.forward * (0.5f * frame);
                cam.Render();
                yield return null;
            }
            var renderer = asset.GetRenderer(0);
            var states = (IDictionary)typeof(UniversalRenderer).GetField("m_StpHistories", PrivateInstance).GetValue(renderer);
            var state = states[cam.GetInstanceID()];
            var views = (STP.PerViewConfig[])state.GetType().GetField("views", PrivateInstance).GetValue(state);
            var motion = Read(Shader.GetGlobalTexture("_MotionVectorTexture") as RenderTexture);
            float dx = n * cam.nonJitteredProjectionMatrix.m00 * 0.5f / 16f;
            Check("Rotated camera motion", n, n, i => Mathf.Max(
                Mathf.Abs(motion[i].r * n - dx), Mathf.Abs(motion[i].g * n)), 0.03f, 0.08f);
            var color = Read(cam.targetTexture);
            Check("Rotated camera resolve", n, n, i => Rgb(color[i], Color.green), 0.25f, 0.5f);
            void CheckReprojection(STP.PerViewConfig view, Vector3 end, Vector3 prior, Color[] vectors)
            {
                // Reproject the plane using the same non-jittered camera history
                // as the temporal pass. Compare the UV displacement to RGHalf.
                var displacement = view.currentView.GetColumn(3) - view.lastView.GetColumn(3);
                Vector3 relative = view.currentView.MultiplyVector(displacement);
                var proj = view.currentProj;
                // A texel center belongs to the jittered projection. Recover
                // its unjittered ray before evaluating the perspective change.
                var raster = (Matrix4x4)typeof(UniversalRenderer)
                    .GetField("m_JitteredProjMatrix", PrivateInstance).GetValue(renderer);
                Check("History reprojection", n, n, i =>
                {
                    float u = (i % n + .5f) / n - .5f + (raster.m02 - proj.m02) * .5f;
                    float v = (i / n + .5f) / n - .5f + (raster.m12 - proj.m12) * .5f;
                    float deltaU = (relative.x * proj.m00 * .5f + u * relative.z) / 8;
                    float deltaV = (relative.y * proj.m11 * .5f + v * relative.z) / 8;
                    return n * Mathf.Max(Mathf.Abs(vectors[i].r - deltaU), Mathf.Abs(vectors[i].g - deltaV));
                }, .03f, .08f);
                Assert.AreEqual(cam.nonJitteredProjectionMatrix, proj);
                Assert.Less(Vector3.Distance(-end, view.currentView.GetColumn(3)), .00001f);
                Assert.Less(Vector3.Distance(-prior, view.lastView.GetColumn(3)), .00001f);
                Assert.Less(Vector3.Distance(-prior + Vector3.forward * .5f, view.lastLastView.GetColumn(3)), .00001f);
            }
            CheckReprojection(views[0], cam.transform.position, start + Vector3.forward * .5f, motion);

            // Moving the optical origin forward produces nonuniform velocity,
            // even though the Transform stays fixed and the surface is flat.
            var offset = Vector3.forward * .5f + cam.transform.forward;
            var customOrigin = cam.transform.position + offset;
            cam.worldToCameraMatrix = cam.worldToCameraMatrix * Matrix4x4.Translate(-offset);
            cam.Render();
            yield return null;
            motion = Read(Shader.GetGlobalTexture("_MotionVectorTexture") as RenderTexture);
            CheckReprojection(views[0], customOrigin, cam.transform.position, motion);
        }

        [UnityTest]
        public IEnumerator LensAxisAndRadialProjectionMatchScreenCoordinates()
        {
            const int n = 128;
            var source = Target(n, n);
            var dest = Target(n, n);
            var reference = Target(n, n);
            var projectedRamp = Target(n, n);
            var ramp = Pattern(n, n, i => new Color((i % n + .5f) / n, (i / n + .5f) / n, 0));
            Graphics.Blit(ramp, source);
            source.filterMode = FilterMode.Bilinear;
            source.wrapMode = TextureWrapMode.Clamp;
            var volume = Own(new GameObject("Lens offset")).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            var profile = Own(ScriptableObject.CreateInstance<VolumeProfile>());
            volume.sharedProfile = profile;
            var lens = profile.Add<LensDistortion>(true);
            lens.scale.Override(1.25f);
            lens.center.Override(new Vector2(.57f, .46f));
            lens.yMultiplier.Override(.5f);
            using (var post = new UniversalPostProcessExecutor())
            using (var cmd = new CommandBuffer())
            {
                foreach (float power in new[] { .45f, -.45f })
                {
                    lens.intensity.Override(power);
                    VolumeManager.instance.Update(volume.transform, ~0);
                    cmd.Clear();
                    post.Execute(cmd, source, dest, VolumeManager.instance.stack, n, n, n, n, false,
                        gradingMode: ColorGradingMode.LowDynamicRange);
                    Graphics.ExecuteCommandBuffer(cmd);
                    yield return null;
                    var pixels = Read(dest);
                    float angle = Mathf.Abs(power) * 160 * Mathf.Deg2Rad;
                    float extent = 2 * Mathf.Tan(angle / 2);
                    var remapped = Pattern(n, n, i =>
                    {
                        float x = ((i % n + .5f) / n - .5f) / 1.25f;
                        float y = ((i / n + .5f) / n - .5f) / 1.25f;
                        float dx = x - .14f, dy = (y + .08f) * .5f;
                        float radius = Mathf.Sqrt(dx * dx + dy * dy);
                        float projected = power > 0
                            ? radius * Mathf.Tan(radius * angle) / (radius * extent + 1f / 16384f)
                            : Mathf.Atan(radius * extent) / angle;
                        float change = projected / radius - 1;
                        float Sample(float p) => Mathf.Clamp(.5f + p, .5f / n, 1 - .5f / n);
                        return new Color(Sample(x + dx * change), Sample(y + dy * change), 0);
                    });
                    // Run the same LDR strip on a CPU-projected ramp so its byte
                    // quantization is independent of the distortion comparison.
                    Graphics.Blit(remapped, projectedRamp);
                    lens.intensity.Override(0);
                    VolumeManager.instance.Update(volume.transform, ~0);
                    cmd.Clear();
                    post.Execute(cmd, projectedRamp, reference, VolumeManager.instance.stack, n, n, n, n, false,
                        gradingMode: ColorGradingMode.LowDynamicRange);
                    Graphics.ExecuteCommandBuffer(cmd);
                    yield return null;
                    var expected = Read(reference);
                    Check("Lens projection " + power, n, n, i =>
                    {
                        return Rgb(pixels[i], expected[i]);
                    }, .05f, .12f);
                }
            }
        }

        [UnityTest]
        public IEnumerator OcclusionNormalsAndRaysRemainInWorldSpaceAtViewportEdges()
        {
            const int n = 64;
            var shader = Mat("Hidden/Universal Render Pipeline/ScreenSpaceAmbientOcclusion");
            shader.EnableKeyword("_SOURCE_DEPTH_NORMALS");
            shader.EnableKeyword("_SAMPLE_COUNT_LOW");
            shader.EnableKeyword("_INTERLEAVED_GRADIENT");
            shader.EnableKeyword("_ORTHOGRAPHIC");
            var depth = Pattern(n, n, i => new Color(.9f, 0, 0));
            depth.wrapMode = TextureWrapMode.Clamp;
            shader.SetTexture("_SSAODepthTexture", depth);
            shader.SetVector("_SSAOParams", new Vector4(4, .6f, 100, 1));
            shader.SetVector("_SSAOCameraParams", new Vector4(.1f, 9.1f, 1, 1));
            shader.SetVector("_SSAOProjParams", new Vector4(1, 1, 1, 0));
            shader.SetVector("_SSAOTexelSize", new Vector4(1f/n, 1f/n, n, n));
            shader.SetVector("_SSAODepthTexelSize", new Vector4(1f/n, 1f/n, n, n));
            shader.SetMatrix("_SSAOViewMatrix", Matrix4x4.Scale(new Vector3(1, 1, -1)));
            var output = Target(n, n);
            foreach (var normal in new[] { Vector3.back, Vector3.right, Vector3.left })
            {
                var packed = .5f * (normal + Vector3.one);
                var normals = Pattern(n, n, i => new Color(packed.x, packed.y, packed.z));
                shader.SetTexture("_CameraNormalsTexture", normals);
                Graphics.Blit(depth, output, shader, 0);
                yield return null;
                var pixels = Read(output);
                // Front-facing plane has no obscurance. For a tangent normal
                // every projected ray faces the same side of the plane, even
                // at the boundary. The high intensity saturates this control.
                float ao = normal == Vector3.back ? 0 : 1;
                Check("Occlusion normal " + normal, n, n, i =>
                {
                    var v = pixels[i];
                    return 255 * Mathf.Max(Mathf.Abs(v.r - ao),
                        Mathf.Max(Mathf.Abs(v.g - packed.x),
                        Mathf.Max(Mathf.Abs(v.b - packed.y), Mathf.Abs(v.a - packed.z))));
                }, .02f, .1f);
            }
        }

        [UnityTest]
        public IEnumerator TemporalNoiseRetainsAlphaAndAdvancesWithHistory()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            var cam = SetCamera(data, n, out var asset);
            asset.upscalingFilter = UpscalingFilterSelection.STP;
            var mat = Mat("Universal Render Pipeline/Unlit");
            Quad(mat, 5);
            var image = Target(n, n);
            var field = typeof(UniversalRenderer).GetField("m_StpNoise", PrivateInstance);
            Color[] previous = null;
            var resources = Own(ScriptableObject.CreateInstance<PostProcessData>());
            var first = Pattern(n, n, i => new Color(0, 0, 0, (i % n + .5f) / n));
            var second = Pattern(n, n, i => new Color(0, 0, 0, 1 - (i % n + .5f) / n));
            resources.textures = new PostProcessData.TextureResources { blueNoise16LTex = new[] { first, second } };
            for (int frame = 0; frame < 4; ++frame)
            {
                if (frame == 2) data.postProcessData = resources;
                cam.Render();
                yield return null;
                var tile = (Texture2D)field.GetValue(asset.GetRenderer(0));
                Graphics.Blit(tile, image);
                var pixels = Read(image);
                if (frame < 2)
                {
                    // A red-only texture samples as opaque in the alpha channel.
                    Check("Temporal noise channel", n, n, i => 255 * Mathf.Abs(pixels[i].a - pixels[i].r), .01f, .02f);
                    float moment = 0;
                    for (int i = 0; i < pixels.Length; ++i)
                        moment += Mathf.Abs(pixels[i].a - .5f);
                    Assert.That(moment / pixels.Length, Is.InRange(.24f, .26f));
                }
                else
                {
                    Assert.IsTrue(tile == first || tile == second);
                    Check("Serialized noise alpha", n, n, i =>
                    {
                        float t = (i % n + .5f) / n;
                        return 255 * Mathf.Abs(pixels[i].a - (tile == first ? t : 1 - t));
                    }, .01f, .02f);
                }
                if ((frame & 1) != 0)
                {
                    float difference = 0;
                    for (int i = 0; i < pixels.Length; ++i)
                        difference += Mathf.Abs(pixels[i].a - previous[i].a);
                    Assert.Greater(difference / pixels.Length, .1f);
                }
                previous = pixels;
            }
        }
    }
}
