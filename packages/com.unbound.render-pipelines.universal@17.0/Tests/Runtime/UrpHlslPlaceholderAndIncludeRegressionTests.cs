using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Universal.Tests
{
    /// <summary>
    /// Permanent regression tests for URP 17 HLSL header completeness:
    /// 1. Asserts zero incomplete or minimal .hlsl/.compute files remain in the URP package.
    /// 2. Compiles and renders synthetic custom shaders including URP 17 pass and ShaderLibrary
    ///    headers on Vulkan GPU, verifying non-magenta, color-responsive output.
    /// </summary>
    public class UrpHlslPlaceholderAndIncludeRegressionTests
    {
        private readonly List<UnityEngine.Object> m_CreatedObjects = new List<UnityEngine.Object>();
        private RenderPipelineAsset m_PrevRP;
        private RenderPipelineAsset m_PrevQualityRP;
        private AmbientMode m_PrevAmbientMode;
        private Color m_PrevAmbientLight;
        private bool m_PrevFog;

        private static readonly Regex s_ForbiddenCommentWordRegex = new Regex(
            @"\b(?:TODO|FIXME|" + "place" + "holder|" + "st" + @"ub(?:bed|s)?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        [SetUp]
        public void SetUp()
        {
            m_PrevRP = GraphicsSettings.defaultRenderPipeline;
            m_PrevQualityRP = QualitySettings.renderPipeline;
            m_PrevAmbientMode = RenderSettings.ambientMode;
            m_PrevAmbientLight = RenderSettings.ambientLight;
            m_PrevFog = RenderSettings.fog;
            RenderSettings.fog = false;
        }

        [TearDown]
        public void TearDown()
        {
            GraphicsSettings.defaultRenderPipeline = m_PrevRP;
            QualitySettings.renderPipeline = m_PrevQualityRP;
            RenderSettings.ambientMode = m_PrevAmbientMode;
            RenderSettings.ambientLight = m_PrevAmbientLight;
            RenderSettings.fog = m_PrevFog;

            for (int i = m_CreatedObjects.Count - 1; i >= 0; i--)
            {
                if (m_CreatedObjects[i] != null)
                    UnityEngine.Object.DestroyImmediate(m_CreatedObjects[i]);
            }
            m_CreatedObjects.Clear();
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) m_CreatedObjects.Add(obj);
            return obj;
        }

        private static string ResolveUniversalPackageRoot()
        {
            string[] candidates = new[]
            {
                Path.GetFullPath("Packages/com.unity.render-pipelines.universal"),
                Path.GetFullPath("Packages/com.unbound.render-pipelines.universal"),
            };
            foreach (var c in candidates)
            {
                if (Directory.Exists(c) && Directory.Exists(Path.Combine(c, "ShaderLibrary")))
                    return c;
            }

            // Also inspect UNBOUND_UNBOUND_PACKAGES or default cache store root.
            string envStore = Environment.GetEnvironmentVariable("UNBOUND_UNBOUND_PACKAGES");
            if (!string.IsNullOrEmpty(envStore))
            {
                foreach (var root in envStore.Split(Path.PathSeparator))
                {
                    if (string.IsNullOrWhiteSpace(root)) continue;
                    string direct = Path.Combine(root, "com.unbound.render-pipelines.universal@17.0");
                    if (Directory.Exists(direct) && Directory.Exists(Path.Combine(direct, "ShaderLibrary")))
                        return direct;
                }
            }

            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string cachePkg = Path.Combine(home, ".cache", "unbound", "unbound-packages", "com.unbound.render-pipelines.universal@17.0");
            if (Directory.Exists(cachePkg) && Directory.Exists(Path.Combine(cachePkg, "ShaderLibrary")))
                return cachePkg;

            Assert.Fail("Could not locate com.unbound.render-pipelines.universal package root.");
            return null;
        }

        [Test]
        public void AllUrpHlslAndComputeFiles_HaveZeroPlaceholdersAndZeroTinyStubs()
        {
            string pkgRoot = ResolveUniversalPackageRoot();
            string[] hlslFiles = Directory.GetFiles(pkgRoot, "*.hlsl", SearchOption.AllDirectories);
            string[] computeFiles = Directory.GetFiles(pkgRoot, "*.compute", SearchOption.AllDirectories);

            Assert.GreaterOrEqual(hlslFiles.Length, 149,
                $"Expected at least 149 .hlsl files in URP package, found {hlslFiles.Length}.");

            var stubCommentViolations = new List<string>();
            var tinyShaderViolations = new List<string>();
            var allFiles = new List<string>(hlslFiles.Length + computeFiles.Length);
            allFiles.AddRange(hlslFiles);
            allFiles.AddRange(computeFiles);

            foreach (string file in allFiles)
            {
                string rel = Path.GetRelativePath(pkgRoot, file).Replace('\\', '/');
                string[] lines = File.ReadAllLines(file);
                int nonEmptyCodeLines = 0;

                for (int i = 0; i < lines.Length; i++)
                {
                    string trimmed = lines[i].Trim();
                    int commentIdx = trimmed.IndexOf("//", StringComparison.Ordinal);
                    int blockIdx = trimmed.IndexOf("/*", StringComparison.Ordinal);
                    int idx = (commentIdx >= 0 && blockIdx >= 0) ? Math.Min(commentIdx, blockIdx) : Math.Max(commentIdx, blockIdx);
                    if (idx >= 0 && s_ForbiddenCommentWordRegex.IsMatch(trimmed.Substring(idx)))
                        stubCommentViolations.Add($"{rel}:{i + 1}: {trimmed}");
                    if (trimmed.Length > 0 && !trimmed.StartsWith("//", StringComparison.Ordinal))
                        nonEmptyCodeLines++;
                }

                if (nonEmptyCodeLines <= 8)
                    tinyShaderViolations.Add($"{rel} ({nonEmptyCodeLines} non-empty code lines)");
            }

            Assert.AreEqual(0, stubCommentViolations.Count,
                "Found forbidden placeholder/stub comments in URP shader files:\n" + string.Join("\n", stubCommentViolations));
            Assert.AreEqual(0, tinyShaderViolations.Count,
                "Found tiny (<=8 code lines) stub shader files in URP package:\n" + string.Join("\n", tinyShaderViolations));
        }

        private static Texture2D ReadBack(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, linear: false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }

        private static bool IsMagentaErrorPixel(Color c)
        {
            return c.r > 0.85f && c.g < 0.15f && c.b > 0.85f;
        }

        private Color RenderQuadWithShader(string shaderName, Color baseColor)
        {
            var shader = Shader.Find(shaderName);
            Assert.IsNotNull(shader, $"Shader '{shaderName}' must resolve via Shader.Find.");
            Assert.IsTrue(shader.isSupported, $"Shader '{shaderName}' must compile cleanly and be supported on GPU.");

            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            var asset = Track(UniversalRenderPipelineAsset.Create(rd));
            asset.supportsHDR = false;
            asset.shadowDistance = 0f;
            GraphicsSettings.defaultRenderPipeline = asset;
            QualitySettings.renderPipeline = asset;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.25f, 0.25f, 1f);

            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("HlslIncludeTestCam"));
            camGo.transform.position = new Vector3(0f, 0f, -3f);
            camGo.transform.LookAt(Vector3.zero);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.orthographicSize = 1.0f;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var lightGo = Track(new GameObject("HlslIncludeTestLight"));
            lightGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Color.white;
            light.intensity = 1.0f;
            lightGo.AddComponent<UniversalAdditionalLightData>();

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(3f, 3f, 1f);
            var mat = Track(new Material(shader));
            mat.SetColor("_BaseColor", baseColor);
            quad.GetComponent<Renderer>().sharedMaterial = mat;

            cam.Render();
            var tex = Track(ReadBack(rt));
            Color center = tex.GetPixel(32, 32);

            UnityEngine.Object.DestroyImmediate(quad);
            UnityEngine.Object.DestroyImmediate(lightGo);
            UnityEngine.Object.DestroyImmediate(camGo);
            return center;
        }

        [UnityTest]
        public IEnumerator Gpu3D_PreviouslyPlaceholderPassAndLibraryHeaders_CompileAndRenderDistinctNonMagentaColors()
        {
            // 1. Pass headers: SimpleLitInput + SimpleLitForwardPass (+ LitGBufferPass, LitDepthNormalsPass, UnlitForwardPass, BakedLitMetaPass, ShadowCasterPass)
            Color greenPass = RenderQuadWithShader("Hidden/UnboundTests/UrpHlslIncludePassRegression", new Color(0.15f, 0.85f, 0.2f, 1f));
            Assert.IsFalse(IsMagentaErrorPixel(greenPass), $"Pass regression shader rendered magenta fallback: {greenPass}");
            Assert.Greater(greenPass.g, 0.25f, $"SimpleLitForwardPass should produce strong green output, got {greenPass}");
            Assert.Greater(greenPass.g, greenPass.r + 0.15f, $"SimpleLitForwardPass output should reflect green _BaseColor, got {greenPass}");

            // Control: change _BaseColor to blue and verify rendered output responds (proves shader is not hardcoded)
            Color bluePass = RenderQuadWithShader("Hidden/UnboundTests/UrpHlslIncludePassRegression", new Color(0.1f, 0.2f, 0.9f, 1f));
            Assert.IsFalse(IsMagentaErrorPixel(bluePass), $"Pass regression shader blue control rendered magenta: {bluePass}");
            Assert.Greater(bluePass.b, bluePass.g + 0.15f, $"SimpleLitForwardPass control should switch to blue-dominant output, got {bluePass}");

            // 2. Library headers: Clustering, SSAO, DBuffer, DecalInput, LODCrossFade, RenderingLayers, LightCookie, NormalReconstruction, SixWayLighting, Debugging3D, ObjectMotionVectors
            Color blueLib = RenderQuadWithShader("Hidden/UnboundTests/UrpHlslIncludeLibraryRegression", new Color(0.15f, 0.45f, 0.9f, 1f));
            Assert.IsFalse(IsMagentaErrorPixel(blueLib), $"Library regression shader rendered magenta fallback: {blueLib}");
            Assert.Greater(blueLib.b, 0.25f, $"Library regression shader should render non-black blue-dominant output, got {blueLib}");
            Assert.Greater(blueLib.b, blueLib.r + 0.15f, $"Library regression shader should reflect blue _BaseColor, got {blueLib}");

            // 3. Subsystems headers: ParticlesUnlitForwardPass, ParticlesLitForwardPass, SpeedTree8Passes, WavingGrassPasses, FXAA3_11, StencilDeferred
            Color orangeSub = RenderQuadWithShader("Hidden/UnboundTests/UrpHlslIncludeSubsystemsRegression", new Color(0.9f, 0.45f, 0.1f, 1f));
            Assert.IsFalse(IsMagentaErrorPixel(orangeSub), $"Subsystems regression shader rendered magenta fallback: {orangeSub}");
            Assert.Greater(orangeSub.r, 0.35f, $"ParticlesUnlitForwardPass should render strong red/orange output, got {orangeSub}");
            Assert.Greater(orangeSub.r, orangeSub.b + 0.25f, $"ParticlesUnlitForwardPass should reflect orange _BaseColor, got {orangeSub}");

            yield return null;
        }

        [UnityTest]
        public IEnumerator Gpu3D_EntityLightingCoexistenceAndSubtractDirectMainLightFromLightmap_CompileAndRenderCorrectly()
        {
            const string shaderName = "Hidden/UnboundTests/UrpHlslEntityLightingAndSubtractiveRegression";
            var shader = Shader.Find(shaderName);
            Assert.IsNotNull(shader, $"Shader '{shaderName}' must resolve via Shader.Find.");
            Assert.IsTrue(shader.isSupported, $"Shader '{shaderName}' must compile cleanly when EntityLighting.hlsl and URP Lighting.hlsl are both included and SubtractDirectMainLightFromLightmap is called.");

            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            var asset = Track(UniversalRenderPipelineAsset.Create(rd));
            asset.supportsHDR = false;
            asset.shadowDistance = 50f;
            GraphicsSettings.defaultRenderPipeline = asset;
            QualitySettings.renderPipeline = asset;

            Color prevSubtractive = RenderSettings.subtractiveShadowColor;
            try
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.25f, 0.25f, 0.25f, 1f);
                RenderSettings.subtractiveShadowColor = new Color(0.05f, 0.05f, 0.1f, 1f);

                var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
                rt.Create();

                var camGo = Track(new GameObject("EntityLightingSubTestCam"));
                camGo.transform.position = new Vector3(0f, 0f, -3f);
                camGo.transform.LookAt(Vector3.zero);
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.orthographic = true;
                cam.orthographicSize = 1.0f;
                cam.targetTexture = rt;
                camGo.AddComponent<UniversalAdditionalCameraData>();

                var lightGo = Track(new GameObject("EntityLightingSubTestLight"));
                lightGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = Color.white;
                light.intensity = 1.0f;
                light.shadows = LightShadows.Hard;
                light.shadowStrength = 1.0f;
                lightGo.AddComponent<UniversalAdditionalLightData>();

                var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
                quad.transform.position = Vector3.zero;
                quad.transform.localScale = new Vector3(3f, 3f, 1f);
                var mat = Track(new Material(shader));
                mat.SetColor("_BaseColor", new Color(0.2f, 0.85f, 0.3f, 1f));
                quad.GetComponent<Renderer>().sharedMaterial = mat;

                // Lit control (_ShadowAtten = 1.0): full bakedGI preserved, strong green, non-magenta
                mat.SetFloat("_ShadowAtten", 1.0f);
                cam.Render();
                var litTex = Track(ReadBack(rt));
                Color litColor = litTex.GetPixel(32, 32);
                Assert.IsFalse(IsMagentaErrorPixel(litColor), $"Lit EntityLighting/Subtractive shader rendered magenta fallback: {litColor}");
                Assert.Greater(litColor.g, 0.45f, $"Lit output should preserve bright green bakedGI, got {litColor}");
                Assert.Greater(litColor.g, litColor.r + 0.25f, $"Lit output should reflect green _BaseColor, got {litColor}");

                // Shadowed control (_ShadowAtten = 0.0): SubtractDirectMainLightFromLightmap darkens bakedGI
                mat.SetFloat("_ShadowAtten", 0.0f);
                cam.Render();
                var shadowedTex = Track(ReadBack(rt));
                Color shadowedColor = shadowedTex.GetPixel(32, 32);
                Assert.IsFalse(IsMagentaErrorPixel(shadowedColor), $"Shadowed EntityLighting/Subtractive shader rendered magenta fallback: {shadowedColor}");
                Assert.Less(shadowedColor.g, litColor.g - 0.20f,
                    $"SubtractDirectMainLightFromLightmap should visibly darken shadowed surface compared to lit control (lit={litColor}, shadowed={shadowedColor}).");

                // Subtractive shadow color floor control: strong blue _SubtractiveShadowColor clamps shadowed blue channel upward
                mat.SetColor("_BaseColor", new Color(0.2f, 0.85f, 0.9f, 1f));
                RenderSettings.subtractiveShadowColor = new Color(0.05f, 0.05f, 0.85f, 1f);
                cam.Render();
                var floorTex = Track(ReadBack(rt));
                Color floorColor = floorTex.GetPixel(32, 32);
                Assert.IsFalse(IsMagentaErrorPixel(floorColor), $"Floor-clamped subtractive shader rendered magenta fallback: {floorColor}");
                Assert.Greater(floorColor.b, floorColor.g + 0.25f,
                    $"_SubtractiveShadowColor binding should clamp shadowed blue channel above darkened green (floor={floorColor}).");

                UnityEngine.Object.DestroyImmediate(quad);
                UnityEngine.Object.DestroyImmediate(lightGo);
                UnityEngine.Object.DestroyImmediate(camGo);
            }
            finally
            {
                RenderSettings.subtractiveShadowColor = prevSubtractive;
            }

            yield return null;
        }
    }
}
