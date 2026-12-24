// SPDX-License-Identifier: MIT
using System.Collections;
using NUnit.Framework;
using UnityEngine.Experimental.Rendering;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Universal.Tests
{
    public partial class UniversalGpuParityTests
    {
        const string SamplingShader = "Hidden/Universal Tests/Surface Sampling";

        Color[] FinitePixels(RenderTexture texture)
        {
            var pixels = Read(texture);
            for (int i = 0; i < pixels.Length; ++i)
                for (int c = 0; c < 4; ++c)
                    if (!float.IsFinite(pixels[i][c]))
                        Assert.Fail($"Non-finite channel {c} at pixel {i}");
            return pixels;
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingTerrainGridEndpoints()
        {
            const int n = 64;
            var mat = Mat(SamplingShader);
            var control = Pattern(2, 2, i => (i & 1) == 0 ? new Color(1,0,0,0) : new Color(0,1,0,0));
            var normals = Pattern(2, 2, i => new Color((i & 1) == 0 ? .2f : .8f, .9f, .5f));
            control.wrapMode = normals.wrapMode = TextureWrapMode.Clamp;
            control.filterMode = normals.filterMode = FilterMode.Bilinear;
            mat.SetTexture("_Control", control);
            mat.SetTexture("_Splat0", Texture2D.whiteTexture);
            mat.SetTexture("_Splat1", Texture2D.blackTexture);
            mat.SetTexture("_TerrainNormalmapTexture", normals);
            mat.SetVector("_TerrainHeightmapRecipSize", new Vector4(.5f,.5f,1,1));
            var target = Target(n,n);
            Graphics.Blit(control, target, mat, 0);
            yield return null;
            var pixels = FinitePixels(target);
            Check("Terrain grid", n,n,i =>
            {
                float u = (i % n + .5f) / n;
                var normal = new Vector3(1.2f * u - .6f, .8f, 0).normalized;
                var v = pixels[i];
                return 255 * Mathf.Max(Mathf.Abs(v.a - (1-u)), Mathf.Abs(v.r - normal.x),
                    Mathf.Abs(v.g - normal.y), Mathf.Abs(v.b));
            }, .25f, .5f);
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingSignedNormals()
        {
            const int n = 64;
            var target = Target(n,n);
            Graphics.Blit(Texture2D.whiteTexture, target, Mat(SamplingShader), 2);
            yield return null;
            var pixels = FinitePixels(target);
            Check("Signed G-buffer", n,n,i => Rgb(pixels[i], i%n < 32
                ? new Color(0,.6f,-.8f) : new Color(-.8f,0,.6f)), .1f, .15f);
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingNormalConsumers()
        {
            const int n = 64;
            var mat = Mat(SamplingShader);
            var target = Target(n,n);
            var normal = new Color(0,.6f,-.8f);
            foreach (bool oct in new[] { false, true })
            {
                if (oct) mat.EnableKeyword("_GBUFFER_NORMALS_OCT");
                Graphics.Blit(Texture2D.whiteTexture,target,mat,3);
                yield return null;
                var pixels = FinitePixels(target);
                var packed = oct ? new Color(11f/14,1,0) : normal;
                Check("VFX writer and deferred reader",n,n,i =>
                    Rgb(pixels[i], i%n < 32 ? packed : normal), .1f,.15f);
            }
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingSsaoNormalModes()
        {
            const int n = 64;
            var target = Target(n,n);
            var mat = Mat(SamplingShader);
            var normal = new Color(0,.6f,-.8f);
            foreach (int mode in new[] { 0, -1, 1 })
            {
                var value = mode == 0 ? new Color(.5f,.8f,.1f)
                    : mode < 0 ? normal : new Color(11f/14,1,0);
                mat.SetVector("_SSAOProjParams", new Vector4(1,1,1,mode));
                mat.SetTexture("_CameraNormalsTexture", Pattern(2,2,i => value));
                Graphics.Blit(Texture2D.whiteTexture,target,mat,4);
                yield return null;
                var pixels = FinitePixels(target);
                Check("AO normal mode " + mode, n,n,i => Rgb(pixels[i],normal),.2f,.3f);
            }
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingOpaqueMotionBeforeGlass()
        {
            const int n = 96;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()),n,out var asset);
            asset.upscalingFilter = UpscalingFilterSelection.STP;
            Quad(Mat("Universal Render Pipeline/Unlit"), 10);
            var glass = Mat(SamplingShader);
            glass.renderQueue = (int)RenderQueue.Transparent;
            Quad(glass, 4);
            cam.Render();
            yield return null;
            var still = FinitePixels(cam.targetTexture);
            cam.transform.position = new Vector3(.5f,0,0);
            cam.Render();
            yield return null;
            var color = FinitePixels(cam.targetTexture);
            var velocity = FinitePixels(Shader.GetGlobalTexture("_MotionVectorTexture") as RenderTexture);
            float dx = -.25f * cam.nonJitteredProjectionMatrix.m11 / 10;
            Check("Still glass", n,n,i => Rgb(still[i], Color.red), 1, 3);
            Check("Pan behind glass", n,n,i => Rgb(color[i], Color.green), 1, 3);
            Check("Opaque depth velocity", n,n,i => Mathf.Abs(velocity[i].r - dx) * n, .02f, .06f);
        }

        // Ortho tangent plane with a projected width of two. The depth is
        // constant, so obscurance depends only on the projected XY offsets.
        static float TangentObscurance(float x, float y, int n, float shift = 0)
        {
            float sum = 0;
            for (int k = 0; k < 4; k++)
            {
                float gradient = (x + 2.083f*k)*.06711056f + (y + 4.867f*k)*.00583715f;
                float phase = 52.9829189f * (gradient - Mathf.Floor(gradient));
                // Reconstruction from the 17.0 tangent-plane azimuth sweep.
                float polar = phase + (k == 0 ? 0 : k == 1 ? 87 : k == 2 ? 193 : 145) / 256f;
                float angle = phase + (k == 0 ? 238 : k == 1 ? 195 : k == 2 ? 34 : 4) / 256f;
                float z = 2 * (polar - Mathf.Floor(polar)) - 1;
                float scale = .2f * Mathf.Sqrt((1 - z*z) * (k+1) * .25f);
                var offset = new Vector2(Mathf.Cos(2*Mathf.PI*angle), Mathf.Sin(2*Mathf.PI*angle)) * scale;
                if (offset.x < 0) offset = -offset;
                offset.x = Mathf.Min(offset.x, 2*(n-x-shift)/n);
                offset.y = Mathf.Clamp(offset.y, -2*(y+shift)/n, 2*(n-y-shift)/n);
                sum += Mathf.Max(0, offset.x - .008f) / (offset.sqrMagnitude + .0001f);
            }
            return Mathf.Pow(Mathf.Clamp01(sum * (.2f * .35f * .98f * .98f / 4)), .6f);
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingInterleavedVisibility()
        {
            const int n = 64;
            var mat = Mat("Hidden/Universal Render Pipeline/ScreenSpaceAmbientOcclusion");
            foreach (var keyword in new[] { "_SOURCE_DEPTH_NORMALS", "_SAMPLE_COUNT_LOW",
                "_INTERLEAVED_GRADIENT", "_ORTHOGRAPHIC" }) mat.EnableKeyword(keyword);
            var depth = Pattern(n,n,i => new Color(.25f,0,0));
            mat.SetTexture("_SSAODepthTexture",depth);
            mat.SetTexture("_CameraNormalsTexture",Pattern(n,n,i => Color.red));
            mat.SetVector("_SSAOParams",new Vector4(.35f,.2f,100,0));
            mat.SetVector("_SSAOCameraParams",new Vector4(1,5,1,1));
            mat.SetVector("_SSAOProjParams",new Vector4(1,1,1,-1));
            mat.SetVector("_SSAOTexelSize",new Vector4(1f/n,1f/n,n,n));
            mat.SetVector("_SSAODepthTexelSize",new Vector4(1f/n,1f/n,n,n));
            mat.SetMatrix("_SSAOViewMatrix",Matrix4x4.Scale(new Vector3(1,1,-1)));
            var raw = Target(n,n);
            var temp = Target(n,n);
            var vertical = Target(n,n);
            var resolved = Target(n,n);
            raw.wrapMode = temp.wrapMode = vertical.wrapMode = TextureWrapMode.Clamp;
            Graphics.Blit(depth,raw,mat,0);
            Graphics.Blit(raw,temp,mat,1);
            Graphics.Blit(temp,vertical,mat,2);
            Graphics.Blit(vertical,resolved,mat,3);
            yield return null;
            var estimate = FinitePixels(raw);
            var visibility = FinitePixels(resolved);
            var expected = new float[n*n];
            for (int i = 0; i < expected.Length; ++i)
                expected[i] = TangentObscurance(i%n + .5f,i/n + .5f,n);
            Check("Tangent ray projection",n,n,i => 255*Mathf.Abs(estimate[i].r - expected[i]), .25f, 1);
            // A constant normal reduces the bilateral to a separable Gaussian.
            float Tap(float[] a, int x, int y) => a[Mathf.Clamp(y,0,n-1)*n + Mathf.Clamp(x,0,n-1)];
            float[] Blur(float[] input, int dx, int dy)
            {
                float[] weights = { .227027027f,.194594595f,.121621622f,.054054054f,.016216216f };
                var a = new float[n*n];
                for (int i = 0; i < a.Length; ++i)
                    for (int k = -4; k <= 4; ++k)
                        a[i] += weights[Mathf.Abs(k)] * Tap(input,i%n+k*dx,i/n+k*dy);
                return a;
            }
            var v = Blur(Blur(expected,1,0),0,1);
            Check("Resolved visibility",n,n,i =>
            {
                int x = i%n, y = i/n;
                float ao = .2f*(v[i] + Tap(v,x-1,y-1) + Tap(v,x+1,y-1) + Tap(v,x-1,y+1) + Tap(v,x+1,y+1));
                return 255*Mathf.Abs(visibility[i].r - (1-ao));
            }, .25f, .6f);

            // A half-resolution pixel straddles four depth samples. Its center
            // moves a quarter of an AO pixel while the random phase stays put.
            mat.SetTexture("_SSAODepthTexture", Pattern(2*n,2*n,i => new Color(.25f,0,0)));
            mat.SetVector("_SSAODepthTexelSize",new Vector4(.5f/n,.5f/n,2*n,2*n));
            Graphics.Blit(depth,raw,mat,0);
            Graphics.Blit(raw,temp,mat,4);
            Graphics.Blit(temp,resolved,mat,5);
            Graphics.Blit(raw,vertical,mat,6);
            yield return null;
            var downsampled = FinitePixels(raw);
            var gaussian = FinitePixels(resolved);
            var kawase = FinitePixels(vertical);
            for (int i = 0; i < expected.Length; ++i)
                expected[i] = TangentObscurance(i%n + .5f,i/n + .5f,n,.25f);
            Check("Downsampled depth origin",n,n,i =>
                255*Mathf.Abs(downsampled[i].r - expected[i]), .25f, 1);
            float[] Gaussian(float[] input, int dx, int dy)
            {
                var result = new float[n*n];
                for (int i = 0; i < result.Length; ++i)
                {
                    float Sample(int k) => Tap(input,i%n+k*dx,i/n+k*dy);
                    for (int sign = -1; sign <= 1; sign += 2)
                        result[i] += .44908f*Mathf.Lerp(Sample(0),Sample(sign),.53805f)
                            + .05092f*Mathf.Lerp(Sample(2*sign),Sample(3*sign),.06278f);
                }
                return result;
            }
            var filtered = Gaussian(Gaussian(expected,1,0),0,1);
            Check("Gaussian resolve",n,n,i => 255*Mathf.Abs(1 - gaussian[i].r - filtered[i]),.3f,1);
            Check("Kawase resolve",n,n,i =>
            {
                int x = i%n, y = i/n;
                float sum = 0;
                for (int dy = -1; dy <= 1; ++dy)
                for (int dx = -1; dx <= 1; ++dx)
                    sum += Tap(expected,x+dx,y+dy) * (dx == 0 ? 2 : 1) * (dy == 0 ? 2 : 1);
                return 255*Mathf.Abs(1 - kawase[i].r - sum/16f);
            },.3f,1);
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingParallelViewSpecular()
        {
            const int n = 64;
            var light = Mat("Hidden/Universal Render Pipeline/StencilDeferred");
            light.EnableKeyword("_POINT");
            light.SetTexture("_DeferredDepthTexture",Pattern(n,n,i => new Color(.5f,0,0,0)));
            light.SetTexture("_GBuffer0",Pattern(n,n,i => new Color(.2f,.3f,.4f,0)));
            light.SetTexture("_DeferredMaterial",Pattern(n,n,i => new Color(.04f,0,0,1)));
            light.SetTexture("_GBuffer2",Pattern(n,n,i => new Color(0,0,-1,.5f)));
            light.SetMatrix("_DeferredInvVP",Matrix4x4.identity);
            light.SetVector("_DeferredLightPos",new Vector4(0,0,-1,0));
            light.SetVector("_DeferredLightColor",Vector4.one);
            light.SetVector("_DeferredLightAtten",new Vector4(0,1,0,1));
            light.SetVector("_DeferredCameraPos",new Vector4(0,0,-1,1));
            light.SetFloat("_DeferredSingleLightIndex",-1);
            light.SetVector("_DeferredOrthoView",new Vector4(0,0,-1,1));
            var target = Target(n,n);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            GL.Clear(false,true,Color.clear);
            RenderTexture.active = previous;
            Graphics.Blit(Texture2D.whiteTexture,target,light,1);
            yield return null;
            var flat = FinitePixels(target);
            // With parallel light and view rays, every point has NoH = LoH = 1.
            float spec = .04f * .0625f / (3 * .06251f * .06251f);
            Color expected = new Color(.192f+spec, .288f+spec, .384f+spec);
            Check("Parallel BRDF",n,n,i => Rgb(flat[i],expected), .2f, .5f);
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingHdrCurveAndExposure()
        {
            const int n = 64;
            var source = Target(n,n);
            Graphics.Blit(Texture2D.whiteTexture,source);
            var profile = Own(ScriptableObject.CreateInstance<VolumeProfile>());
            profile.Add<ColorAdjustments>(true).postExposure.Override(1f);
            var volume = Own(new GameObject("Linear HDR curve")).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100;
            volume.sharedProfile = profile;
            VolumeManager.instance.Update(volume.transform,~0);
            using (var executor = new UniversalPostProcessExecutor())
            using (var cmd = new CommandBuffer())
            {
                executor.Execute(cmd,source,Target(n,n),VolumeManager.instance.stack,n,n,n,n,true);
                Graphics.ExecuteCommandBuffer(cmd);
                yield return null;
                var strip = (RenderTexture)typeof(UniversalPostProcessExecutor)
                    .GetField("m_InternalLutHdrRT",PrivateInstance).GetValue(executor);
                var values = FinitePixels(strip);
                // 17.0 default 32-cube diagonal measured before UberPost.
                // A linear master curve preserves RGB ratios up to sampler
                // rounding. The peak is shared by all three channels.
                float[] peak = {
                    0,0,.000030518f,.00312233f,.00728226f,.01294708f,.02064514f,.03105164f,
                    .04519653f,.06433105f,.090271f,.1254883f,.1730957f,.237793f,.3251953f,.4440918f,
                    .60498047f,.82324219f,1.1191406f,1.5185547f,2.0644531f,2.7988281f,3.7949219f,5.1484375f,
                    7,9.5f,12.8359375f,17.4375f,23.671875f,32.03125f,43.5f,59.21875f
                };
                var linear = new float[32];
                for (int k = 0; k < 32; ++k)
                    linear[k] = Mathf.Max(0,(Mathf.Pow(10,(k/31f-.386036f)/.244161f)-.047996f)/5.555556f);
                Check("Compressed curve expansion",1024,32,i =>
                {
                    int r = i%32, g = i/1024, b = i/32%32;
                    int high = Mathf.Max(r,Mathf.Max(g,b));
                    float scale = (1 + peak[high])/(1 + linear[high]);
                    var expected = new Color(linear[r]*scale,linear[g]*scale,linear[b]*scale);
                    return Rgb(values[i],expected)/255;
                }, .003f, .015f);
            }
            var post = Mat("Hidden/Universal Render Pipeline/UberPost");
            post.SetVector("_Vignette_Params1",new Vector4(0,0,0,1));
            post.SetVector("_Vignette_Params2",new Vector4(.5f,.5f,1.2f,3));
            post.SetVector("_InternalLut_Params",new Vector4(0,0,0,2));
            var target = Target(n,n);
            Graphics.Blit(Pattern(n,n,i => Color.white*.25f),target,post,0);
            yield return null;
            var result = FinitePixels(target);
            Check("One stop and vignette",n,n,i =>
            {
                float x = (i%n + .5f)/n - .5f, y = (i/n + .5f)/n - .5f;
                float v = Mathf.Pow(1-1.44f*(x*x+y*y),3);
                float expected = QualitySettings.activeColorSpace == ColorSpace.Gamma
                    ? Mathf.LinearToGammaSpace(2 * Mathf.GammaToLinearSpace(.25f) * v) : .5f*v;
                return 255*Mathf.Abs(result[i].r - expected);
            },.15f,.4f);
        }

        Material ForwardSurfaceMaterial(bool transparent = false)
        {
            #if UNITY_EDITOR
            var path = UnityEditor.AssetDatabase.GUIDToAssetPath(transparent
                ? "44db6e6627494477be51f09eeb20eee0" : "91916dc043d546beb1642e96f30a5da8");
            var shader = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>(path);
            #else
            var shader = Shader.Find(transparent ? "Shader Graphs/TransparentSurface" : "Shader Graphs/ForwardSurface");
            #endif
            Assert.IsNotNull(shader);
            return Own(new Material(shader));
        }

        Color[] CameraNormals(int n)
        {
            // A normalized integer attachment can be clamped on direct
            // ReadPixels. Convert through a signed floating-point target.
            var target = Target(n,n);
            Graphics.Blit(Shader.GetGlobalTexture("_CameraNormalsTexture"),target);
            return FinitePixels(target);
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingForwardOnlyInNormals()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            data.renderingMode = RenderingMode.Deferred;
            var ao = Own(ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>());
            ao.settings.Source = ScreenSpaceAmbientOcclusionSettings.DepthSource.DepthNormals;
            ao.settings.Intensity = 1;
            data.rendererFeatures.Add(ao);
            var cam = SetCamera(data,n,out var asset);
            var panel = Quad(ForwardSurfaceMaterial(),4);
            Quad(Mat("Universal Render Pipeline/Lit"),9);
            foreach (float angle in new[] { 0f, 30f })
            {
                panel.transform.rotation = Quaternion.Euler(angle,0,0);
                cam.Render();
                yield return null;
                var samples = CameraNormals(n);
                var normal = panel.transform.rotation * Vector3.back;
                Check("Forward-only normals",n,n,i => Rgb(samples[i],
                    new Color(normal.x,normal.y,normal.z)), .8f,1);
            }
            panel.enabled = false;
            cam.Render();
            yield return null;
            var background = CameraNormals(n);
            Check("Revealed receiver",n,n,i => Rgb(background[i],new Color(0,0,-1)),.2f,.5f);
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingDepthNormalsOnlyMaterials()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            var ao = Own(ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>());
            ao.settings.Source = ScreenSpaceAmbientOcclusionSettings.DepthSource.DepthNormals;
            data.rendererFeatures.Add(ao);
            var cam = SetCamera(data,n,out var asset);
            var panel = Quad(Mat("Universal Render Pipeline/Baked Lit"),4);
            panel.transform.rotation = Quaternion.Euler(20,15,0);
            var normal = panel.transform.rotation * Vector3.back;
            foreach (var material in new[] { panel.sharedMaterial, Mat("Universal Render Pipeline/Complex Lit") })
            {
                panel.sharedMaterial = material;
                material.SetColor("_BaseColor",Color.red);
                cam.Render();
                yield return null;
                var pixels = CameraNormals(n);
                Check("Opaque depth normal",n,n,i =>
                    Rgb(pixels[i],new Color(normal.x,normal.y,normal.z)),.8f,1);
            }
            panel.enabled = false;
            cam.Render();
            yield return null;
            var empty = CameraNormals(n);
            Check("Cleared signed normals",n,n,i => Rgb(empty[i],Color.clear),.01f,.01f);
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingForwardOnlyCoverage()
        {
            // Supply diffuse light on both faces. Coverage must not depend on
            // a material emitting a fixed color in a completely black scene.
            RenderSettings.ambientLight = new Color(.35f,.35f,.35f);
            const int n = 64;
            var backing = Mat("Universal Render Pipeline/Lit");
            backing.SetColor("_BaseColor",Color.green);
            backing.SetColor("_EmissionColor",Color.green);
            backing.EnableKeyword("_EMISSION");
            var receiver = Quad(backing,8);
            receiver.transform.rotation = Quaternion.Euler(15,0,0);
            var panel = Quad(Mat("Universal Render Pipeline/Baked Lit"),4);
            var mask = Pattern(2,2,i => new Color(1,1,1,(i&1)==0 ? 0 : 1));
            mask.filterMode = FilterMode.Point;
            mask.wrapMode = TextureWrapMode.Clamp;
            var materials = new[] { panel.sharedMaterial, Mat("Universal Render Pipeline/Complex Lit") };
            foreach (var mode in new[] { RenderingMode.Deferred, RenderingMode.Forward })
            {
                var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
                data.renderingMode = mode;
                var ao = Own(ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>());
                ao.settings.Source = ScreenSpaceAmbientOcclusionSettings.DepthSource.DepthNormals;
                data.rendererFeatures.Add(ao);
                var cam = SetCamera(data,n,out var asset);
                foreach (var material in materials)
                {
                    panel.sharedMaterial = material;
                    material.SetColor("_BaseColor",Color.red);
                    material.SetFloat("_Cutoff",.5f);
                    material.SetTexture("_BaseMap",mask);
                    // All projected UVs land inside one half of the mask.
                    material.SetTextureScale("_BaseMap",new Vector2(.25f,1));
                    for (int step = 0; step < 4; ++step)
                    {
                        panel.transform.rotation = Quaternion.Euler(0,step < 2 ? 180 : 0,0);
                        material.SetFloat("_Cull",step == 0 ? 0 : 2);
                        if (step < 2) material.DisableKeyword("_ALPHATEST_ON");
                        else material.EnableKeyword("_ALPHATEST_ON");
                        material.SetTextureOffset("_BaseMap",step == 3 ? new Vector2(.5f,0) : Vector2.zero);
                        cam.Render();
                        yield return null;
                        var color = FinitePixels(cam.targetTexture);
                        bool front = step == 0 || step == 3;
                        Check("Forward-only visibility " + mode + " " + step,n,n,i =>
                        {
                            var pixel = color[i];
                            float contrast = front ? pixel.r - pixel.g : pixel.g - pixel.r;
                            return contrast > .02f && pixel.b < .01f ? 0 : 255;
                        },0,0);
                        var normals = CameraNormals(n);
                        var expected = (front ? panel : receiver).transform.rotation * Vector3.back;
                        Check("Forward-only normal " + mode + " " + step,n,n,i => Rgb(normals[i],
                            new Color(expected.x,expected.y,expected.z)),.8f,1);
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingBakedNormalMap()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            var ao = Own(ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>());
            ao.settings.Source = ScreenSpaceAmbientOcclusionSettings.DepthSource.DepthNormals;
            data.rendererFeatures.Add(ao);
            var cam = SetCamera(data,n,out var asset);
            var material = Mat("Universal Render Pipeline/Baked Lit");
            var panel = Quad(material,4);
            panel.transform.rotation = Quaternion.Euler(20,15,0);
            material.EnableKeyword("_NORMALMAP");
            foreach (float slope in new[] { .6f, -.6f })
            {
                var texel = new Color(.5f+.5f*slope,.5f,.9f,1);
                material.SetTexture("_BumpMap",Pattern(2,2,i => texel));
                cam.Render();
                yield return null;
                var pixels = CameraNormals(n);
                var normal = panel.transform.rotation * new Vector3(slope,0,-.8f);
                Check("Baked normal map " + slope,n,n,i =>
                    Rgb(pixels[i],new Color(normal.x,normal.y,normal.z)),.8f,1);
            }
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingTemporalFrameIntervals()
        {
            const int n = 256;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()),n,out var asset);
            asset.upscalingFilter = UpscalingFilterSelection.STP;
            asset.renderScale = .8f;
            var other = Own(new GameObject("Variable frame camera")).AddComponent<Camera>();
            other.CopyFrom(cam);
            other.enabled = false;
            other.targetTexture = Target(n,n,24);
            other.gameObject.AddComponent<UniversalAdditionalCameraData>();
            var mat = Mat("Universal Render Pipeline/Unlit");
            mat.SetTexture("_BaseMap",Pattern(n,n,i => (i%4 < 2) == (i/n%4 < 2) ? Color.black : Color.white));
            var panel = Quad(mat,5);
            panel.transform.localScale = Vector3.one * 6;
            var sphere = Own(GameObject.CreatePrimitive(PrimitiveType.Sphere));
            sphere.GetComponent<Renderer>().sharedMaterial = mat;
            sphere.transform.position = Vector3.forward * 3;
            for (int j = 0; j < 5; ++j)
            {
                cam.transform.position = other.transform.position = Vector3.right * (.023f*j);
                sphere.transform.position += Vector3.right*.05f;
                cam.Render();
                other.Render();
                yield return null;
            }
            var steady = FinitePixels(cam.targetTexture);
            var control = FinitePixels(other.targetTexture);
            Check("Matched intervals",n,n,i => Rgb(steady[i],control[i]),.01f,.1f);
            var renderer = asset.GetRenderer(0);
            var histories = (IDictionary)typeof(UniversalRenderer).GetField("m_StpHistories",PrivateInstance).GetValue(renderer);
            var state = histories[other.GetInstanceID()];
            float expectedInterval = Time.deltaTime * .01f;
            Assert.Greater(expectedInterval,0);
            state.GetType().GetField("deltaTime",PrivateInstance).SetValue(state,expectedInterval);
            sphere.transform.position += Vector3.right*-.3f;
            cam.transform.position = other.transform.position = Vector3.right * .4f;
            cam.Render();
            other.Render();
            yield return null;
            var a = FinitePixels(cam.targetTexture);
            var b = FinitePixels(other.targetTexture);
            // A short prior step followed by a rapid pan and a moving
            // occluder must change history rejection, with bounded error.
            double difference = 0;
            for (int i = 0; i < a.Length; ++i)
                difference += Rgb(a[i], b[i]);
            Assert.Greater(difference / a.Length, .05, "STP ignored the prior frame interval");
            Check("Bounded interval response",n,n,i => Rgb(a[i],b[i]),8,30);
        }

        sealed class UnlitVisibility : ScriptableRenderPass
        {
            public Texture mask;
            public float strength;
            public UnlitVisibility() => renderPassEvent = RenderPassEvent.BeforeRenderingOpaques;
            public override void RecordRenderGraph(RenderGraphModule.RenderGraph graph, ContextContainer frame)
            {
                Shader.SetGlobalTexture("_ScreenSpaceOcclusionTexture",mask);
                Shader.SetGlobalVector("_AmbientOcclusionParam",new Vector4(1,0,0,strength));
                Shader.EnableKeyword("_SCREEN_SPACE_OCCLUSION");
            }
        }

        [UnityTest]
        public IEnumerator SurfaceSamplingUnlitDirectVisibility()
        {
            const int n = 64;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()),n,out var asset);
            var panel = Quad(ForwardSurfaceMaterial(),4);
            var oldAO = Shader.GetGlobalTexture("_ScreenSpaceOcclusionTexture");
            var oldParams = Shader.GetGlobalVector("_AmbientOcclusionParam");
            bool oldKeyword = Shader.IsKeywordEnabled("_SCREEN_SPACE_OCCLUSION");
            try
            {
                var pass = new UnlitVisibility { mask = Pattern(n,n,i => Color.white*.25f) };
                foreach (bool transparent in new[] { false, true })
                {
                    if (transparent) panel.sharedMaterial = ForwardSurfaceMaterial(true);
                    Color[] full = null;
                    foreach (float factor in new[] { 0f, .8f })
                    {
                        pass.strength = factor;
                        asset.GetRenderer(0).EnqueuePass(pass);
                        cam.Render();
                        yield return null;
                        var image = FinitePixels(cam.targetTexture);
                        if (full == null)
                        {
                            full = image;
                            Assert.Greater(full[n*n/2].r,.25f);
                        }
                        Check("Unlit screen visibility",n,n,i => Rgb(image[i],full[i]*(transparent ? 1 : 1-.75f*factor)),1,1);
                    }
                }
            }
            finally
            {
                Shader.SetGlobalTexture("_ScreenSpaceOcclusionTexture",oldAO);
                Shader.SetGlobalVector("_AmbientOcclusionParam",oldParams);
                if (!oldKeyword) Shader.DisableKeyword("_SCREEN_SPACE_OCCLUSION");
            }
        }
    }
}
