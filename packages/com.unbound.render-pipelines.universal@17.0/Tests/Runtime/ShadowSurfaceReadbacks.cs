// SPDX-License-Identifier: MIT
using System.Collections;
using NUnit.Framework;
using UnityEngine.Experimental.Rendering;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Universal.Tests
{
    public partial class UniversalGpuParityTests
    {
        [UnityTest]
        public IEnumerator ShadowSurfaceProbeCapacityReuse()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            data.renderingMode = RenderingMode.ForwardPlus;
            var cam = SetCamera(data,n,out var asset);
            var metal = Mat("Universal Render Pipeline/Lit");
            metal.SetFloat("_Metallic",1);
            metal.SetFloat("_Smoothness",.5f);
            Quad(metal,4);
            var cube = Own(new Cubemap(16,TextureFormat.RGBAHalf,false));
            var pixels = new Color[256];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.green;
            for (int face = 0; face < 6; face++)
                cube.SetPixels(pixels,(CubemapFace)face);
            cube.Apply();
            ReflectionProbe last = null;
            for (int i = 0; i < 9; i++)
            {
                last = Own(new GameObject("Shared environment")).AddComponent<ReflectionProbe>();
                last.mode = ReflectionProbeMode.Custom;
                last.customBakedTexture = cube;
                last.size = Vector3.one * 40;
            }
            yield return null;
            var manager = ((UniversalRenderer)asset.GetRenderer(0)).reflectionProbeManager;
            RenderTexture atlas = null;
            foreach (bool enabled in new[] { true, false, true, false })
            {
                last.enabled = enabled;
                cam.Render();
                yield return null;
                var image = FinitePixels(cam.targetTexture);
                Assert.Greater(image[n*n/2].g,.8f);
                Assert.AreEqual(enabled ? 9 : 8,manager.LastProbeCount);
                if (atlas != null)
                {
                    Assert.AreSame(atlas,manager.AtlasTexture);
                    Assert.AreEqual(0,manager.LastBlitCount);
                }
                atlas = manager.AtlasTexture;
                int bytes = atlas.graphicsFormat == GraphicsFormat.B10G11R11_UFloatPack32 ? 4 : 8;
                Assert.LessOrEqual(atlas.width * atlas.height * bytes,1024*1024*8);
            }
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceDeferredTargetReuse()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            data.renderingMode = RenderingMode.Deferred;
            var cam = SetCamera(data,n,out var asset);
            var mat = Mat("Universal Render Pipeline/Lit");
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",Color.red);
            Quad(mat,4);
            var renderer = (UniversalRenderer)asset.GetRenderer(0);
            RenderTexture[] first = null;
            foreach (bool compact in new[] { false,true,false })
            {
                cam.targetTexture = Target(n,n,24,compact ? RenderTextureFormat.ARGB32 : RenderTextureFormat.ARGBHalf);
                cam.Render();
                yield return null;
                var image = FinitePixels(cam.targetTexture);
                Assert.Greater(image[n*n/2].r,.95f);
                var buffers = renderer.GBufferTexturesForDiagnostics;
                if (renderer.renderingModeActual == RenderingMode.Forward)
                {
                    Assert.IsNull(buffers[0]);
                    continue;
                }
                if (first == null) first = (RenderTexture[])buffers.Clone();
                for (int i = 0; i < (compact ? 3 : 4); i++)
                    Assert.AreSame(first[i],buffers[i]);
            }
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceStpCompatibilityFallback()
        {
            const int n = 64;
            var graph = GraphicsSettings.GetRenderPipelineSettings<RenderGraphSettings>();
            Assert.IsNotNull(graph);
            bool previous = graph.enableRenderCompatibilityMode;
            try
            {
                graph.enableRenderCompatibilityMode = true;
                var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()),n,out var asset);
                asset.upscalingFilter = UpscalingFilterSelection.STP;
                cam.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.TemporalAntiAliasing;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                var mat = Mat("Universal Render Pipeline/Unlit");
                mat.SetColor("_BaseColor",Color.green);
                var panel = Quad(mat,4);
                cam.Render();
                yield return null;
                var image = FinitePixels(cam.targetTexture);
                Assert.Greater(image[n*n/2].g,.5f);
                var renderer = asset.GetRenderer(0);
                var executor = typeof(ScriptableRenderer).GetField("m_PostProcess",PrivateInstance).GetValue(renderer);
                Assert.IsNull(typeof(UniversalRenderer).GetField("m_StpOutputRT",PrivateInstance).GetValue(renderer));
                if (executor != null)
                    Assert.IsNull(typeof(UniversalPostProcessExecutor).GetField("m_UberOutRT",PrivateInstance).GetValue(executor));

                // At exactly 2x magnification the fallback is Auto -> Point,
                // including nonuniform content. Linear must give a different edge.
                asset.renderScale = .5f;
                cam.orthographic = true;
                cam.orthographicSize = 1;
                panel.transform.localScale = Vector3.one * 2;
                var edge = Pattern(2,2,i => (i & 1) == 0 ? Color.green : Color.red);
                edge.filterMode = FilterMode.Point;
                mat.SetColor("_BaseColor",Color.white);
                mat.SetTexture("_BaseMap",edge);
                cam.Render();
                yield return null;
                var automatic = FinitePixels(cam.targetTexture);
                asset.upscalingFilter = UpscalingFilterSelection.Point;
                cam.Render();
                yield return null;
                var point = FinitePixels(cam.targetTexture);
                Check("STP fallback",n,n,i => Rgb(automatic[i],point[i]),.01f,.02f);
                asset.upscalingFilter = UpscalingFilterSelection.Linear;
                cam.Render();
                yield return null;
                var linear = FinitePixels(cam.targetTexture);
                Assert.Greater(Rgb(point[n/2],linear[n/2]),5);
            }
            finally { graph.enableRenderCompatibilityMode = previous; }
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceProbeSeams()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            data.renderingMode = RenderingMode.ForwardPlus;
            var cam = SetCamera(data, n, out var asset);
            Quad(Mat("Universal Render Pipeline/Lit"),4);
            var cube = Own(new Cubemap(128,TextureFormat.RGBAHalf,false));
            var colors = new Color[128 * 128];
            for (int i = 0; i < colors.Length; i++)
                colors[i] = new Color((i % 128) / 128f,(i / 128) / 128f,1);
            for (int face = 0; face < 6; face++)
                cube.SetPixels(colors,(CubemapFace)face);
            cube.Apply();
            var probe = Own(new GameObject("Seam gradient")).AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = cube;
            probe.size = Vector3.one * 40;
            yield return null;
            cam.Render();
            yield return null;
            var atlas = ((UniversalRenderer)asset.GetRenderer(0)).reflectionProbeManager.AtlasTexture;
            Assert.IsNotNull(atlas);
            int side = atlas.graphicsFormat == GraphicsFormat.B10G11R11_UFloatPack32 ? 512 : 256;
            Assert.AreEqual(side,atlas.width);
            Assert.AreEqual(side,atlas.height);
            var tile = Own(new Texture2D(side,side,TextureFormat.RGBAFloat,false,true));
            var old = RenderTexture.active;
            try
            {
                RenderTexture.active = atlas;
                tile.ReadPixels(new Rect(0,0,side,side),0,0);
                tile.Apply();
            }
            finally { RenderTexture.active = old; }
            var pixels = tile.GetPixels();
            Assert.Greater(pixels[side*side/2+side/2].b,.95f);
            Assert.Greater(Rgb(pixels[side+20],pixels[side+120]),2);
            Check("Octahedral border",side-2,4,i =>
            {
                int x = 1 + i % (side-2);
                int reverse = side - 1 - x;
                switch (i / (side-2))
                {
                    case 0: return Rgb(pixels[x],pixels[side + reverse]);
                    case 1: return Rgb(pixels[(side-1)*side+x],pixels[(side-2)*side+reverse]);
                    case 2: return Rgb(pixels[x*side],pixels[reverse*side+1]);
                    default: return Rgb(pixels[x*side+side-1],pixels[reverse*side+side-2]);
                }
            },.02f,.4f);
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceStpGradingAttachment()
        {
            const int n = 64;
            var src = Target(n,n,0,RenderTextureFormat.RGB111110Float);
            var dst = Target(n,n);
            Graphics.Blit(Pattern(n,n,i => new Color((i%n)/64f,(i/n)/64f,.4f)),src);
            using var executor = new UniversalPostProcessExecutor();
            using var cmd = new CommandBuffer();
            var field = typeof(UniversalPostProcessExecutor).GetField("m_UberOutRT",PrivateInstance);
            foreach (var filter in new[] { UpscalingFilterSelection.Linear, UpscalingFilterSelection.STP })
            {
                executor.Execute(cmd,src,dst,VolumeManager.instance.stack,n,n,n,n,true,
                    antialiasing: AntialiasingMode.TemporalAntiAliasing, upscalingFilter: filter);
                Graphics.ExecuteCommandBuffer(cmd);
                cmd.Clear();
                yield return null;
                var graded = field.GetValue(executor) as RenderTexture;
                if (filter == UpscalingFilterSelection.Linear)
                {
                    Assert.IsNull(graded);
                    continue;
                }
                Assert.IsNotNull(graded);
                Assert.AreEqual(src.graphicsFormat,graded.graphicsFormat);
                var expected = FinitePixels(graded);
                var result = FinitePixels(dst);
                Assert.Greater(Rgb(expected[n+1],expected[n*n-1]),10);
                Check("Temporal graded output",n,n,i => Rgb(expected[i],result[i]),.05f,.1f);
            }
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceProbeRoughness()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            data.renderingMode = RenderingMode.ForwardPlus;
            var cam = SetCamera(data, n, out _);
            var mat = Mat("Universal Render Pipeline/Lit");
            mat.SetFloat("_Metallic", 1);
            Quad(mat,4);
            var cube = Own(new Cubemap(128,TextureFormat.RGBAHalf,true));
            // Red identifies the source mip, green checks energy and blue
            // distinguishes a selected mip from a blend of two neighbors.
            for (int mip = 0; mip < cube.mipmapCount; mip++)
            {
                int side = cube.width >> mip;
                var pixels = new Color[side * side];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color(mip, 1, mip % 2);
                for (int face = 0; face < 6; face++)
                    cube.SetPixels(pixels,(CubemapFace)face,mip);
            }
            cube.Apply(false);
            var probe = Own(new GameObject("Mip ladder")).AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = cube;
            probe.size = Vector3.one * 40;
            yield return null;
            // Observed at smoothness 1.0, 0.9, ... 0.0 on the reference
            // renderer with one 128-pixel probe and no direct lighting.
            int[] levels = { 0,1,2,3,3,4,5,5,5,6,6 };
            for (int step = 0; step < levels.Length; step++)
            {
                float roughness = step * .1f;
                mat.SetFloat("_Smoothness", 1 - roughness);
                cam.Render();
                yield return null;
                var image = FinitePixels(cam.targetTexture);
                int mip = levels[step];
                Color expected = new Color(mip,1,mip%2) / (1 + Mathf.Pow(roughness,4));
                Check("Forward+ mip " + step,n,n,i => Rgb(image[i],expected),.4f,.6f);
            }
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceStpResolvePrecision()
        {
            const int n = 64;
            const GraphicsFormat packed = GraphicsFormat.B10G11R11_UFloatPack32;
            const GraphicsFormat wide = GraphicsFormat.R16G16B16A16_SFloat;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out var asset);
            asset.upscalingFilter = UpscalingFilterSelection.STP;
            asset.renderScale = .8f;
            var mat = Mat("Universal Render Pipeline/Unlit");
            mat.SetColor("_BaseColor", Color.green);
            Quad(mat,4);
            var renderer = asset.GetRenderer(0);
            var field = typeof(UniversalRenderer).GetField("m_StpOutputRT",PrivateInstance);
            RenderTexture first = null, firstGraded = null;
            var executorField = typeof(ScriptableRenderer).GetField("m_PostProcess",PrivateInstance);
            var gradedField = typeof(UniversalPostProcessExecutor).GetField("m_UberOutRT",PrivateInstance);
            foreach (bool compact in new[] { false, true, false })
            {
                // Switch precision while reusing both the renderer and size.
                cam.targetTexture = Target(n,n,24,compact ? RenderTextureFormat.ARGB32 : RenderTextureFormat.ARGBHalf);
                cam.Render();
                yield return null;
                var resolved = (RenderTexture)field.GetValue(renderer);
                Assert.IsNotNull(resolved);
                bool canPack = SystemInfo.IsFormatSupported(packed, GraphicsFormatUsage.Blend)
                    && SystemInfo.IsFormatSupported(packed, GraphicsFormatUsage.LoadStore);
                Assert.AreEqual(compact && canPack ? packed : wide, resolved.graphicsFormat);
                Assert.AreEqual(n,resolved.width);
                Assert.AreEqual(n,resolved.height);
                var graded = (RenderTexture)gradedField.GetValue(executorField.GetValue(renderer));
                Assert.IsNotNull(graded);
                Assert.AreEqual(resolved.graphicsFormat,graded.graphicsFormat);
                if (!compact)
                {
                    if (!object.ReferenceEquals(first,null))
                    {
                        Assert.AreSame(first,resolved);
                        Assert.AreSame(firstGraded,graded);
                    }
                    first = resolved;
                    firstGraded = graded;
                }
                var image = FinitePixels(resolved);
                Check("STP resolve " + compact,n,n,i => Rgb(image[i],Color.green),1,3);
            }
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceUnlitCasterFootprint()
        {
            const int n = 64;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out var asset);
            asset.additionalLightsShadowmapResolution = 512;
            typeof(UniversalRenderPipelineAsset).GetField("m_AdditionalLightShadowsSupported",
                PrivateInstance).SetValue(asset, true);
            var lamp = Own(new GameObject("Spotlight")).AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.range = 12;
            lamp.spotAngle = 90;
            lamp.shadows = LightShadows.Hard;
            var blocker = Quad(ForwardSurfaceMaterial(), 3);
            blocker.transform.localScale = Vector3.one * 3;
            blocker.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            var lit = Mat("Universal Render Pipeline/Lit");
            Quad(lit, 6).shadowCastingMode = ShadowCastingMode.Off;
            var blit = Mat("Hidden/Universal Tests/Shadow Depth");
            var depth = Target(n, n, 0, RenderTextureFormat.RFloat);
            foreach (var material in new[] { lit, blocker.sharedMaterial, ForwardSurfaceMaterial(true) })
            {
                blocker.sharedMaterial = material;
                // A three-unit square at distance three covers the middle
                // half of a 90-degree cone along both axes.
                asset.shadowDepthBias = asset.shadowNormalBias = 0;
                cam.Render();
                yield return null;
                var atlas = Shader.GetGlobalTexture("_AdditionalLightsShadowmapTexture") as RenderTexture;
                Assert.IsNotNull(atlas);
                Graphics.Blit(atlas, depth, blit);
                var pixels = FinitePixels(depth);
                Check("Spot silhouette " + material.shader.name, n, n, i =>
                {
                    bool covered = SystemInfo.usesReversedZBuffer ? pixels[i].r > 0 : pixels[i].r < 1;
                    int x = i % n, y = i / n;
                    bool expected = x >= 16 && x < 48 && y >= 16 && y < 48;
                    return covered == expected ? 0 : 1;
                }, 0, 0);
                int center = n * (n/2) + n/2;
                asset.shadowDepthBias = 3;
                cam.Render();
                yield return null;
                Graphics.Blit(atlas, depth, blit);
                var biased = FinitePixels(depth);
                float change = biased[center].r - pixels[center].r;
                Assert.Greater(SystemInfo.usesReversedZBuffer ? -change : change, .00001f);
            }
            var target = (RenderTexture)Shader.GetGlobalTexture("_AdditionalLightsShadowmapTexture");
            Assert.AreEqual(GraphicsFormat.D16_UNorm, target.depthStencilFormat);
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceInheritedFilterAndCasterBias()
        {
            const int n = 64;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out var asset);
            asset.mainLightShadowmapResolution = 512;
            asset.shadowDepthBias = 1;
            asset.shadowNormalBias = 0;
            typeof(UniversalRenderPipelineAsset).GetField("m_SoftShadowQuality",
                PrivateInstance).SetValue(asset, SoftShadowQuality.High);
            var sun = Own(new GameObject("Sun")).AddComponent<Light>();
            sun.type = LightType.Directional;
            var extra = sun.GetUniversalAdditionalLightData();
            var lit = Mat("Universal Render Pipeline/Lit");
            var blocker = Quad(lit, 3);
            blocker.transform.localScale = Vector3.one * 2;
            blocker.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            Quad(lit, 6).shadowCastingMode = ShadowCastingMode.Off;
            sun.shadows = LightShadows.Hard;
            cam.Render();
            yield return null;
            float hard = Shader.GetGlobalVector("_ShadowBias").x;
            Assert.Less(hard, 0);
            sun.shadows = LightShadows.Soft;
            foreach (var q in new[] { SoftShadowQuality.UsePipelineSettings, SoftShadowQuality.High, SoftShadowQuality.Low })
            {
                extra.softShadowQuality = q;
                cam.Render();
                yield return null;
                var pixels = FinitePixels(cam.targetTexture);
                float radius = q == SoftShadowQuality.Low ? 1.5f : q == SoftShadowQuality.High ? 3.5f : 2.5f;
                Assert.AreEqual(radius, Shader.GetGlobalVector("_ShadowBias").x / hard, .0001f);
                Assert.AreEqual(q == SoftShadowQuality.Low ? 1 : 3, Shader.GetGlobalVector("_MainLightShadowParams").y);
                Assert.Less(pixels[n*n/2+n/2].r, .25f * pixels[n*n/2+4].r);
                var atlas = (RenderTexture)Shader.GetGlobalTexture("_MainLightShadowmapTexture");
                Assert.AreEqual(GraphicsFormat.D16_UNorm, atlas.depthStencilFormat);
            }
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceGlossyHighlight()
        {
            const int n = 64;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out _);
            cam.orthographic = true;
            cam.orthographicSize = 2;
            var sun = Own(new GameObject("Normal incidence")).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.None;
            var lit = Mat("Universal Render Pipeline/Lit");
            lit.SetFloat("_Metallic", 1);
            lit.SetColor("_BaseColor", Color.white);
            lit.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            Quad(lit, 5);
            foreach (float s in new[] { .5f, .85f })
            {
                lit.SetFloat("_Smoothness", s);
                cam.Render();
                yield return null;
                var image = FinitePixels(cam.targetTexture);
                float roughness = (1-s)*(1-s);
                float d = roughness*roughness + .00001f;
                float expected = roughness*roughness/(d*d*(4*roughness + 2));
                Check("Normal-incidence reflectance", n, n,
                    i => Mathf.Abs(image[i].r / expected - 1), .025f, .03f);
            }
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceLightColorSpace()
        {
            const int n = 64;
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            bool oldLinear = GraphicsSettings.lightsUseLinearIntensity;
            bool oldTemperature = GraphicsSettings.lightsUseColorTemperature;
            try
            {
                GraphicsSettings.lightsUseLinearIntensity = !linear;
                GraphicsSettings.lightsUseColorTemperature = false;
                var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out _);
                var sun = Own(new GameObject("Tinted light")).AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.color = new Color(1,.8f,.6f);
                sun.intensity = 1.7f;
                var mat = Mat("Universal Render Pipeline/Lit");
                mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                Quad(mat,4);
                sun.enabled = false;
                cam.Render();
                yield return null;
                var ambient = FinitePixels(cam.targetTexture);
                Check("Flat black",n,n,i => Rgb(ambient[i],Color.black),.01f,.02f);
                sun.enabled = true;
                cam.Render();
                yield return null;
                var lit = FinitePixels(cam.targetTexture);
                Color light = linear ? sun.color.linear : sun.color;
                Check("Directional intensity",n,n,i => Rgb(lit[i] - ambient[i], light * (1.7f * .96f)),.25f,.4f);
                Assert.AreEqual(linear, GraphicsSettings.lightsUseLinearIntensity);
                Assert.IsTrue(GraphicsSettings.lightsUseColorTemperature);
            }
            finally
            {
                GraphicsSettings.lightsUseLinearIntensity = oldLinear;
                GraphicsSettings.lightsUseColorTemperature = oldTemperature;
            }
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceAmbientProbe()
        {
            const int n = 64;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out _);
            var tint = new Color(.2f,.25f,.35f);
            RenderSettings.ambientLight = tint;
            var lit = Mat("Universal Render Pipeline/Lit");
            lit.SetFloat("_Smoothness",0);
            Quad(lit,4);
            cam.Render();
            yield return null;
            var image = FinitePixels(cam.targetTexture);
            Color ambient = QualitySettings.activeColorSpace == ColorSpace.Linear ? tint.linear : tint;
            Check("White dielectric ambient",n,n,i => Rgb(image[i],ambient * .96f),.1f,.2f);
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceComplexMaterial()
        {
            const int n = 64;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out _);
            var sun = Own(new GameObject("Oblique light")).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(15, -30, 0);
            var lit = Mat("Universal Render Pipeline/Lit");
            var complex = Mat("Universal Render Pipeline/Complex Lit");
            var wall = Quad(lit, 4);
            var normal = Pattern(4,4,i => new Color(.7f,.5f,.96f,1));
            Color[] control = null;
            foreach (var m in new[] { lit, complex })
            {
                m.SetColor("_BaseColor", new Color(.5f,.3f,.2f));
                m.SetColor("_EmissionColor", new Color(.2f,.1f,.05f));
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_BumpMap", normal);
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_Metallic", .5f);
                m.SetFloat("_Smoothness", .5f);
                wall.sharedMaterial = m;
                cam.Render();
                yield return null;
                var image = FinitePixels(cam.targetTexture);
                Assert.Greater(image[0].r, .2f);
                if (control == null) control = image;
                else Check("Uncoated Complex Lit", n, n, i => Rgb(control[i], image[i]), .05f, .2f);
            }
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceSimpleNormalMap()
        {
            const int n = 64;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out _);
            var sun = Own(new GameObject("Raking light")).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(0,-60,0);
            var mat = Mat("Universal Render Pipeline/Simple Lit");
            mat.SetColor("_BaseColor",Color.white);
            mat.SetTexture("_BumpMap", Pattern(2,2,i => new Color(.8f,.5f,.9f,1)));
            Quad(mat, 4);
            cam.Render();
            yield return null;
            var plain = FinitePixels(cam.targetTexture);
            mat.EnableKeyword("_NORMALMAP");
            cam.Render();
            yield return null;
            var mapped = FinitePixels(cam.targetTexture);
            float delta = .6f * Mathf.Sin(Mathf.PI / 3) + .8f * .5f - .5f;
            Check("Simple Lit tangent response",n,n,i =>
                Mathf.Abs(mapped[i].r - plain[i].r - delta), .01f,.02f);
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceParticleEmission()
        {
            const int n = 64;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out _);
            var mat = Mat("Universal Render Pipeline/Particles/Unlit");
            var tint = new Color(1.5f,.75f,.25f);
            mat.EnableKeyword("_EMISSION");
            var wall = Quad(mat, 4);
            var mesh = Own(wall.GetComponent<MeshFilter>().mesh);
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            foreach (bool emission in new[] { false, true })
            {
                mat.SetColor("_BaseColor", emission ? Color.black : tint);
                mat.SetColor("_EmissionColor", emission ? tint : Color.black);
                cam.Render();
                yield return null;
                var image = FinitePixels(cam.targetTexture);
                var expected = emission || QualitySettings.activeColorSpace == ColorSpace.Gamma ? tint : tint.linear;
                Check("Particle HDR emission " + emission,n,n,i => Rgb(image[i],expected), .5f,.7f);
            }
        }

        [UnityTest]
        public IEnumerator ShadowSurfaceGradingDarkPrimaries()
        {
            const int n = 64;
            var source = Target(n,n);
            Graphics.Blit(Texture2D.whiteTexture, source);
            var profile = Own(ScriptableObject.CreateInstance<VolumeProfile>());
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            var volume = Own(new GameObject("Neutral primaries")).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100;
            volume.sharedProfile = profile;
            VolumeManager.instance.Update(volume.transform,~0);
            using var executor = new UniversalPostProcessExecutor();
            using var cmd = new CommandBuffer();
            executor.Execute(cmd,source,Target(n,n),VolumeManager.instance.stack,n,n,n,n,true);
            Graphics.ExecuteCommandBuffer(cmd);
            yield return null;
            var strip = (RenderTexture)typeof(UniversalPostProcessExecutor)
                .GetField("m_InternalLutHdrRT",PrivateInstance).GetValue(executor);
            var pixels = FinitePixels(strip);
            // Black stays black. Isolated dark primaries acquire a small
            // secondary component after HSV grading in the 17.0 neutral strip.
            Assert.Less(pixels[0].maxColorComponent,.000001f);
            float[] floor = { .00009757f,.00009799f,.00009853f,.00009924f,
                              .00010026f,.00010163f,.00010353f,.00010604f };
            Check("Neutral primary axes",8,3,i =>
            {
                int axis = i/8, step = i%8;
                int offset = (step+3) * (axis == 0 ? 1 : axis == 1 ? 1024 : 32);
                var v = pixels[offset];
                return Mathf.Abs(Mathf.Min(v.r,Mathf.Min(v.g,v.b)) - floor[step]);
            },.000005f,.000006f);
        }
    }
}
