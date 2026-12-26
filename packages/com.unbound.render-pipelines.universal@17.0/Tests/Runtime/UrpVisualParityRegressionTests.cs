using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Universal.Tests
{
    public class UrpVisualParityRegressionTests
    {
        private readonly List<Object> m_CreatedObjects = new List<Object>();
        private RenderPipelineAsset m_PrevRP;
        private RenderPipelineAsset m_PrevQualityRP;
        private bool m_PrevFog;
        private FogMode m_PrevFogMode;
        private Color m_PrevFogColor;
        private float m_PrevFogStart;
        private float m_PrevFogEnd;
        private AmbientMode m_PrevAmbientMode;
        private Color m_PrevAmbientLight;

        [SetUp]
        public void SetUp()
        {
            m_PrevRP = GraphicsSettings.defaultRenderPipeline;
            m_PrevQualityRP = QualitySettings.renderPipeline;
            m_PrevFog = RenderSettings.fog;
            m_PrevFogMode = RenderSettings.fogMode;
            m_PrevFogColor = RenderSettings.fogColor;
            m_PrevFogStart = RenderSettings.fogStartDistance;
            m_PrevFogEnd = RenderSettings.fogEndDistance;
            m_PrevAmbientMode = RenderSettings.ambientMode;
            m_PrevAmbientLight = RenderSettings.ambientLight;
        }

        [TearDown]
        public void TearDown()
        {
            GraphicsSettings.defaultRenderPipeline = m_PrevRP;
            QualitySettings.renderPipeline = m_PrevQualityRP;
            RenderSettings.fog = m_PrevFog;
            RenderSettings.fogMode = m_PrevFogMode;
            RenderSettings.fogColor = m_PrevFogColor;
            RenderSettings.fogStartDistance = m_PrevFogStart;
            RenderSettings.fogEndDistance = m_PrevFogEnd;
            RenderSettings.ambientMode = m_PrevAmbientMode;
            RenderSettings.ambientLight = m_PrevAmbientLight;

            for (int i = m_CreatedObjects.Count - 1; i >= 0; i--)
            {
                if (m_CreatedObjects[i] != null)
                    Object.DestroyImmediate(m_CreatedObjects[i]);
            }
            m_CreatedObjects.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            if (obj != null) m_CreatedObjects.Add(obj);
            return obj;
        }

        private static Texture2D ReadBack(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }

        private static Color SampleCenter(Texture2D tex, float u = 0.5f, float v = 0.5f)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt(u * (tex.width - 1)), 0, tex.width - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt(v * (tex.height - 1)), 0, tex.height - 1);
            return tex.GetPixel(x, y);
        }

        private UniversalRenderPipelineAsset CreatePipeline(ScriptableRendererData rendererData, bool hdr = true, bool shadows = true)
        {
            var asset = Track(UniversalRenderPipelineAsset.Create(rendererData));
            asset.supportsHDR = hdr;
            asset.colorGradingMode = hdr ? ColorGradingMode.HighDynamicRange : ColorGradingMode.LowDynamicRange;
            asset.shadowDistance = shadows ? 50f : 0f;
            asset.mainLightShadowmapResolution = 1024;
            asset.shadowCascadeCount = 1;
            GraphicsSettings.defaultRenderPipeline = asset;
            QualitySettings.renderPipeline = asset;
            return asset;
        }

        [UnityTest]
        public IEnumerator Gpu2D_BlendModes_MultiplyPreservesAlbedo_AdditiveAndSubtractiveModulate()
        {
            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            var styles = r2d.lightBlendStyles;
            Assert.IsNotNull(styles);
            Assert.GreaterOrEqual(styles.Length, 3);
            // Verify serialized BlendMode enum order: Additive=0, Multiply=1, Subtractive=2
            Assert.AreEqual(0, (int)Light2DBlendStyle.BlendMode.Additive);
            Assert.AreEqual(1, (int)Light2DBlendStyle.BlendMode.Multiply);
            Assert.AreEqual(2, (int)Light2DBlendStyle.BlendMode.Subtractive);
            styles[0] = new Light2DBlendStyle { name = "Multiply", blendMode = Light2DBlendStyle.BlendMode.Multiply };
            styles[1] = new Light2DBlendStyle { name = "Additive", blendMode = Light2DBlendStyle.BlendMode.Additive };
            styles[2] = new Light2DBlendStyle { name = "Subtractive", blendMode = Light2DBlendStyle.BlendMode.Subtractive };

            CreatePipeline(r2d, hdr: false, shadows: false);

            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("Cam2D"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            // Split red (left) / green (right) sprite texture
            var spriteTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point });
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    spriteTex.SetPixel(x, y, x < 2 ? new Color(0.9f, 0.1f, 0.1f, 1f) : new Color(0.1f, 0.9f, 0.1f, 1f));
            spriteTex.Apply();

            var sprite = Track(Sprite.Create(spriteTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 1f));
            var sprGo = Track(new GameObject("SplitSprite"));
            var sr = sprGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            var mat = Track(new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")));
            sr.sharedMaterial = mat;

            // 1. Multiply Global Light2D (white intensity 1) -> must preserve red on left and green on right
            var mulGo = Track(new GameObject("MulLight"));
            var mulLight = mulGo.AddComponent<Light2D>();
            mulLight.lightType = Light2D.LightType.Global;
            mulLight.blendStyleIndex = 0;
            mulLight.color = Color.white;
            mulLight.intensity = 1f;

            yield return null;
            cam.Render();
            var texMul = Track(ReadBack(rt));
            Color leftMul = SampleCenter(texMul, 0.25f, 0.5f);
            Color rightMul = SampleCenter(texMul, 0.75f, 0.5f);
            Assert.Greater(leftMul.r, 0.5f, $"Multiply left red channel should preserve sprite red albedo, got {leftMul}");
            Assert.Less(leftMul.g, 0.35f, $"Multiply left green channel should stay low (not flat fog), got {leftMul}");
            Assert.Greater(rightMul.g, 0.5f, $"Multiply right green channel should preserve sprite green albedo, got {rightMul}");
            Assert.Less(rightMul.r, 0.35f, $"Multiply right red channel should stay low, got {rightMul}");

            // 2. Add Additive blue light (style 1) -> blue channel must increase measurably
            var addGo = Track(new GameObject("AddLight"));
            var addLight = addGo.AddComponent<Light2D>();
            addLight.lightType = Light2D.LightType.Global;
            addLight.blendStyleIndex = 1;
            addLight.color = new Color(0f, 0f, 0.6f, 1f);
            addLight.intensity = 1f;

            cam.Render();
            var texAdd = Track(ReadBack(rt));
            Color leftAdd = SampleCenter(texAdd, 0.25f, 0.5f);
            Assert.Greater(leftAdd.b, leftMul.b + 0.25f, $"Additive blue light should raise blue channel ({leftMul.b} -> {leftAdd.b})");

            // 3. Replace Additive with Subtractive red light (style 2) -> red channel must drop measurably
            addLight.enabled = false;
            var subGo = Track(new GameObject("SubLight"));
            var subLight = subGo.AddComponent<Light2D>();
            subLight.lightType = Light2D.LightType.Global;
            subLight.blendStyleIndex = 2;
            subLight.color = new Color(0.5f, 0f, 0f, 1f);
            subLight.intensity = 1f;

            cam.Render();
            var texSub = Track(ReadBack(rt));
            Color leftSub = SampleCenter(texSub, 0.25f, 0.5f);
            Assert.Less(leftSub.r, leftMul.r - 0.15f, $"Subtractive red light should reduce red channel ({leftMul.r} -> {leftSub.r})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_TerrainLit_RendersTexturedSplatLayersNotFlatWhite()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            CreatePipeline(rd, hdr: false, shadows: false);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.4f, 0.4f, 0.4f, 1f);

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("TerrainCam"));
            camGo.transform.position = new Vector3(0f, 0f, -2.5f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var sunGo = Track(new GameObject("Sun"));
            sunGo.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;

            // Control map: left = Splat0 (R=1), right = Splat1 (G=1)
            var ctrlTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point });
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    ctrlTex.SetPixel(x, y, x < 2 ? new Color(1, 0, 0, 0) : new Color(0, 1, 0, 0));
            ctrlTex.Apply();

            var splat0 = Track(new Texture2D(2, 2, TextureFormat.RGBA32, false));
            var splat1 = Track(new Texture2D(2, 2, TextureFormat.RGBA32, false));
            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 2; x++)
                {
                    splat0.SetPixel(x, y, new Color(0.1f, 0.85f, 0.1f, 1f));
                    splat1.SetPixel(x, y, new Color(0.85f, 0.2f, 0.1f, 1f));
                }
            splat0.Apply();
            splat1.Apply();

            var terrainMat = Track(new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")));
            terrainMat.SetTexture("_Control", ctrlTex);
            terrainMat.SetTexture("_Splat0", splat0);
            terrainMat.SetTexture("_Splat1", splat1);
            terrainMat.SetTextureScale("_Splat0", Vector2.one);
            terrainMat.SetTextureScale("_Splat1", Vector2.one);

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(4f, 4f, 1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = terrainMat;

            yield return null;
            cam.Render();
            var tex = Track(ReadBack(rt));
            Color left = SampleCenter(tex, 0.25f, 0.5f);
            Color right = SampleCenter(tex, 0.75f, 0.5f);

            Assert.Greater(left.g, left.r + 0.25f, $"Terrain left half should render green Splat0, got {left}");
            Assert.Greater(right.r, right.g + 0.25f, $"Terrain right half should render red-brown Splat1, got {right}");
        }

        [UnityTest]
        public IEnumerator Gpu3D_Lit_AmbientGI_DirectionalShadow_PointLight_And_Fog()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            CreatePipeline(rd, hdr: false, shadows: true);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.3f, 0.35f, 1f);
            RenderSettings.fog = false;

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("LitCam"));
            camGo.transform.position = new Vector3(0f, 3f, -6f);
            camGo.transform.LookAt(Vector3.zero);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var sunGo = Track(new GameObject("Sun"));
            sunGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.55f;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 1f;

            var litMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            litMat.SetColor("_BaseColor", new Color(0.55f, 0.55f, 0.55f, 1f));
            litMat.SetFloat("_Smoothness", 0.1f);

            var floor = Track(GameObject.CreatePrimitive(PrimitiveType.Plane));
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(2f, 1f, 2f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = litMat;

            var blocker = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            blocker.transform.position = new Vector3(0f, 3.0f, 0f);
            blocker.transform.localScale = new Vector3(1.5f, 0.4f, 1.5f);
            blocker.GetComponent<MeshRenderer>().sharedMaterial = litMat;

            yield return null;
            cam.Render();
            var baseTex = Track(ReadBack(rt));
            // Sample directly under blocker (center) vs sunlit side on floor
            Color shadowed = SampleCenter(baseTex, 0.5f, 0.5f);
            Color sunlit = SampleCenter(baseTex, 0.15f, 0.5f);
            Assert.Greater(shadowed.r + shadowed.g + shadowed.b, 0.08f, $"Shadowed surface must retain non-black ambient GI, got {shadowed}");
            Assert.Greater(sunlit.r, shadowed.r + 0.05f, $"Sunlit floor ({sunlit}) should be brighter than shadowed region ({shadowed})");

            // Add red point light near right side -> right side red channel should rise
            var ptGo = Track(new GameObject("PointLight"));
            ptGo.transform.position = new Vector3(2.5f, 1.0f, 0f);
            var pt = ptGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Color.red;
            pt.intensity = 8f;
            pt.range = 6f;

            cam.Render();
            var ptTex = Track(ReadBack(rt));
            Color rightBefore = SampleCenter(baseTex, 0.85f, 0.45f);
            Color rightAfter = SampleCenter(ptTex, 0.85f, 0.45f);
            Assert.Greater(rightAfter.r, rightBefore.r + 0.1f, $"Point light should brighten red channel ({rightBefore} -> {rightAfter})");

            // Enable heavy blue linear fog -> floor pixels should shift strongly toward blue fogColor
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.1f, 0.2f, 0.9f, 1f);
            RenderSettings.fogStartDistance = 0.5f;
            RenderSettings.fogEndDistance = 4.0f;

            cam.Render();
            var fogTex = Track(ReadBack(rt));
            Color fogged = SampleCenter(fogTex, 0.15f, 0.45f);
            Assert.Greater(fogged.b, fogged.r + 0.2f, $"Linear fog should tint distant floor blue, got {fogged}");
        }

        [UnityTest]
        public IEnumerator Gpu3D_DeferredMode_RendersDirectionalAndPointLighting()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Deferred;
            CreatePipeline(rd, hdr: false, shadows: true);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.2f, 0.2f, 0.25f, 1f);
            RenderSettings.fog = false;

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("DefCam"));
            camGo.transform.position = new Vector3(0f, 0f, -4f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.1f, 1f);
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var sunGo = Track(new GameObject("Sun"));
            sunGo.transform.rotation = Quaternion.Euler(20f, 10f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.4f;

            var litMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            litMat.SetColor("_BaseColor", new Color(0.5f, 0.5f, 0.5f, 1f));

            var sphere = Track(GameObject.CreatePrimitive(PrimitiveType.Sphere));
            sphere.transform.position = Vector3.zero;
            sphere.transform.localScale = Vector3.one * 2f;
            sphere.GetComponent<MeshRenderer>().sharedMaterial = litMat;

            yield return null;
            cam.Render();
            var texBase = Track(ReadBack(rt));
            Color centerBase = SampleCenter(texBase, 0.5f, 0.5f);
            Assert.Greater(centerBase.r, 0.15f, $"Deferred sphere center should be lit, got {centerBase}");

            // Add green point light in front of sphere -> green channel must increase
            var ptGo = Track(new GameObject("DefPt"));
            ptGo.transform.position = new Vector3(0f, 0f, -2f);
            var pt = ptGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Color.green;
            pt.intensity = 6f;
            pt.range = 6f;

            cam.Render();
            var texPt = Track(ReadBack(rt));
            Color centerPt = SampleCenter(texPt, 0.5f, 0.5f);
            Assert.Greater(centerPt.g, centerBase.g + 0.15f, $"Deferred point light should raise green channel ({centerBase} -> {centerPt})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_PostProcessing_BloomAndACES_ProduceMeasurableVisualEffect()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            CreatePipeline(rd, hdr: true, shadows: false);
            RenderSettings.fog = false;

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("PostCam"));
            camGo.transform.position = new Vector3(0f, 0f, -5f);
            var cam = camGo.AddComponent<Camera>();
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            var uacd = camGo.AddComponent<UniversalAdditionalCameraData>();
            uacd.renderPostProcessing = false;

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            var mat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            mat.SetColor("_BaseColor", new Color(4f, 1.5f, 0.2f, 1f)); // HDR bright orange
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var volGo = Track(new GameObject("GlobalVol"));
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = Track(ScriptableObject.CreateInstance<VolumeProfile>());
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.8f);
            bloom.intensity.Override(2.0f);
            bloom.scatter.Override(0.7f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            vol.sharedProfile = profile;

            yield return null;
            cam.Render();
            var texOff = Track(ReadBack(rt));
            Color haloOff = SampleCenter(texOff, 0.72f, 0.5f);

            uacd.renderPostProcessing = true;
            cam.Render();
            var texOn = Track(ReadBack(rt));
            Color haloOn = SampleCenter(texOn, 0.72f, 0.5f);

            Assert.Greater(haloOn.r, haloOff.r + 0.03f, $"Bloom + ACES should produce measurable halo around HDR quad ({haloOff} -> {haloOn})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_Deferred_DarkMetalMatchesForward_And_TransparentOverlayComposites()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Deferred;
            CreatePipeline(rd, hdr: false, shadows: false);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.fog = false;

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("DefMetalCam"));
            camGo.transform.position = new Vector3(0f, 0f, -4f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var sunGo = Track(new GameObject("Sun"));
            sunGo.transform.rotation = Quaternion.Euler(45f, 45f, 0f); // off-specular angle
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.5f;

            // Rough pure metal (metallic=1, smoothness=0.05, albedo=0.2) -> diffuse must be 0 in Deferred!
            var metalMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            metalMat.SetColor("_BaseColor", new Color(0.2f, 0.2f, 0.2f, 1f));
            metalMat.SetFloat("_Metallic", 1.0f);
            metalMat.SetFloat("_Smoothness", 0.05f);

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(4f, 4f, 1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = metalMat;

            yield return null;
            cam.Render();
            var defTex = Track(ReadBack(rt));
            Color defCenter = SampleCenter(defTex, 0.5f, 0.5f);

            // Switch to Forward and verify Deferred dark metal matches Forward (no spurious diffuse!)
            rd.renderingMode = RenderingMode.Forward;
            rd.SetDirty();
            cam.Render();
            var fwdTex = Track(ReadBack(rt));
            Color fwdCenter = SampleCenter(fwdTex, 0.5f, 0.5f);
            Assert.Less(Mathf.Abs(defCenter.r - fwdCenter.r), 0.12f,
                $"Deferred rough dark metal ({defCenter}) must match Forward ({fwdCenter}) without spurious diffuse");

            // Switch back to Deferred and place a blue transparent Unlit quad in front to verify RT/camera restore
            rd.renderingMode = RenderingMode.Deferred;
            rd.SetDirty();
            var transMat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            transMat.SetColor("_BaseColor", new Color(0.1f, 0.2f, 0.9f, 0.7f));
            transMat.SetFloat("_Surface", 1f);
            transMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            transMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            transMat.SetFloat("_ZWrite", 0f);
            transMat.renderQueue = (int)RenderQueue.Transparent;
            var transQuad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            transQuad.transform.position = new Vector3(0f, 0f, -1f);
            transQuad.transform.localScale = new Vector3(2f, 2f, 1f);
            transQuad.GetComponent<MeshRenderer>().sharedMaterial = transMat;

            cam.Render();
            var compTex = Track(ReadBack(rt));
            Color compCenter = SampleCenter(compTex, 0.5f, 0.5f);
            Assert.Greater(compCenter.b, defCenter.b + 0.35f,
                $"Transparent quad must composite cleanly on top of Deferred scene ({defCenter} -> {compCenter})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_SSAO_Feature_ExecutesAndDarkensOccludedCorner()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            var ssao = Track(ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>());
            ssao.Create();
            ssao.settings.Intensity = 2.5f;
            ssao.settings.Radius = 1.0f;
            ssao.settings.Falloff = 50f;
            ssao.settings.DirectLightingStrength = 0.5f;
            rd.rendererFeatures.Add(ssao);
            rd.SetDirty();

            CreatePipeline(rd, hdr: false, shadows: false);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.6f, 0.6f, 0.6f, 1f);
            RenderSettings.fog = false;

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("SsaoCam"));
            camGo.transform.position = new Vector3(0f, 0f, -4f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var mat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            mat.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.8f, 1f));

            var wall = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            wall.transform.position = new Vector3(0f, 0f, 0f);
            wall.transform.localScale = new Vector3(6f, 6f, 1f);
            wall.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var occluder = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            occluder.transform.position = new Vector3(-0.7f, 0f, -0.4f);
            occluder.transform.localScale = new Vector3(1.0f, 2.0f, 0.8f);
            occluder.GetComponent<MeshRenderer>().sharedMaterial = mat;

            ssao.SetActive(false);
            yield return null;
            cam.Render();
            var texOff = Track(ReadBack(rt));
            Color nearOff = SampleCenter(texOff, 0.46f, 0.5f);

            ssao.SetActive(true);
            cam.Render();
            var texOn = Track(ReadBack(rt));
            Color nearOn = SampleCenter(texOn, 0.46f, 0.5f);

            Assert.Less(nearOn.r, nearOff.r - 0.01f,
                $"SSAO should darken wall adjacent to occluder ({nearOff} -> {nearOn})");
        }

        [Test]
        public void GlobalSettings_SettingsList_OverridesWithoutWarnings()
        {
            var gsType = typeof(UniversalRenderPipeline).Assembly.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineGlobalSettings");
            Assert.IsNotNull(gsType);
            var gs = Track(ScriptableObject.CreateInstance(gsType) as RenderPipelineGlobalSettings);
            Assert.IsNotNull(gs);

            var prop = typeof(RenderPipelineGlobalSettings).GetProperty("settingsList", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(prop);
            var list = prop.GetValue(gs) as List<IRenderPipelineGraphicsSettings>;
            Assert.IsNotNull(list, "UniversalRenderPipelineGlobalSettings.settingsList must return a non-null list without warning");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Gpu3D_TerrainInstanced_HeightmapIsFlatXZAndTextured_NotVerticalWalls()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            CreatePipeline(rd, hdr: false, shadows: false);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.5f, 1f);
            RenderSettings.fog = false;

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var sunGo = Track(new GameObject("TerrainSun"));
            sunGo.transform.rotation = Quaternion.Euler(65f, 20f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.0f;

            // Create real TerrainData (33x33, size 32x8x32): foreground flat at 0.25 (y=2.0m), back ridge elevated at 0.75 (y=6.0m)
            var tData = Track(new TerrainData { heightmapResolution = 33, size = new Vector3(32f, 8f, 32f) });
            var heights = new float[33, 33];
            for (int z = 0; z < 33; z++)
                for (int x = 0; x < 33; x++)
                    heights[z, x] = z >= 22 ? 0.75f : 0.25f;
            tData.SetHeights(0, 0, heights);

            var grassTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false));
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    grassTex.SetPixel(x, y, new Color(0.15f, 0.85f, 0.2f, 1f));
            grassTex.Apply();

            var layer = Track(new TerrainLayer { diffuseTexture = grassTex, tileSize = new Vector2(8f, 8f) });
            tData.terrainLayers = new[] { layer };

            var terrainMat = Track(new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")));
            var terrainGo = Track(new GameObject("InstancedTerrain"));
            terrainGo.SetActive(false);
            var terrain = terrainGo.AddComponent<Terrain>();
            terrain.allowAutoConnect = false;
            terrain.terrainData = tData;
            terrain.materialTemplate = terrainMat;
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 1f;
            terrainGo.SetActive(true);

            // Camera 1: top-down looking straight at the XZ terrain plane from (16, 12, 16)
            var camGo = Track(new GameObject("TopDownTerrainCam"));
            camGo.transform.SetPositionAndRotation(new Vector3(16f, 12f, 16f), Quaternion.Euler(90f, 0f, 0f));
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.1f, 0.85f, 1f); // distinct blue sky
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            yield return null;
            cam.Render();
            var topTex = Track(ReadBack(rt));
            Color topCenter = SampleCenter(topTex, 0.5f, 0.5f);
            Color topCorner = SampleCenter(topTex, 0.25f, 0.25f);
            Assert.Greater(topCenter.g, topCenter.b + 0.15f,
                $"Top-down instanced Terrain/Lit center must show green XZ terrain, not blue sky ({topCenter})");
            Assert.Greater(topCorner.g, topCorner.b + 0.15f,
                $"Top-down instanced Terrain/Lit off-center must cover XZ plane ({topCorner})");

            // Camera 2: horizontal view at y=6.8 looking level across terrain (foreground y=2.0, back ridge y=6.0 -> top sky blue, mid-horizon shows elevated ridge!)
            camGo.transform.SetPositionAndRotation(new Vector3(16f, 6.8f, -4f), Quaternion.Euler(10f, 0f, 0f));
            cam.Render();
            var sideTex = Track(ReadBack(rt));
            Color upperSky = SampleCenter(sideTex, 0.5f, 0.88f);
            Color ridgeBand = SampleCenter(sideTex, 0.5f, 0.52f);
            Color lowerGround = SampleCenter(sideTex, 0.5f, 0.15f);
            Assert.Greater(upperSky.b, upperSky.g + 0.2f,
                $"Upper sky above instanced terrain must stay blue sky (no vertical XY wall spikes!), got {upperSky}");
            Assert.Greater(ridgeBand.g, ridgeBand.b + 0.1f,
                $"Elevated z>=22 heightmap ridge (y=6.0m) must rise into mid-frame (verifies UnpackTerrainHeightmap > 0), got {ridgeBand}");
            Assert.Greater(lowerGround.g, lowerGround.b + 0.1f,
                $"Lower half in horizontal view must show green instanced terrain, got {lowerGround}");
        }

        [UnityTest]
        public IEnumerator Gpu2D_Light2D_ShadowUnshadow_PreservesCasterAndGlobalLight_AndFreeformFalloff()
        {
            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            r2d.lightBlendStyles[0] = new Light2DBlendStyle { name = "Multiply", blendMode = Light2DBlendStyle.BlendMode.Multiply };
            CreatePipeline(r2d, hdr: false, shadows: false);

            var rt = Track(new RenderTexture(96, 96, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("Cam2DShadow"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var whiteTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point });
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    whiteTex.SetPixel(x, y, Color.white);
            whiteTex.Apply();
            var whiteSprite = Track(Sprite.Create(whiteTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f));
            var litSpriteMat = Track(new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")));

            // Full-frame white backdrop sprite
            var bgGo = Track(new GameObject("Backdrop"));
            bgGo.transform.position = new Vector3(0f, 0f, 1f);
            bgGo.transform.localScale = new Vector3(12f, 12f, 1f);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = whiteSprite;
            bgSr.sharedMaterial = litSpriteMat;

            // Blue Global Light2D (must NOT be darkened by point light's shadow wedge!)
            var globalGo = Track(new GameObject("GlobalBlue"));
            var globalLight = globalGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.blendStyleIndex = 0;
            globalLight.color = new Color(0f, 0f, 0.45f, 1f);
            globalLight.intensity = 1f;

            // Bright green Point Light2D at (-2.2, 0) casting shadows to the right
            var ptGo = Track(new GameObject("GreenPoint"));
            ptGo.transform.position = new Vector3(-2.2f, 0f, 0f);
            var ptLight = ptGo.AddComponent<Light2D>();
            ptLight.lightType = Light2D.LightType.Point;
            ptLight.blendStyleIndex = 0;
            ptLight.color = new Color(0f, 1f, 0f, 1f);
            ptLight.intensity = 1.2f;
            ptLight.pointLightInnerRadius = 0.5f;
            ptLight.pointLightOuterRadius = 7.5f;
            ptLight.falloffIntensity = 0.4f;
            ptLight.shadowsEnabled = true;
            ptLight.shadowIntensity = 1.0f;

            // Non-self-shadowing ShadowCaster2D sprite at (0, 0)
            var casterGo = Track(new GameObject("Caster"));
            casterGo.transform.position = Vector3.zero;
            casterGo.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            var casterSr = casterGo.AddComponent<SpriteRenderer>();
            casterSr.sprite = whiteSprite;
            casterSr.sharedMaterial = litSpriteMat;
            var caster = casterGo.AddComponent<ShadowCaster2D>();
            caster.castsShadows = true;
            caster.selfShadows = false;
            caster.useRendererSilhouette = true;
            var pathField = typeof(ShadowCaster2D).GetField("m_ShapePath", BindingFlags.Instance | BindingFlags.NonPublic);
            pathField?.SetValue(caster, new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
            });

            yield return null;
            cam.Render();
            var texShadow = Track(ReadBack(rt));
            Color litLeft = SampleCenter(texShadow, 0.25f, 0.5f);      // x = -2.0 (unshadowed, near light)
            Color onCaster = SampleCenter(texShadow, 0.5f, 0.5f);      // x =  0.0 (on caster -> unshadowed by Shadow2DUnshadow!)
            Color behindCaster = SampleCenter(texShadow, 0.78f, 0.5f); // x = +2.2 (inside projected shadow wedge)

            Assert.Greater(litLeft.g, behindCaster.g + 0.25f,
                $"Projected 2D shadow must block point light behind caster (lit={litLeft}, behind={behindCaster})");
            Assert.Greater(onCaster.g, behindCaster.g + 0.15f,
                $"Non-self-shadowing ShadowCaster2D must stay unshadowed on its own silhouette (caster={onCaster}, behind={behindCaster})");
            Assert.Less(Mathf.Abs(behindCaster.b - litLeft.b), 0.12f,
                $"Point light shadow wedge must NOT darken Global Light2D blue channel (lit={litLeft}, behind={behindCaster})");

            // Control 1: Geometry unshadow path (useRendererSilhouette = false) also keeps caster unshadowed
            caster.useRendererSilhouette = false;
            cam.Render();
            var texGeoUnshadow = Track(ReadBack(rt));
            Color onCasterGeo = SampleCenter(texGeoUnshadow, 0.5f, 0.5f);
            Assert.Greater(onCasterGeo.g, behindCaster.g + 0.15f,
                $"Geometry unshadow (useRendererSilhouette=false) must preserve caster brightness (caster={onCasterGeo}, behind={behindCaster})");

            // Control 2: Enabling selfShadows = true must measurably darken the caster itself
            caster.selfShadows = true;
            cam.Render();
            var texSelfShadow = Track(ReadBack(rt));
            Color onCasterSelfShadow = SampleCenter(texSelfShadow, 0.5f, 0.5f);
            Assert.Less(onCasterSelfShadow.g, onCaster.g - 0.15f,
                $"Enabling selfShadows=true must darken caster silhouette (unshadowed={onCaster}, selfShadowed={onCasterSelfShadow})");

            // Freeform Light2D polygon falloff + single-winding intensity check (no 2x over-blending!)
            ptLight.enabled = false;
            casterGo.SetActive(false);
            var ffGo = Track(new GameObject("RedFreeform"));
            ffGo.transform.position = Vector3.zero;
            var ffLight = ffGo.AddComponent<Light2D>();
            ffLight.lightType = Light2D.LightType.Freeform;
            ffLight.blendStyleIndex = 0;
            ffLight.color = new Color(1f, 0f, 0f, 1f);
            ffLight.intensity = 0.45f;
            ffLight.shapeLightFalloffSize = 1.0f;
            ffLight.falloffIntensity = 0.5f;
            ffLight.SetShapePath(new[]
            {
                new Vector3(-1f, -1f, 0f),
                new Vector3( 1f, -1f, 0f),
                new Vector3( 1f,  1f, 0f),
                new Vector3(-1f,  1f, 0f),
            });

            cam.Render();
            var texFf = Track(ReadBack(rt));
            Color ffCenter = SampleCenter(texFf, 0.5f, 0.5f);
            Color ffOutside = SampleCenter(texFf, 0.92f, 0.5f);
            Assert.Greater(ffCenter.r, ffOutside.r + 0.25f,
                $"Freeform Light2D interior ({ffCenter}) must be lit while outside falloff ({ffOutside}) stays dark");
            Assert.Less(ffCenter.r, 0.78f,
                $"Freeform Light2D at intensity 0.45 must NOT double-blend to 2x intensity ({ffCenter})");

            // Control 3: OverlapOperation.AlphaBlend must not double-attenuate (atten^2) at mid-falloff
            ffLight.overlapOperation = Light2D.OverlapOperation.AlphaBlend;
            ffLight.intensity = 0.8f;
            cam.Render();
            var texAlphaBlend = Track(ReadBack(rt));
            Color abCenter = SampleCenter(texAlphaBlend, 0.5f, 0.5f);
            Assert.Greater(abCenter.r, 0.55f,
                $"OverlapOperation.AlphaBlend core intensity must stay accurate without double premultiplication ({abCenter})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_StencilDeferred_DirectionalPointSpotLightsAndShadows()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Deferred;
            var asset = CreatePipeline(rd, hdr: false, shadows: true);
            // Enable additional light shadows + soft shadows via serialized backing fields
            var addShadowField = typeof(UniversalRenderPipelineAsset).GetField("m_AdditionalLightShadowsSupported", BindingFlags.Instance | BindingFlags.NonPublic);
            addShadowField?.SetValue(asset, true);
            var softShadowField = typeof(UniversalRenderPipelineAsset).GetField("m_SoftShadowsSupported", BindingFlags.Instance | BindingFlags.NonPublic);
            softShadowField?.SetValue(asset, true);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.08f, 0.08f, 0.08f, 1f);
            RenderSettings.fog = false;

            var rt = Track(new RenderTexture(96, 96, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("DefLightsCam"));
            camGo.transform.position = new Vector3(0f, 5f, -7f);
            camGo.transform.LookAt(Vector3.zero);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var litMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            litMat.SetColor("_BaseColor", new Color(0.75f, 0.75f, 0.75f, 1f));
            litMat.SetFloat("_Smoothness", 0.1f);

            var floor = Track(GameObject.CreatePrimitive(PrimitiveType.Plane));
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(2.5f, 1f, 2.5f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = litMat;

            // Directional light (white) + shadow blocker over center
            var sunGo = Track(new GameObject("DefSun"));
            sunGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.6f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1.0f;

            var blocker = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            blocker.transform.position = new Vector3(0f, 3.2f, 0f);
            blocker.transform.localScale = new Vector3(1.6f, 0.4f, 1.6f);
            blocker.GetComponent<MeshRenderer>().sharedMaterial = litMat;

            // Red Point light on the left with realtime shadows enabled
            var ptGo = Track(new GameObject("DefRedPoint"));
            ptGo.transform.position = new Vector3(-3.0f, 2.5f, 0f);
            var pt = ptGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Color.red;
            pt.intensity = 14f;
            pt.range = 8f;
            pt.shadows = LightShadows.Hard;
            pt.shadowStrength = 1.0f;

            // Blue Spot light on the right casting shadow
            var spotGo = Track(new GameObject("DefBlueSpot"));
            spotGo.transform.SetPositionAndRotation(new Vector3(3.0f, 3.0f, 0f), Quaternion.Euler(90f, 0f, 0f));
            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = Color.blue;
            spot.intensity = 14f;
            spot.range = 8f;
            spot.spotAngle = 60f;
            spot.shadows = LightShadows.Hard;
            spot.shadowStrength = 1.0f;

            yield return null;
            // Control 1: render WITHOUT directional blocker first to get true unshadowed center baseline
            blocker.SetActive(false);
            cam.Render();
            var texNoBlocker = Track(ReadBack(rt));
            Color centerUnshadowed = SampleCenter(texNoBlocker, 0.5f, 0.5f);

            // Enable directional blocker -> center green channel (pure directional + ambient) must drop at the exact same pixel
            blocker.SetActive(true);
            cam.Render();
            var tex = Track(ReadBack(rt));
            Color leftPoint = SampleCenter(tex, 0.2f, 0.5f);
            Color centerShadow = SampleCenter(tex, 0.5f, 0.5f);
            Color rightSpot = SampleCenter(tex, 0.8f, 0.5f);

            Assert.Greater(leftPoint.r, leftPoint.b + 0.15f,
                $"Deferred red Point light must illuminate left floor ({leftPoint})");
            Assert.Greater(rightSpot.b, rightSpot.r + 0.15f,
                $"Deferred blue Spot light must illuminate right floor ({rightSpot})");
            Assert.Less(centerShadow.g, centerUnshadowed.g - 0.15f,
                $"Deferred directional shadow under blocker must darken center vs unshadowed control ({centerUnshadowed} -> {centerShadow})");

            // Control 2: Place a spot-shadow blocker directly under the blue Spot light and compare the EXACT same pixel (0.8, 0.5)
            var spotBlocker = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            spotBlocker.transform.position = new Vector3(3.0f, 1.5f, 0f);
            spotBlocker.transform.localScale = new Vector3(0.9f, 0.25f, 0.9f);
            spotBlocker.GetComponent<MeshRenderer>().sharedMaterial = litMat;

            // Control 3: Single-sided Quad facing UP toward the red Point light (tests SetInvertCulling(true) on point shadow cubemap!)
            var ptBlocker = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            ptBlocker.transform.SetPositionAndRotation(new Vector3(-3.0f, 1.2f, 0f), Quaternion.Euler(90f, 0f, 0f));
            ptBlocker.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
            ptBlocker.GetComponent<MeshRenderer>().sharedMaterial = litMat;

            cam.Render();
            var texAddShadows = Track(ReadBack(rt));
            Color rightShadowed = SampleCenter(texAddShadows, 0.8f, 0.5f);
            Color leftShadowed = SampleCenter(texAddShadows, 0.2f, 0.5f);
            Assert.Less(rightShadowed.b, rightSpot.b - 0.15f,
                $"Additional Spot light shadow must darken Deferred floor at exact same UV (0.8, 0.5) ({rightSpot} -> {rightShadowed})");
            Assert.Less(leftShadowed.r, leftPoint.r - 0.15f,
                $"Additional Point light shadow from single-sided quad must darken floor (verifies SetInvertCulling) ({leftPoint} -> {leftShadowed})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_UberPost_LutBuilderHdr_ACESAndBloomHQ_GradesHDRWithoutChannelFlip()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            CreatePipeline(rd, hdr: true, shadows: false);
            RenderSettings.fog = false;

            var rt = Track(new RenderTexture(96, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("HdrLutCam"));
            camGo.transform.position = new Vector3(0f, 0f, -5f);
            var cam = camGo.AddComponent<Camera>();
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            var uacd = camGo.AddComponent<UniversalAdditionalCameraData>();
            uacd.renderPostProcessing = true;

            // Left quad: pure green (0, 0.9, 0) to verify LutBuilderHdr -> UberPost has zero Y-flip / channel swap on Vulkan
            var greenQuad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            greenQuad.transform.position = new Vector3(-2.2f, 0f, 0f);
            greenQuad.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            var greenMat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            greenMat.SetColor("_BaseColor", new Color(0.0f, 0.9f, 0.0f, 1f));
            greenQuad.GetComponent<MeshRenderer>().sharedMaterial = greenMat;

            // Center quad: zero-red blue-cyan (0.0, 0.4, 0.6) to catch LutBuilderHdr blue-slice boundary red wraparound seams
            var blueQuad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            blueQuad.transform.position = new Vector3(-0.2f, 0f, 0f);
            blueQuad.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            var blueMat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            blueMat.SetColor("_BaseColor", new Color(0.0f, 0.4f, 0.6f, 1f));
            blueQuad.GetComponent<MeshRenderer>().sharedMaterial = blueMat;

            // Right quad: bright HDR warm highlight (6.0, 2.0, 0.3) to test ACES highlight rolloff & HQ Bloom halo
            var hdrQuad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            hdrQuad.transform.position = new Vector3(1.8f, 0f, 0f);
            hdrQuad.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            var hdrMat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            hdrMat.SetColor("_BaseColor", new Color(6.0f, 2.0f, 0.3f, 1f));
            hdrQuad.GetComponent<MeshRenderer>().sharedMaterial = hdrMat;

            var volGo = Track(new GameObject("HdrPostVol"));
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = Track(ScriptableObject.CreateInstance<VolumeProfile>());
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(1.5f);
            bloom.scatter.Override(0.7f);
            bloom.highQualityFiltering.Override(true);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            vol.sharedProfile = profile;

            yield return null;
            // Render with PostProcessing OFF first
            uacd.renderPostProcessing = false;
            cam.Render();
            var texOff = Track(ReadBack(rt));
            Color haloOff = SampleCenter(texOff, 0.88f, 0.5f);

            // Render with _HDR_GRADING + _TONEMAP_ACES + _BLOOM_HQ active
            uacd.renderPostProcessing = true;
            cam.Render();
            var texAces = Track(ReadBack(rt));
            Color greenAces = SampleCenter(texAces, 0.22f, 0.5f);
            Color hdrCenterAces = SampleCenter(texAces, 0.72f, 0.5f);
            Color haloAces = SampleCenter(texAces, 0.88f, 0.5f);

            Assert.Greater(greenAces.g, greenAces.r + 0.35f,
                $"LutBuilderHdr + UberPost must preserve pure green without channel/Y-flip ({greenAces})");
            Assert.Greater(greenAces.g, greenAces.b + 0.35f,
                $"LutBuilderHdr + UberPost green quad must have low blue ({greenAces})");
            Assert.Greater(haloAces.r, haloOff.r + 0.03f,
                $"_BLOOM_HQ + _HDR_GRADING + _TONEMAP_ACES must produce measurable bloom halo ({haloOff} -> {haloAces})");
            // ACES maps HDR (6.0, 2.0, 0.3) -> soft rolled-off highlight (not clipped black or raw ungraded)
            Assert.Greater(hdrCenterAces.r, 0.7f, $"ACES highlight center should stay bright ({hdrCenterAces})");
            Assert.Greater(hdrCenterAces.g, 0.45f, $"ACES warm highlight green should stay visible ({hdrCenterAces})");

            // Isolate LutBuilderHdr + ACES (bloom off so HDR red quad halo cannot contaminate blueQuad)
            bloom.active = false;
            cam.Render();
            var texAcesNoBloom = Track(ReadBack(rt));
            Color blueAcesNoBloom = SampleCenter(texAcesNoBloom, 0.48f, 0.5f);
            Color greenAcesNoBloom = SampleCenter(texAcesNoBloom, 0.22f, 0.5f);
            Assert.Less(blueAcesNoBloom.r, 0.05f,
                $"LutBuilderHdr blue-slice boundary must not leak red seams into zero-red blue quad ({blueAcesNoBloom})");
            Assert.Greater(blueAcesNoBloom.b, blueAcesNoBloom.r + 0.4f,
                $"LutBuilderHdr blue quad must preserve blue channel ({blueAcesNoBloom})");

            // Control: switch Tonemapping to None and verify ACES actually changed the graded mid-channel value
            tone.mode.Override(TonemappingMode.None);
            cam.Render();
            var texNone = Track(ReadBack(rt));
            Color greenNone = SampleCenter(texNone, 0.22f, 0.5f);
            Assert.Greater(Mathf.Abs(greenNone.g - greenAcesNoBloom.g), 0.02f,
                $"Switching LutBuilderHdr between ACES ({greenAcesNoBloom}) and None ({greenNone}) must measurably change graded luminance");
        }

        [UnityTest]
        public IEnumerator Gpu3D_UberPost_LensDistortionBrownConrady_AndVignetteStrictGating()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            CreatePipeline(rd, hdr: true, shadows: false);
            RenderSettings.fog = false;

            var rt = Track(new RenderTexture(96, 96, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("DistVigCam"));
            camGo.transform.position = new Vector3(0f, 0f, -5f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2f;
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            cam.targetTexture = rt;
            var uacd = camGo.AddComponent<UniversalAdditionalCameraData>();
            uacd.renderPostProcessing = true;

            // Vertical red bar at x = 0.8 (straight vertical grid control)
            var bar = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            bar.transform.position = new Vector3(0.8f, 0f, 0f);
            bar.transform.localScale = new Vector3(0.25f, 4f, 1f);
            var barMat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            barMat.SetColor("_BaseColor", new Color(0.95f, 0.05f, 0.05f, 1f));
            bar.GetComponent<MeshRenderer>().sharedMaterial = barMat;

            var volGo = Track(new GameObject("DistVigVol"));
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = Track(ScriptableObject.CreateInstance<VolumeProfile>());
            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.01f); // keeps post-processing active even when vignette/distortion are 0
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0f);
            var ld = profile.Add<LensDistortion>(true);
            ld.intensity.Override(0f);
            vol.sharedProfile = profile;

            yield return null;
            static float FindRedBarCentroidX(Texture2D tex, float v)
            {
                int y = Mathf.Clamp(Mathf.RoundToInt(v * (tex.height - 1)), 0, tex.height - 1);
                float sumX = 0f, sumW = 0f;
                for (int x = 0; x < tex.width; x++)
                {
                    Color p = tex.GetPixel(x, y);
                    float redness = Mathf.Max(0f, p.r - p.g);
                    if (redness > 0.25f)
                    {
                        sumX += x * redness;
                        sumW += redness;
                    }
                }
                return sumW > 0f ? sumX / sumW : -1f;
            }

            // Control 1: intensity=0 -> NO corner darkening and straight vertical bar stays straight top-to-bottom
            cam.Render();
            var texZero = Track(ReadBack(rt));
            Color cornerZero = SampleCenter(texZero, 0.04f, 0.04f);
            Color centerZero = SampleCenter(texZero, 0.25f, 0.5f);
            float barMidZero = FindRedBarCentroidX(texZero, 0.5f);
            float barTopZero = FindRedBarCentroidX(texZero, 0.85f);
            Assert.Greater(barMidZero, 0f, "Red bar must be visible in zero-distortion control");
            Assert.Less(Mathf.Abs(barTopZero - barMidZero), 1.0f,
                $"Zero LensDistortion must keep vertical bar strictly straight (midX={barMidZero}, topX={barTopZero})");
            Assert.Less(Mathf.Abs(cornerZero.r - centerZero.r), 0.06f,
                $"Inactive Vignette (intensity=0) must NOT darken corners (corner={cornerZero}, center={centerZero})");

            // Control 2: Enable Vignette (intensity=0.6) -> corner must darken measurably vs center
            vig.intensity.Override(0.6f);
            vig.smoothness.Override(0.4f);
            cam.Render();
            var texVig = Track(ReadBack(rt));
            Color cornerVig = SampleCenter(texVig, 0.04f, 0.04f);
            Assert.Less(cornerVig.r, cornerZero.r - 0.15f,
                $"Active Vignette must darken corners (off={cornerZero} -> on={cornerVig})");

            // Control 3: Brown-Conrady LensDistortion positive (+0.6) vs negative (-0.6) must displace bar in opposite directions while keeping corners anchored
            vig.intensity.Override(0f);
            ld.intensity.Override(0.6f);
            cam.Render();
            var texDistPos = Track(ReadBack(rt));
            Color cornerDistPos = SampleCenter(texDistPos, 0.04f, 0.04f);
            float barMidPos = FindRedBarCentroidX(texDistPos, 0.5f);
            Assert.Greater(cornerDistPos.r, 0.55f,
                $"Brown-Conrady LensDistortion (+0.6) must keep corner anchored inside texture without black blowout ({cornerDistPos})");
            Assert.Greater(barMidPos, barMidZero + 0.5f,
                $"Positive pincushion LensDistortion (+0.6) must displace vertical bar outward from center (zero={barMidZero} -> pos={barMidPos})");

            ld.intensity.Override(-0.6f);
            cam.Render();
            var texDistNeg = Track(ReadBack(rt));
            float barMidNeg = FindRedBarCentroidX(texDistNeg, 0.5f);
            Assert.Less(barMidNeg, barMidZero - 0.5f,
                $"Negative barrel LensDistortion (-0.6) must displace vertical bar inward toward center (zero={barMidZero} -> neg={barMidNeg})");

            // Control 4: xMultiplier=0 must leave X completely undisplaced even when intensity=-0.6 and yMultiplier=1
            ld.xMultiplier.Override(0f);
            ld.yMultiplier.Override(1f);
            cam.Render();
            var texDistNoX = Track(ReadBack(rt));
            float barMidNoX = FindRedBarCentroidX(texDistNoX, 0.5f);
            Assert.Less(Mathf.Abs(barMidNoX - barMidZero), 0.75f,
                $"xMultiplier=0 must prevent horizontal X distortion (zero={barMidZero}, noX={barMidNoX})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_LutBuilderLdr_Vs_LutBuilderHdr_AndAcesMidgreyCalibration()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            var asset = CreatePipeline(rd, hdr: true, shadows: false);
            RenderSettings.fog = false;

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("AcesLdrCam"));
            camGo.transform.position = new Vector3(0f, 0f, -5f);
            var cam = camGo.AddComponent<Camera>();
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            var uacd = camGo.AddComponent<UniversalAdditionalCameraData>();
            uacd.renderPostProcessing = true;

            // Linear 0.18 midgrey quad
            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(6f, 6f, 1f);
            var mat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            Color midgrey = new Color(0.18f, 0.18f, 0.18f, 1f).gamma;
            mat.SetColor("_BaseColor", midgrey);
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var volGo = Track(new GameObject("AcesLdrVol"));
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = Track(ScriptableObject.CreateInstance<VolumeProfile>());
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var ca = profile.Add<ColorAdjustments>(true);
            vol.sharedProfile = profile;

            yield return null;
            // 1. HDR + ACES: 0.18 linear midgrey must map to ~0.104 linear under AMPAS ACES 1.0.3 RRT+ODT (NOT ~0.27 raw Narkowicz overexposure!)
            cam.Render();
            var texHdrAces = Track(ReadBack(rt));
            Color cHdr = SampleCenter(texHdrAces, 0.5f, 0.5f);
            float linHdr = cHdr.linear.r;
            Assert.Greater(linHdr, 0.085f, $"ACES midgrey output too dark ({cHdr}, linear={linHdr})");
            Assert.Less(linHdr, 0.14f, $"ACES midgrey output must be ~0.104 linear under AMPAS ACES 1.0.3, not unscaled Narkowicz ({cHdr}, linear={linHdr})");

            // 2. LDR mode (supportsHDR=false, LowDynamicRange): LutBuilderLdr grades cleanly with ColorAdjustments
            asset.supportsHDR = false;
            asset.colorGradingMode = ColorGradingMode.LowDynamicRange;
            cam.allowHDR = false;
            tone.mode.Override(TonemappingMode.None);
            ca.postExposure.Override(0f);
            cam.Render();
            var texLdrBase = Track(ReadBack(rt));
            Color cLdrBase = SampleCenter(texLdrBase, 0.5f, 0.5f);

            ca.postExposure.Override(1f); // +1 EV = 2x linear brightness
            cam.Render();
            var texLdrBright = Track(ReadBack(rt));
            Color cLdrBright = SampleCenter(texLdrBright, 0.5f, 0.5f);
            Assert.Greater(cLdrBright.r, cLdrBase.r + 0.10f,
                $"LutBuilderLdr must apply ColorAdjustments postExposure cleanly on LDR cameras ({cLdrBase} -> {cLdrBright})");
        }

        [Test]
        public void Unit2D_PixelPerfectCamera_ExactOrthoSizeAndCameraApplication()
        {
            var camGo = Track(new GameObject("PpcUnitCam"));
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 9.5f;
            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 32;
            ppc.refResolutionX = 640;
            ppc.refResolutionY = 360;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.None;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.None;

            // At 1280x720: zoom = min(1280/640=2, 720/360=2) = 2 -> orthoSize = 720 / (2 * 32 * 2) = 5.625
            ppc.CalculateCameraProperties(1280, 720, out int zoom, out float ortho, out Rect vp);
            Assert.AreEqual(2, zoom);
            Assert.AreEqual(5.625f, ortho, 1e-4f);
            Assert.AreEqual(new Rect(0f, 0f, 1f, 1f), vp);

            // Screen smaller than refResolution (e.g. 1280x720 with ref 1920x1080) with StretchFill -> ortho = 1080/(2*32) = 16.875
            ppc.refResolutionX = 1920;
            ppc.refResolutionY = 1080;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;
            ppc.CalculateCameraProperties(1280, 720, out int zoomSmall, out float orthoSmall, out Rect vpSmall);
            Assert.AreEqual(1, zoomSmall);
            Assert.AreEqual(1080f / 64f, orthoSmall, 1e-4f);
            Assert.AreEqual(1f, vpSmall.width, 1e-3f);

            // Windowbox cropping on non-exact ratio (1280x720 with ref 480x270 -> zoom=2 -> 960x540 centered)
            ppc.refResolutionX = 480;
            ppc.refResolutionY = 270;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;
            ppc.CalculateCameraProperties(1280, 720, out int zoomWin, out float orthoWin, out Rect vpWin);
            Assert.AreEqual(2, zoomWin);
            Assert.AreEqual(270f / 64f, orthoWin, 1e-4f);
            Assert.AreEqual(960f / 1280f, vpWin.width, 1e-4f);
            Assert.AreEqual(540f / 720f, vpWin.height, 1e-4f);

            // ApplyToCamera updates Camera.orthographicSize and OnDisable restores original value
            var rt = Track(new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32));
            rt.Create();
            cam.targetTexture = rt;
            ppc.ApplyToCamera();
            Assert.AreEqual(orthoWin, cam.orthographicSize, 1e-4f);
            ppc.enabled = false;
            Assert.AreEqual(9.5f, cam.orthographicSize, 1e-4f);
        }

        [UnityTest]
        public IEnumerator Gpu_FallbackErrorShader_NoRenderPipelineTag_RendersSolidMagentaInBuiltinRP()
        {
            // Switch to Built-in RP (no active SRP)
            GraphicsSettings.defaultRenderPipeline = null;
            QualitySettings.renderPipeline = null;

            var sh = Shader.Find("Hidden/Universal Render Pipeline/FallbackError");
            Assert.IsNotNull(sh, "Hidden/Universal Render Pipeline/FallbackError shader must exist");

            var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("FallbackErrCam"));
            camGo.transform.position = new Vector3(0f, 0f, -5f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(6f, 6f, 1f);
            var mat = Track(new Material(sh));
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;

            yield return null;
            cam.Render();
            var tex = Track(ReadBack(rt));
            Color c = SampleCenter(tex, 0.5f, 0.5f);
            Assert.Greater(c.r, 0.9f, $"FallbackError must render solid magenta R=1 in Built-in RP ({c})");
            Assert.Less(c.g, 0.05f, $"FallbackError must render solid magenta G=0 in Built-in RP ({c})");
            Assert.Greater(c.b, 0.9f, $"FallbackError must render solid magenta B=1 in Built-in RP ({c})");
        }

        [UnityTest]
        public IEnumerator Gpu2D_Light2D_HdrEmulationScaleNormalization_AndConcaveFreeformEarClipping()
        {
            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            r2d.lightBlendStyles[0] = new Light2DBlendStyle { name = "Multiply", blendMode = Light2DBlendStyle.BlendMode.Multiply };
            var hdrScaleField = typeof(Renderer2DData).GetField("m_HDREmulationScale", BindingFlags.Instance | BindingFlags.NonPublic);
            hdrScaleField?.SetValue(r2d, 1.0f);
            CreatePipeline(r2d, hdr: false, shadows: false);

            var rt = Track(new RenderTexture(96, 96, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("Cam2DV4"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var whiteTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point });
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    whiteTex.SetPixel(x, y, Color.white);
            whiteTex.Apply();
            var whiteSprite = Track(Sprite.Create(whiteTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f));
            var litSpriteMat = Track(new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")));

            var bgGo = Track(new GameObject("BackdropV4"));
            bgGo.transform.position = new Vector3(0f, 0f, 1f);
            bgGo.transform.localScale = new Vector3(12f, 12f, 1f);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = whiteSprite;
            bgSr.sharedMaterial = litSpriteMat;

            // Concave L-shaped Freeform Light2D: covers left & bottom arms, leaves upper-right quadrant (x>0, y>0) strictly EMPTY!
            var ffGo = Track(new GameObject("ConcaveLFreeform"));
            ffGo.transform.position = Vector3.zero;
            var ff = ffGo.AddComponent<Light2D>();
            ff.lightType = Light2D.LightType.Freeform;
            ff.blendStyleIndex = 0;
            ff.color = new Color(0.8f, 0.6f, 0.5f, 1f);
            ff.intensity = 0.55f;
            ff.shapeLightFalloffSize = 0.05f;
            ff.SetShapePath(new[]
            {
                new Vector3(-3f, -3f, 0f),
                new Vector3( 3f, -3f, 0f),
                new Vector3( 3f, -1f, 0f),
                new Vector3(-1f, -1f, 0f),
                new Vector3(-1f,  3f, 0f),
                new Vector3(-3f,  3f, 0f),
            });

            yield return null;
            cam.Render();
            var texScale1 = Track(ReadBack(rt));
            Color arm1 = SampleCenter(texScale1, 0.25f, 0.25f);   // (-2, -2): inside L-shape core
            Color notch1 = SampleCenter(texScale1, 0.72f, 0.72f); // (+1.8, +1.8): inside concave notch!

            Assert.Greater(arm1.r, 0.30f, $"Concave L-shape Freeform arm must be lit ({arm1})");
            Assert.Less(notch1.r, 0.08f, $"Concave L-shape notch must stay DARK (ear-clipping, no centroid fan fill!) ({notch1})");

            // Control: Changing hdrEmulationScale from 1.0 -> 2.0 must NOT double brightness!
            hdrScaleField?.SetValue(r2d, 2.0f);
            cam.Render();
            var texScale2 = Track(ReadBack(rt));
            Color arm2 = SampleCenter(texScale2, 0.25f, 0.25f);
            Assert.Less(Mathf.Abs(arm2.r - arm1.r), 0.08f,
                $"hdrEmulationScale=2.0 must produce identical 2D brightness to 1.0 (no 2x salmon glare! scale1={arm1}, scale2={arm2})");
        }

        [Test]
        public void Unit_BuiltinUrpMaterials_ResolveValidCompilingShaders_NoErrorShader()
        {
            var urd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            CreatePipeline(urd, hdr: true, shadows: false);

            var expected = new (string name, string unityGuid, string path, string expectedShader)[]
            {
                ("Sprite-Lit-Default", "a97c105638bdf8b4a8650670310a4cd3", "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat", "Universal Render Pipeline/2D/Sprite-Lit-Default"),
                ("Sprite-Unlit-Default", "9dfc825aed78fcd4ba02077103263b40", "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat", "Universal Render Pipeline/2D/Sprite-Unlit-Default"),
                ("SpriteMask-Default", "15d0c3709176029428a0da2f8cecf0b5", "Packages/com.unity.render-pipelines.universal/Runtime/Materials/SpriteMask-Default.mat", "Universal Render Pipeline/2D/Sprite-Mask"),
                ("Lit", "31321ba15b8f8eb4c954353edc038b1d", "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Lit.mat", "Universal Render Pipeline/Lit"),
                ("SimpleLit", "6a1143ee683302f4aa628c052723efc1", "Packages/com.unity.render-pipelines.universal/Runtime/Materials/SimpleLit.mat", "Universal Render Pipeline/Simple Lit"),
                ("ParticlesUnlit", "e823cd5b5d27c0f4b8256e7c12ee3e6d", "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat", "Universal Render Pipeline/Particles/Unlit"),
                ("TerrainLit", "594ea882c5a793440b60ff72d896021e", "Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat", "Universal Render Pipeline/Terrain/Lit"),
                ("SpatialMappingOcclusion", "b51db210fe78df745a372851b3db949e", "Packages/com.unity.render-pipelines.universal/Runtime/Materials/SpatialMappingOcclusion.mat", "Universal Render Pipeline/VR/SpatialMapping/Occlusion"),
                ("SpatialMappingWireframe", "9875a245ac49007498213638a307faa1", "Packages/com.unity.render-pipelines.universal/Runtime/Materials/SpatialMappingWireframe.mat", "Universal Render Pipeline/VR/SpatialMapping/Wireframe"),
            };

            foreach (var (name, guid, path, expectedShader) in expected)
            {
                var sh = Shader.Find(expectedShader);
                Assert.IsNotNull(sh, $"Expected shader '{expectedShader}' for {name} must exist");
                Assert.AreNotEqual("Hidden/InternalErrorShader", sh.name, $"{name} must not resolve to InternalErrorShader");
                Assert.AreNotEqual("Hidden/Universal Render Pipeline/FallbackError", sh.name, $"{name} must not resolve to FallbackError");
                Assert.GreaterOrEqual(sh.passCount, 1, $"{name} shader '{expectedShader}' must have at least 1 valid pass");

#if UNITY_EDITOR
                string resolved = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                Assert.IsFalse(string.IsNullOrEmpty(resolved), $"Unity GUID {guid} ({name}) must resolve via guidMap");
                var matByGuid = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(resolved);
                Assert.IsNotNull(matByGuid, $"Material at '{resolved}' ({name}) must load");
                Assert.IsNotNull(matByGuid.shader, $"Material {name} must have a non-null shader");
                Assert.AreEqual(expectedShader, matByGuid.shader.name, $"Material {name} ({guid}) bound to wrong shader");
                Assert.AreNotEqual("Hidden/InternalErrorShader", matByGuid.shader.name);
#endif
            }
        }

        [UnityTest]
        public IEnumerator Gpu_UberPost_NoVignetteOrLdrGradingKeywords_AndExactMutexGating()
        {
            var urd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            var asset = CreatePipeline(urd, hdr: false, shadows: false);
            asset.colorGradingMode = ColorGradingMode.LowDynamicRange;

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("UberKwCam"));
            camGo.transform.position = new Vector3(0f, 0f, -5f);
            var cam = camGo.AddComponent<Camera>();
            cam.allowHDR = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.5f, 0.5f, 0.5f, 1f);
            cam.targetTexture = rt;
            var uacd = camGo.AddComponent<UniversalAdditionalCameraData>();
            uacd.renderPostProcessing = true;

            var volGo = Track(new GameObject("UberKwVol"));
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = Track(ScriptableObject.CreateInstance<VolumeProfile>());
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.4f);
            bloom.threshold.Override(0.9f);
            bloom.highQualityFiltering.Override(false);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0f); // inactive!
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.None);
            vol.sharedProfile = profile;

            yield return null;
            // 1. LDR + Bloom only: must enable ONLY _BLOOM_LQ (NO _VIGNETTE, NO _LDR_GRADING, NO _HDR_GRADING, NO _TONEMAP_ACES)
            cam.Render();
            var renderer = asset.scriptableRenderer;
            var uberMat = renderer?.UberPostMaterialForDiagnostics;
            Assert.IsNotNull(uberMat, "UberPost material must be created when post-processing executes");
            Assert.IsTrue(uberMat.IsKeywordEnabled("_BLOOM_LQ"), "LDR Bloom-only must enable _BLOOM_LQ");
            Assert.IsFalse(uberMat.IsKeywordEnabled("_VIGNETTE"), "URP 17 UberPost must NEVER enable _VIGNETTE keyword");
            Assert.IsFalse(uberMat.IsKeywordEnabled("_LDR_GRADING"), "URP 17 UberPost must NEVER enable _LDR_GRADING keyword");
            Assert.IsFalse(uberMat.IsKeywordEnabled("_HDR_GRADING"), "LDR mode must NOT enable _HDR_GRADING");
            Assert.IsFalse(uberMat.IsKeywordEnabled("_TONEMAP_ACES"), "Tonemapping.None must NOT enable _TONEMAP_ACES");

            // 2. HDR + Bloom + ACES: must enable _BLOOM_LQ + _HDR_GRADING ONLY (NO _TONEMAP_ACES alongside _HDR_GRADING!)
            asset.supportsHDR = true;
            asset.colorGradingMode = ColorGradingMode.HighDynamicRange;
            cam.allowHDR = true;
            tone.mode.Override(TonemappingMode.ACES);
            vig.intensity.Override(0.5f); // active Vignette still uses dynamic uniform branch, NOT _VIGNETTE keyword!
            cam.Render();
            Assert.IsTrue(uberMat.IsKeywordEnabled("_BLOOM_LQ"), "HDR + Bloom must enable _BLOOM_LQ");
            Assert.IsTrue(uberMat.IsKeywordEnabled("_HDR_GRADING"), "HDR mode must enable _HDR_GRADING");
            Assert.IsFalse(uberMat.IsKeywordEnabled("_TONEMAP_ACES"), "HDR mode must NOT enable _TONEMAP_ACES on UberPost (baked in LutBuilderHdr)");
            Assert.IsFalse(uberMat.IsKeywordEnabled("_VIGNETTE"), "Active Vignette must use dynamic uniform branch, NOT _VIGNETTE keyword");
            Assert.IsFalse(uberMat.IsKeywordEnabled("_LDR_GRADING"), "URP 17 UberPost must NEVER enable _LDR_GRADING keyword");
        }

        [UnityTest]
        public IEnumerator Gpu2D_Light2D_NormalMapPass_FalloffLookup_AndColorAlphaGating()
        {
            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            r2d.lightBlendStyles[0] = new Light2DBlendStyle { name = "Multiply", blendMode = Light2DBlendStyle.BlendMode.Multiply };
            CreatePipeline(r2d, hdr: false, shadows: false);

            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("Cam2DV5"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var whiteTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point });
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    whiteTex.SetPixel(x, y, Color.white);
            whiteTex.Apply();
            var whiteSprite = Track(Sprite.Create(whiteTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f));
            var litSpriteMat = Track(new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")));

            var bgGo = Track(new GameObject("BackdropV5"));
            bgGo.transform.position = new Vector3(0f, 0f, 1f);
            bgGo.transform.localScale = new Vector3(12f, 12f, 1f);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = whiteSprite;
            bgSr.sharedMaterial = litSpriteMat;

            // Point light with color.a == 0 must emit ZERO light (fixes faded grey-blue quad artifact!)
            var lightGo = Track(new GameObject("PointV5"));
            lightGo.transform.position = Vector3.zero;
            var pt = lightGo.AddComponent<Light2D>();
            pt.lightType = Light2D.LightType.Point;
            pt.blendStyleIndex = 0;
            pt.color = new Color(0.7f, 0.85f, 1.0f, 0.0f);
            pt.intensity = 1.0f;
            pt.pointLightInnerRadius = 0.0f;
            pt.pointLightOuterRadius = 3.5f;
            pt.falloffIntensity = 0.2f;

            yield return null;
            cam.Render();
            var texZeroAlpha = Track(ReadBack(rt));
            Color cZeroAlpha = SampleCenter(texZeroAlpha, 0.5f, 0.5f);
            Assert.Less(cZeroAlpha.b, 0.02f, $"Light2D with color.a == 0 must emit zero light ({cZeroAlpha})");

            // Control 1: Set color.a = 1.0, low falloffIntensity = 0.1 -> mid-ring (0.65, 0.5) bright
            pt.color = new Color(1f, 1f, 1f, 1f);
            pt.falloffIntensity = 0.1f;
            cam.Render();
            var texLowFalloff = Track(ReadBack(rt));
            Color cLowRing = SampleCenter(texLowFalloff, 0.65f, 0.5f);

            // Control 2: High falloffIntensity = 0.9 -> _FalloffLookup must attenuate mid-ring significantly more
            pt.falloffIntensity = 0.9f;
            cam.Render();
            var texHighFalloff = Track(ReadBack(rt));
            Color cHighRing = SampleCenter(texHighFalloff, 0.65f, 0.5f);
            Assert.Greater(cLowRing.r, cHighRing.r + 0.08f,
                $"_FalloffLookup must attenuate mid-ring more steeply at high falloffIntensity (low={cLowRing}, high={cHighRing})");

            // Control 3: Enabling normalMapQuality = Accurate runs NormalsRendering pass cleanly without errors
            var nmQualField = typeof(Light2D).GetField("m_NormalMapQuality", BindingFlags.Instance | BindingFlags.NonPublic);
            nmQualField?.SetValue(pt, Light2D.NormalMapQuality.Accurate);
            pt.falloffIntensity = 0.2f;
            cam.Render();
            var texNormal = Track(ReadBack(rt));
            Color cNormalCenter = SampleCenter(texNormal, 0.5f, 0.5f);
            Assert.Greater(cNormalCenter.r, 0.35f, $"Light2D with USE_NORMAL_MAP must still illuminate center facing camera ({cNormalCenter})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_LitOcclusionMap_AndBeginCameraRenderingCallbackOrder()
        {
            var urd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            CreatePipeline(urd, hdr: false, shadows: false);

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("LitOccCam"));
            camGo.transform.position = new Vector3(0f, 0f, -5f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.8f, 0.8f, 0.8f, 1f);

            // Dark 0.1 occlusion texture
            var darkOccTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false));
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    darkOccTex.SetPixel(x, y, new Color(0.1f, 0.1f, 0.1f, 1f));
            darkOccTex.Apply();

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(3.0f, 3.0f, 1f);
            var litMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            litMat.SetColor("_BaseColor", Color.white);
            litMat.SetFloat("_OcclusionStrength", 1.0f);
            litMat.SetTexture("_OcclusionMap", darkOccTex);
            quad.GetComponent<MeshRenderer>().sharedMaterial = litMat;

            // Control A (before callback): with wide FOV=90, off-center pixel (0.82, 0.5) misses the 3x3 quad and reads black background
            cam.fieldOfView = 90f;
            litMat.DisableKeyword("_OCCLUSIONMAP");
            yield return null;
            cam.Render();
            var texWide = Track(ReadBack(rt));
            Color cWideEdge = SampleCenter(texWide, 0.82f, 0.5f);
            Assert.Less(cWideEdge.r, 0.1f,
                $"Wide FOV=90 control must miss quad at edge (0.82, 0.5), got {cWideEdge}");

            // Control B (same-frame BeginCameraRendering ordering): mutating FOV 90 -> 25 inside beginCameraRendering
            // MUST affect THIS VERY SAME cam.Render() frame (edge pixel turns bright lit white immediately, not one frame late!)
            bool callbackFired = false;
            System.Action<ScriptableRenderContext, Camera> onBegin = (ctx, c) =>
            {
                if (c == cam)
                {
                    callbackFired = true;
                    c.fieldOfView = 25f;
                }
            };
            RenderPipelineManager.beginCameraRendering += onBegin;
            try
            {
                cam.fieldOfView = 90f;
                litMat.DisableKeyword("_OCCLUSIONMAP");
                cam.Render();
                Assert.IsTrue(callbackFired, "BeginCameraRendering must fire during RenderCameraStack");
                Assert.AreEqual(25f, cam.fieldOfView, 1e-4f, "Camera FOV mutated in BeginCameraRendering must be preserved");
                var texNoOcc = Track(ReadBack(rt));
                Color cNarrowEdge = SampleCenter(texNoOcc, 0.82f, 0.5f);
                Assert.Greater(cNarrowEdge.r, 0.35f,
                    $"BeginCameraRendering FOV mutation (90->25) must take effect in the SAME cam.Render() frame (wideEdge={cWideEdge}, narrowEdge={cNarrowEdge})");
                Color cNoOcc = SampleCenter(texNoOcc, 0.5f, 0.5f);

                // Control C: enabling _OCCLUSIONMAP with dark 0.1 texture must darken ambient GI measurably
                litMat.EnableKeyword("_OCCLUSIONMAP");
                cam.Render();
                var texWithOcc = Track(ReadBack(rt));
                Color cWithOcc = SampleCenter(texWithOcc, 0.5f, 0.5f);
                Assert.Less(cWithOcc.r, cNoOcc.r - 0.15f,
                    $"URP/Lit _OCCLUSIONMAP must attenuate indirect GI (noOcc={cNoOcc}, withOcc={cWithOcc})");
            }
            finally
            {
                RenderPipelineManager.beginCameraRendering -= onBegin;
            }
        }

        // =========================================================================================
        // V6 Regression 1: VFX HLSL symbol ownership (no vfxLocalToWorld redef, shared identity,
        // Input.hlsl VFXMatricesOverride ordering) & URP Editor VFX output GUID mappings
        // =========================================================================================
        [Test]
        public void UnitV6_VfxHlslSymbolOwnership_AndUrpVfxOutputGuidMappings()
        {
            var candidates = new List<string>(6);
            #if UNITY_EDITOR
            var pkgInfo = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(UniversalRenderPipeline).Assembly);
            if (pkgInfo != null && !string.IsNullOrEmpty(pkgInfo.resolvedPath))
                candidates.Add(pkgInfo.resolvedPath);
            #endif
            string asmDir = System.IO.Path.GetDirectoryName(typeof(UniversalRenderPipeline).Assembly.Location) ?? ".";
            candidates.Add(System.IO.Path.GetFullPath(System.IO.Path.Combine(asmDir, "..")));
            string envUnboundPkgs = System.Environment.GetEnvironmentVariable("UNBOUND_UNBOUND_PACKAGES");
            if (!string.IsNullOrEmpty(envUnboundPkgs))
            {
                foreach (var dir in envUnboundPkgs.Split(System.IO.Path.PathSeparator))
                    if (!string.IsNullOrEmpty(dir))
                        candidates.Add(System.IO.Path.Combine(dir, "com.unbound.render-pipelines.universal@17.0"));
            }
            string xdgCache = System.Environment.GetEnvironmentVariable("XDG_CACHE_HOME");
            if (string.IsNullOrEmpty(xdgCache))
                xdgCache = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), ".cache");
            candidates.Add(System.IO.Path.Combine(xdgCache, "unbound", "unbound-packages", "com.unbound.render-pipelines.universal@17.0"));

            string resolvedRoot = null;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (!string.IsNullOrEmpty(candidates[i]) && System.IO.File.Exists(System.IO.Path.Combine(candidates[i], "unbound-compat.json")))
                {
                    resolvedRoot = candidates[i];
                    break;
                }
            }
            Assert.IsNotNull(resolvedRoot, "URP package root containing unbound-compat.json must be resolvable");

            string vfxCommon = System.IO.File.ReadAllText(System.IO.Path.Combine(resolvedRoot, "Runtime/VFXGraph/Shaders/VFXCommon.hlsl"));
            string vfxDefines = System.IO.File.ReadAllText(System.IO.Path.Combine(resolvedRoot, "Runtime/VFXGraph/Shaders/VFXDefines.hlsl"));
            string urpInput = System.IO.File.ReadAllText(System.IO.Path.Combine(resolvedRoot, "ShaderLibrary/Input.hlsl"));
            string compatJson = System.IO.File.ReadAllText(System.IO.Path.Combine(resolvedRoot, "unbound-compat.json"));

            Assert.IsFalse(vfxCommon.Contains("static float4x4 vfxLocalToWorld"),
                "VFXCommon.hlsl must NOT re-declare vfxLocalToWorld (owned by VFXMatricesOverride.hlsl)");
            Assert.IsFalse(vfxCommon.Contains("static float4x4 vfxWorldToLocal"),
                "VFXCommon.hlsl must NOT re-declare vfxWorldToLocal (owned by VFXMatricesOverride.hlsl)");
            Assert.IsTrue(vfxCommon.Contains("Common.hlsl") && vfxDefines.Contains("Common.hlsl"),
                "VFXCommon.hlsl and VFXDefines.hlsl must include Core/ShaderLibrary/Common.hlsl");
            // A generated output can supply the identity even when Core
            // does not set its include guard. Neither URP header owns it.
            foreach (var source in new[] { vfxDefines, vfxCommon })
            {
                Assert.IsFalse(source.Contains("float4x4 k_identity4x4"), "Duplicate VFX identity declaration");
                Assert.IsFalse(source.Contains("#define k_identity4x4"), "VFX identity macro shadows provider declaration");
            }

            int overrideIdx = urpInput.IndexOf("VFXMatricesOverride.hlsl", System.StringComparison.Ordinal);
            int spaceIdx = urpInput.IndexOf("SpaceTransforms.hlsl", System.StringComparison.Ordinal);
            Assert.Greater(overrideIdx, 0, "Input.hlsl must include VFXMatricesOverride.hlsl under HAVE_VFX_MODIFICATION");
            Assert.Greater(spaceIdx, overrideIdx, "Input.hlsl must include VFXMatricesOverride.hlsl strictly BEFORE SpaceTransforms.hlsl");

            Assert.IsTrue(compatJson.Contains("eb5fc605d29533f408188a3955e8c926"), "VFXURPLitPlanarPrimitiveOutput GUID must be mapped");
            Assert.IsTrue(compatJson.Contains("893e125e5d746cf4aaaf5f9a269a1f56"), "VFXAbstractParticleURPLitOutput GUID must be mapped");
            Assert.IsTrue(compatJson.Contains("388ad3b1dc9c6ae45b630f914fab638f"), "VFXURPSubOutput GUID must be mapped");
            Assert.IsTrue(compatJson.Contains("4be1f66afb30bb94889fb3a357474d63"), "VFXURPBinder GUID must be mapped");
            Assert.IsTrue(compatJson.Contains("cbd3e1cc4ae141c42a30e33b4d666a61"), "SpeedTree9_URP GUID must be mapped");
        }

        // =========================================================================================
        // V6 Regression 2: 2D Default Material Resolution (Sprite-Lit-Default, NEVER magenta!)
        // =========================================================================================
        [UnityTest]
        public IEnumerator Gpu2D_V6_DefaultSpriteRendererMaterial_ResolvesSpriteLitDefault_NotErrorShader()
        {
            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            var asset = CreatePipeline(r2d, hdr: false, shadows: false);

            Material def2d = asset.default2DMaterial;
            Assert.IsNotNull(def2d, "UniversalRenderPipelineAsset.default2DMaterial must not be null");
            Assert.IsNotNull(def2d.shader, "default2DMaterial.shader must not be null");
            Assert.AreEqual("Universal Render Pipeline/2D/Sprite-Lit-Default", def2d.shader.name,
                "Renderer2DData (Lit) default2DMaterial must resolve to Sprite-Lit-Default, never InternalErrorShader");

            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("V6_Def2DCam"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;

            // Green global Light2D so Sprite-Lit-Default renders bright green (NOT magenta error shader!)
            var lightGo = Track(new GameObject("V6_GlobalGreen"));
            var gl = lightGo.AddComponent<Light2D>();
            gl.lightType = Light2D.LightType.Global;
            gl.color = new Color(0.1f, 0.9f, 0.1f, 1f);
            gl.intensity = 1.0f;

            var tex = Track(new Texture2D(8, 8, TextureFormat.RGBA32, false));
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            var sprite = Track(Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 2f));

            // Simulate PSDImporter AddComponent<SpriteRenderer>() with NO explicit sharedMaterial override
            var sprGo = Track(new GameObject("V6_PsdSprite"));
            var sr = sprGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            Assert.IsNotNull(sr.sharedMaterial, "Added SpriteRenderer must receive a default material");
            Assert.AreNotEqual("Hidden/InternalErrorShader", sr.sharedMaterial.shader != null ? sr.sharedMaterial.shader.name : "",
                "Added SpriteRenderer must never bind Hidden/InternalErrorShader");

            yield return null;
            cam.Render();
            var read = Track(ReadBack(rt));
            Color center = SampleCenter(read, 0.5f, 0.5f);
            Assert.Greater(center.g, 0.55f, $"Default SpriteRenderer must be lit green by Global Light2D, got {center}");
            Assert.Less(center.r, 0.35f, $"Default SpriteRenderer must NOT render magenta error shader, got {center}");
            Assert.Less(center.b, 0.35f, $"Default SpriteRenderer must NOT render magenta error shader, got {center}");
        }

        // =========================================================================================
        // V6 Regression 3: Hidden/Light2D MRT Blend Styles (USE_SHAPE_LIGHT_TYPE_0/1) + 2D LutBuilderLdr
        // =========================================================================================
        [UnityTest]
        public IEnumerator Gpu2D_V6_Light2DMrtBlendStyles_And_2DLutBuilderLdrColorGrading()
        {
            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            var styles = r2d.lightBlendStyles;
            styles[0] = new Light2DBlendStyle { name = "Multiply", blendMode = Light2DBlendStyle.BlendMode.Multiply };
            styles[1] = new Light2DBlendStyle { name = "Additive", blendMode = Light2DBlendStyle.BlendMode.Additive };
            var asset = CreatePipeline(r2d, hdr: false, shadows: false);
            // Force serialized HighDynamicRange on non-HDR 2D asset to verify LDR clamping per V6 §3.3
            asset.colorGradingMode = ColorGradingMode.HighDynamicRange;

            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("V6_2DMrtCam"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            // Style 0 (Multiply, red) + Style 1 (Additive, green) rendered simultaneously via MRT SV_Target0 / SV_Target1
            var l0Go = Track(new GameObject("V6_Style0_Red"));
            var l0 = l0Go.AddComponent<Light2D>();
            l0.lightType = Light2D.LightType.Global;
            l0.blendStyleIndex = 0;
            l0.color = new Color(0.8f, 0.0f, 0.0f, 1f);
            l0.intensity = 1.0f;

            var l1Go = Track(new GameObject("V6_Style1_Green"));
            var l1 = l1Go.AddComponent<Light2D>();
            l1.lightType = Light2D.LightType.Point;
            l1.blendStyleIndex = 1;
            l1.pointLightOuterRadius = 5f;
            l1.color = new Color(0.0f, 0.6f, 0.0f, 1f);
            l1.intensity = 1.0f;
            l1.volumetricEnabled = true;
            l1.volumeIntensity = 0.05f;

            var tex = Track(new Texture2D(8, 8, TextureFormat.RGBA32, false));
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            var sprite = Track(Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 2f));
            var sprGo = Track(new GameObject("V6_LitQuad"));
            var sr = sprGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;

            // Volume with Bloom (minimal) + ColorAdjustments filter control for 2D LutBuilderLdr
            var volGo = Track(new GameObject("V6_2DVol"));
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = Track(ScriptableObject.CreateInstance<VolumeProfile>());
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(10f);
            bloom.intensity.Override(0.1f);
            var ca = profile.Add<ColorAdjustments>(true);
            ca.colorFilter.Override(Color.white);
            vol.sharedProfile = profile;

            yield return null;
            cam.Render();
            var texNeutral = Track(ReadBack(rt));
            Color cNeutral = SampleCenter(texNeutral, 0.5f, 0.5f);
            Assert.Greater(cNeutral.r, 0.5f, $"MRT Style 0 (Multiply red) must reach SV_Target0, got {cNeutral}");
            Assert.Greater(cNeutral.g, 0.35f, $"MRT Style 1 (Additive green) must reach SV_Target1, got {cNeutral}");

            // Control: tint ColorAdjustments.colorFilter red-only -> LutBuilderLdr must suppress green channel measurably
            ca.colorFilter.Override(new Color(1f, 0.1f, 0.1f, 1f));
            cam.Render();
            var texTinted = Track(ReadBack(rt));
            Color cTinted = SampleCenter(texTinted, 0.5f, 0.5f);
            Assert.Less(cTinted.g, cNeutral.g * 0.45f,
                $"2D LutBuilderLdr ColorAdjustments must tint output in LDR mode (neutral={cNeutral}, tinted={cTinted})");
        }

        // =========================================================================================
        // V6 Regression 4: StencilDeferred with Zero Realtime Directional Lights (No Spurious _DIRECTIONAL)
        // =========================================================================================
        [UnityTest]
        public IEnumerator Gpu3D_V6_StencilDeferred_ZeroRealtimeDirectional_SkipsDirectionalPass()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Deferred;
            CreatePipeline(rd, hdr: true, shadows: false);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.12f, 0.12f, 1f);

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("V6_DefCam"));
            camGo.transform.position = new Vector3(0f, 0f, -5f);
            camGo.transform.LookAt(Vector3.zero);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(6f, 6f, 1f);
            var litMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            litMat.SetColor("_BaseColor", Color.white);
            litMat.SetFloat("_Smoothness", 0.8f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = litMat;

            // Zero realtime directional lights: Deferred must run Pass 2 (SSAOOnly) with ONLY ambient GI
            yield return null;
            cam.Render();
            var texNoDir = Track(ReadBack(rt));
            Color cNoDir = SampleCenter(texNoDir, 0.5f, 0.5f);
            Assert.Less(cNoDir.r, 0.48f,
                $"Deferred with zero realtime directional lights must stay at ambient GI only, got {cNoDir}");

            // Baked-only directional light control: must ALSO skip _DIRECTIONAL and stay at ambient GI only (V6 §4.2)
            var dirGo = Track(new GameObject("V6_DirLight"));
            dirGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            var dirLight = dirGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = Color.white;
            dirLight.intensity = 2.0f;
            var bakedOut = dirLight.bakingOutput;
            bakedOut.lightmapBakeType = LightmapBakeType.Baked;
            bakedOut.isBaked = true;
            dirLight.bakingOutput = bakedOut;
            #if UNITY_EDITOR
            dirLight.lightmapBakeType = LightmapBakeType.Baked;
            #endif

            cam.Render();
            var texBakedDir = Track(ReadBack(rt));
            Color cBakedDir = SampleCenter(texBakedDir, 0.5f, 0.5f);
            Assert.Less(Mathf.Abs(cBakedDir.r - cNoDir.r), 0.04f,
                $"Baked-only directional light must NOT trigger Deferred _DIRECTIONAL pass (noDir={cNoDir}, bakedDir={cBakedDir})");

            // Control: switching to a realtime directional light enables _DIRECTIONAL + _DEFERRED_MAIN_LIGHT and brightens surface
            bakedOut.lightmapBakeType = LightmapBakeType.Realtime;
            bakedOut.isBaked = false;
            dirLight.bakingOutput = bakedOut;
            #if UNITY_EDITOR
            dirLight.lightmapBakeType = LightmapBakeType.Realtime;
            #endif

            cam.Render();
            var texWithDir = Track(ReadBack(rt));
            Color cWithDir = SampleCenter(texWithDir, 0.5f, 0.5f);
            Assert.Greater(cWithDir.r, cNoDir.r + 0.3f,
                $"Realtime directional light control must brighten Deferred surface (noDir={cNoDir}, withDir={cWithDir})");
        }

        // =========================================================================================
        // V6 Regression 5: SpeedTree9_URP + renderScale<1.0 FinalPost + Physical Camera + Forward SSAO DepthNormals
        // =========================================================================================
        [UnityTest]
        public IEnumerator Gpu3D_V6_SpeedTree9Urp_RenderScaleFinalPost_PhysicalCam_AndForwardSsaoDepthNormals()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.ForwardPlus;
            var ssao = Track(ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>());
            var ssaoSettingsField = typeof(ScreenSpaceAmbientOcclusion).GetField("m_Settings", BindingFlags.NonPublic | BindingFlags.Instance);
            if (ssaoSettingsField != null)
            {
                var st = new ScreenSpaceAmbientOcclusionSettings
                {
                    Source = ScreenSpaceAmbientOcclusionSettings.DepthSource.DepthNormals,
                    AOMethod = ScreenSpaceAmbientOcclusionSettings.AOMethodOptions.BlueNoise,
                    Samples = ScreenSpaceAmbientOcclusionSettings.AOSampleOption.Medium,
                    Intensity = 1.5f,
                    Radius = 1.0f,
                    DirectLightingStrength = 1.0f,
                };
                ssaoSettingsField.SetValue(ssao, st);
            }
            ssao.Create();
            rd.rendererFeatures.Add(ssao);

            var asset = CreatePipeline(rd, hdr: true, shadows: false);
            asset.renderScale = 0.75f;
            asset.upscalingFilter = UpscalingFilterSelection.Linear;

            Shader st9 = asset.defaultSpeedTree9Shader;
            Assert.IsNotNull(st9, "defaultSpeedTree9Shader must resolve");
            Assert.AreEqual("Universal Render Pipeline/Nature/SpeedTree9_URP", st9.name,
                "defaultSpeedTree9Shader must resolve to SpeedTree9_URP, NOT SpeedTree8");

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white;

            var rt = Track(new RenderTexture(128, 72, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("V6_ST9Cam"));
            camGo.transform.position = new Vector3(0f, 0f, -5f);
            camGo.transform.LookAt(Vector3.zero);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            cam.usePhysicalProperties = true;
            cam.gateFit = Camera.GateFitMode.Horizontal;
            cam.focalLength = 50f;
            cam.sensorSize = new Vector2(36f, 24f);
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(4f, 4f, 1f);
            var st9Mat = Track(new Material(st9));
            st9Mat.SetColor("_Color", new Color(0.15f, 0.85f, 0.2f, 1f));
            st9Mat.SetFloat("_AlphaClipThreshold", 0.1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = st9Mat;

            yield return null;
            Matrix4x4 projBefore = cam.projectionMatrix;
            cam.Render();
            Assert.AreEqual(128, cam.pixelWidth, "renderScale < 1.0 must keep camera.pixelWidth strictly unscaled");
            Assert.AreEqual(72, cam.pixelHeight, "renderScale < 1.0 must keep camera.pixelHeight strictly unscaled");
            Assert.AreEqual(projBefore.m00, cam.projectionMatrix.m00, 1e-4f, "Physical camera projection must be preserved");

            var tex = Track(ReadBack(rt));
            Color center = SampleCenter(tex, 0.5f, 0.5f);
            Assert.Greater(center.g, 0.35f, $"SpeedTree9_URP must render green foliage cleanly under renderScale=0.75 FinalPost, got {center}");
            Assert.Greater(center.g, center.r * 1.8f, $"SpeedTree9_URP must preserve green albedo (not magenta/grey), got {center}");

            // Alpha-clip control: alpha < _AlphaClipThreshold (0.1) clips to black background
            st9Mat.SetColor("_Color", new Color(0.15f, 0.85f, 0.2f, 0.02f));
            cam.Render();
            var texClipped = Track(ReadBack(rt));
            Color clipped = SampleCenter(texClipped, 0.5f, 0.5f);
            Assert.Less(clipped.g, 0.08f, $"SpeedTree9_URP alpha < _AlphaClipThreshold must clip to background, got {clipped}");
        }

        // =========================================================================================
        // V6 Regression 6: FullScreenPassRendererFeature RenderGraph Execution + URPDefaultVolumeProfileSettings
        // Serialized Backing Field + RenderGraphSettings Backing Field
        // =========================================================================================
        [UnityTest]
        public IEnumerator Gpu3D_V6_FullScreenPassRenderGraph_DefaultVolumeProfile_AndInvVP()
        {
            // 1. Verify URPDefaultVolumeProfileSettings.volumeProfile and RenderGraphSettings.enableRenderCompatibilityMode
            // bind directly to their [SerializeField] backing fields (never disconnected auto-properties!).
            var dvp = new URPDefaultVolumeProfileSettings();
            var prof = Track(ScriptableObject.CreateInstance<VolumeProfile>());
            var dvpField = typeof(URPDefaultVolumeProfileSettings).GetField("m_VolumeProfile", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(dvpField, "URPDefaultVolumeProfileSettings.m_VolumeProfile serialized backing field must exist");
            dvpField.SetValue(dvp, prof);
            Assert.AreSame(prof, dvp.volumeProfile, "URPDefaultVolumeProfileSettings.volumeProfile must return serialized m_VolumeProfile");

            var rgs = new RenderGraphSettings();
            var rgsField = typeof(RenderGraphSettings).GetField("m_EnableRenderCompatibilityMode", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(rgsField, "RenderGraphSettings.m_EnableRenderCompatibilityMode serialized backing field must exist");
            rgsField.SetValue(rgs, true);
            Assert.IsTrue(rgs.enableRenderCompatibilityMode, "RenderGraphSettings.enableRenderCompatibilityMode must return serialized field");

            // 2. Verify FullScreenPassRendererFeature executes in RenderGraph mode (useRenderGraph=true) at BeforeRenderingPostProcessing
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            var fsFeature = Track(ScriptableObject.CreateInstance<FullScreenPassRendererFeature>());
            fsFeature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
            fsFeature.fetchColorBuffer = false;
            var fsShader = Shader.Find("Hidden/Universal/CoreBlit");
            Assert.IsNotNull(fsShader, "Hidden/Universal/CoreBlit shader must exist");
            var greenTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false));
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    greenTex.SetPixel(x, y, new Color(0.1f, 0.9f, 0.2f, 1f));
            greenTex.Apply();
            var fsMat = Track(new Material(fsShader));
            fsMat.SetTexture("_BlitTexture", greenTex);
            fsFeature.passMaterial = fsMat;
            fsFeature.passIndex = 0;
            fsFeature.Create();
            rd.rendererFeatures.Add(fsFeature);
            CreatePipeline(rd, hdr: false, shadows: false);

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("V6_FsCam"));
            camGo.transform.position = new Vector3(0f, 0f, -5f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            // Control: inactive feature leaves background black
            fsFeature.SetActive(false);
            yield return null;
            cam.Render();
            var texOff = Track(ReadBack(rt));
            Color cOff = SampleCenter(texOff, 0.5f, 0.5f);
            Assert.Less(cOff.g, 0.05f, $"Inactive FullScreenPassRendererFeature must keep background black, got {cOff}");

            // Active feature in RenderGraph mode must execute SV_VertexID fullscreen draw and output green _BlitTexture
            fsFeature.SetActive(true);
            cam.Render();
            var texOn = Track(ReadBack(rt));
            Color cOn = SampleCenter(texOn, 0.5f, 0.5f);
            Assert.Greater(cOn.g, 0.70f, $"Active FullScreenPassRendererFeature must execute in RenderGraph mode, got {cOn}");
            Assert.Less(cOn.r, 0.35f, $"Active FullScreenPassRendererFeature green blit must keep red low, got {cOn}");

            // 3. Verify unity_MatrixInvV / unity_MatrixInvP / unity_MatrixInvVP globals uploaded by UploadCameraFrameGlobals
            // Since cam.targetTexture == rt != null, GPU projection MUST use renderIntoTexture=true so Fullscreen ShaderGraphs
            // reconstruct upright world-space Y on Vulkan/Metal (SPEC V7 §4.1 & §5.2).
            Matrix4x4 expectedGpuProj = GL.GetGPUProjectionMatrix(cam.projectionMatrix, true);
            Matrix4x4 expectedInvVP = (expectedGpuProj * cam.worldToCameraMatrix).inverse;
            Matrix4x4 actualInvVP = Shader.GetGlobalMatrix("unity_MatrixInvVP");
            Matrix4x4 actualInvV = Shader.GetGlobalMatrix("unity_MatrixInvV");
            Matrix4x4 actualInvP = Shader.GetGlobalMatrix("unity_MatrixInvP");
            Assert.AreEqual(expectedInvVP.m00, actualInvVP.m00, 1e-3f, "unity_MatrixInvVP.m00 must match inverse flipped GPU VP");
            Assert.AreEqual(expectedInvVP.m11, actualInvVP.m11, 1e-3f, "unity_MatrixInvVP.m11 must match inverse flipped GPU VP");
            Assert.AreEqual(expectedInvVP.m23, actualInvVP.m23, 1e-3f, "unity_MatrixInvVP.m23 must match inverse flipped GPU VP");
            Assert.AreEqual(cam.worldToCameraMatrix.inverse.m23, actualInvV.m23, 1e-3f, "unity_MatrixInvV must match camera inverse view");
            Assert.AreEqual(expectedGpuProj.inverse.m00, actualInvP.m00, 1e-3f, "unity_MatrixInvP must match inverse flipped GPU projection");
            Assert.AreEqual(expectedGpuProj.inverse.m11, actualInvP.m11, 1e-3f, "unity_MatrixInvP.m11 must match inverse flipped GPU projection");

            // Verify upright world-space Y round-trip matching ComputeWorldSpacePosition(positionNDC, deviceDepth, UNITY_MATRIX_I_VP)
            Vector4 topWorld = new Vector4(0f, 1.5f, 0f, 1f);
            Vector4 topClip = (expectedGpuProj * cam.worldToCameraMatrix) * topWorld;
            Vector3 topNdc = new Vector3(topClip.x / topClip.w, topClip.y / topClip.w, topClip.z / topClip.w);
            Vector4 topReconstructedH = actualInvVP * new Vector4(topNdc.x, topNdc.y, topNdc.z, 1f);
            Vector3 topReconstructed = new Vector3(topReconstructedH.x / topReconstructedH.w, topReconstructedH.y / topReconstructedH.w, topReconstructedH.z / topReconstructedH.w);
            Assert.AreEqual(topWorld.y, topReconstructed.y, 1e-2f, $"Reconstructed world Y must be upright (+1.5), got {topReconstructed}");
            Assert.AreEqual(topWorld.z, topReconstructed.z, 1e-2f, $"Reconstructed world Z must match (0), got {topReconstructed}");

            // 4. Verify CoreBlit BLIT_DECODE_HDR octahedral cubemap pass compiles and executes cleanly (EntityLighting.hlsl include)
            var cube = Track(new Cubemap(4, TextureFormat.RGBA32, false));
            for (int f = 0; f < 6; f++)
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                        cube.SetPixel((CubemapFace)f, x, y, new Color(0.2f, 0.3f, 0.9f, 1f));
            cube.Apply();
            fsMat.EnableKeyword("BLIT_DECODE_HDR");
            fsMat.SetTexture("_BlitCubeTexture", cube);
            fsMat.SetVector("_BlitDecodeInstructions", new Vector4(1f, 1f, 0f, 0f));
            fsFeature.passIndex = 18; // BilinearCubeToOctahedralPadding
            cam.Render();
            var texCube = Track(ReadBack(rt));
            Color cCube = SampleCenter(texCube, 0.5f, 0.5f);
            Assert.Greater(cCube.b, 0.55f, $"CoreBlit BLIT_DECODE_HDR octahedral cubemap pass must compile and output blue cubemap, got {cCube}");
        }

        // =========================================================================================
        // V7 Regression 1: 2D Custom-Axis Y-Sorting (TransparencySortMode.CustomAxis)
        // =========================================================================================
        [UnityTest]
        public IEnumerator Gpu2D_V7_CustomAxisYSorting_DrawsUpperBehindLower()
        {
            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            r2d.transparencySortMode = TransparencySortMode.CustomAxis;
            r2d.transparencySortAxis = new Vector3(0f, 1f, 0f);
            CreatePipeline(r2d, hdr: false, shadows: false);

            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("V7_SortCam"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            // Unit verification of ApplyTransparencySortMode mapping
            var sortSettings = new SortingSettings(cam);
            Renderer2D.ApplyTransparencySortMode(r2d, cam, ref sortSettings);
            Assert.AreEqual(DistanceMetric.CustomAxis, sortSettings.distanceMetric, "CustomAxis mode must set DistanceMetric.CustomAxis");
            Assert.AreEqual(new Vector3(0f, 1f, 0f), sortSettings.customAxis, "CustomAxis mode must apply transparencySortAxis");

            // Two overlapping co-planar (z = 0) sprites on the same sortingLayer and sortingOrder:
            // Lower Y (red) is created FIRST; higher Y (blue) is created SECOND.
            // With customAxis = (0, 1, 0), higher Y must render BEHIND lower Y -> center overlap pixel must be RED.
            var whiteTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point });
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    whiteTex.SetPixel(x, y, Color.white);
            whiteTex.Apply();
            var sprite = Track(Sprite.Create(whiteTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 2f));
            var unlitMat = Track(new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")));

            var lowerGo = Track(new GameObject("LowerSprite_Red"));
            lowerGo.transform.position = new Vector3(0f, -0.35f, 0f);
            var lowerSr = lowerGo.AddComponent<SpriteRenderer>();
            lowerSr.sprite = sprite;
            lowerSr.sharedMaterial = unlitMat;
            lowerSr.color = new Color(0.95f, 0.1f, 0.1f, 1f);
            lowerSr.sortingOrder = 0;

            var upperGo = Track(new GameObject("UpperSprite_Blue"));
            upperGo.transform.position = new Vector3(0f, 0.35f, 0f);
            var upperSr = upperGo.AddComponent<SpriteRenderer>();
            upperSr.sprite = sprite;
            upperSr.sharedMaterial = unlitMat;
            upperSr.color = new Color(0.1f, 0.1f, 0.95f, 1f);
            upperSr.sortingOrder = 0;

            yield return null;
            cam.Render();
            var texPos = Track(ReadBack(rt));
            Color centerPos = SampleCenter(texPos, 0.5f, 0.5f);
            Assert.Greater(centerPos.r, 0.75f, $"With +Y custom sort axis, lower-Y red sprite must draw in front of upper-Y blue sprite, got {centerPos}");
            Assert.Less(centerPos.b, 0.25f, $"Upper-Y blue sprite must be occluded at overlap center, got {centerPos}");

            // Control: inverting custom sort axis to (0, -1, 0) reverses draw order -> blue sprite draws in front
            r2d.transparencySortAxis = new Vector3(0f, -1f, 0f);
            cam.Render();
            var texNeg = Track(ReadBack(rt));
            Color centerNeg = SampleCenter(texNeg, 0.5f, 0.5f);
            Assert.Greater(centerNeg.b, 0.75f, $"With -Y custom sort axis, upper-Y blue sprite must draw in front, got {centerNeg}");
            Assert.Less(centerNeg.r, 0.25f, $"With -Y custom sort axis, lower-Y red sprite must draw behind, got {centerNeg}");
        }

        // =========================================================================================
        // V7 Regression 2: Zero-Intensity AlphaBlend Sprite Light2D Contact Shadows & lightOrder
        // =========================================================================================
        [UnityTest]
        public IEnumerator Gpu2D_V7_ZeroIntensityAlphaBlendContactShadow_AndLightOrder()
        {
            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            r2d.lightBlendStyles[0] = new Light2DBlendStyle { name = "Multiply", blendMode = Light2DBlendStyle.BlendMode.Multiply };
            CreatePipeline(r2d, hdr: false, shadows: false);

            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("V7_ShadowLightCam"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var whiteTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point });
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    whiteTex.SetPixel(x, y, Color.white);
            whiteTex.Apply();
            var bgSprite = Track(Sprite.Create(whiteTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 0.5f));
            var cookieSprite = Track(Sprite.Create(whiteTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 2f));

            var groundGo = Track(new GameObject("GroundSprite"));
            var sr = groundGo.AddComponent<SpriteRenderer>();
            sr.sprite = bgSprite;
            sr.sharedMaterial = Track(new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")));

            // Global illumination light at lightOrder = 0
            var globalGo = Track(new GameObject("GlobalWhite"));
            var globalLight = globalGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = Color.white;
            globalLight.intensity = 1f;
            globalLight.blendStyleIndex = 0;
            globalLight.lightOrder = 0;

            // Zero-intensity AlphaBlend Sprite contact shadow light at lightOrder = 100
            var contactGo = Track(new GameObject("ContactShadowLight"));
            contactGo.transform.position = Vector3.zero;
            var contactLight = contactGo.AddComponent<Light2D>();
            contactLight.lightType = Light2D.LightType.Sprite;
            contactLight.lightCookieSprite = cookieSprite;
            contactLight.overlapOperation = Light2D.OverlapOperation.AlphaBlend;
            contactLight.color = Color.white;
            contactLight.intensity = 0f;
            contactLight.blendStyleIndex = 0;
            contactLight.lightOrder = 100;

            // Verify Version_2 migration guard preserves AlphaBlend when m_AlphaBlendOnOverlap == false
            contactLight.OnAfterDeserialize();
            Assert.AreEqual(Light2D.OverlapOperation.AlphaBlend, contactLight.overlapOperation,
                "Version_2 Light2D.OnAfterDeserialize must not overwrite OverlapOperation.AlphaBlend");

            yield return null;
            cam.Render();
            var texShadowed = Track(ReadBack(rt));
            Color centerDark = SampleCenter(texShadowed, 0.5f, 0.5f);
            Color cornerLit = SampleCenter(texShadowed, 0.08f, 0.08f);
            Assert.Greater(cornerLit.r, 0.80f, $"Outside contact shadow cookie must stay brightly lit by Global light, got {cornerLit}");
            Assert.Less(centerDark.r, 0.15f, $"Zero-intensity AlphaBlend Sprite Light2D (lightOrder=100) must darken center to black, got {centerDark}");

            // Control: disabling the contact shadow light restores center brightness to 1.0
            contactLight.enabled = false;
            cam.Render();
            var texControl = Track(ReadBack(rt));
            Color centerControl = SampleCenter(texControl, 0.5f, 0.5f);
            Assert.Greater(centerControl.r, 0.80f, $"Disabling contact shadow light must restore center brightness, got {centerControl}");
        }

        // =========================================================================================
        // V7 Regression 3: Packed MRT Shape-Light Keywords ([0, 3]) + Freeform Volumetric + Shader Time
        // =========================================================================================
        [UnityTest]
        public IEnumerator Gpu2D_V7_PackedMrtShapeLightKeywords_AndFreeformVolumetric()
        {
            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            r2d.lightBlendStyles[0] = new Light2DBlendStyle { name = "Multiply", blendMode = Light2DBlendStyle.BlendMode.Multiply };
            r2d.lightBlendStyles[3] = new Light2DBlendStyle { name = "Additive3", blendMode = Light2DBlendStyle.BlendMode.Additive };
            CreatePipeline(r2d, hdr: false, shadows: false);

            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("V7_MrtCam"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var whiteTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point });
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    whiteTex.SetPixel(x, y, Color.white);
            whiteTex.Apply();
            var bgSprite = Track(Sprite.Create(whiteTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 0.5f));

            var sprGo = Track(new GameObject("LitSprite"));
            var sr = sprGo.AddComponent<SpriteRenderer>();
            sr.sprite = bgSprite;
            sr.sharedMaterial = Track(new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")));

            // Non-contiguous active blend styles [0, 3]: style 0 (dim blue multiply) + style 3 (bright green additive).
            // Packed MRT binds SV_Target0 = style 0, SV_Target1 = style 3; Hidden/Light2D must use PACKED USE_SHAPE_LIGHT_TYPE_1
            // for style 3, while DrawRenderer2DPass binds _ShapeLightTexture3 and enables UNPACKED USE_SHAPE_LIGHT_TYPE_3.
            var g0Go = Track(new GameObject("GlobalStyle0"));
            var g0 = g0Go.AddComponent<Light2D>();
            g0.lightType = Light2D.LightType.Global;
            g0.blendStyleIndex = 0;
            g0.color = new Color(0.1f, 0.1f, 0.3f, 1f);
            g0.intensity = 1f;

            var g3Go = Track(new GameObject("GlobalStyle3"));
            var g3 = g3Go.AddComponent<Light2D>();
            g3.lightType = Light2D.LightType.Global;
            g3.blendStyleIndex = 3;
            g3.color = new Color(0f, 0.7f, 0f, 1f);
            g3.intensity = 1f;

            yield return null;
            cam.Render();
            var texMrt = Track(ReadBack(rt));
            Color cMrt = SampleCenter(texMrt, 0.5f, 0.5f);
            Assert.Greater(cMrt.g, 0.65f, $"Non-contiguous packed MRT style 3 additive green must reach _ShapeLightTexture3 with zero +1 shift, got {cMrt}");
            Assert.Greater(cMrt.b, 0.22f, $"Style 0 blue multiply must stay intact alongside packed style 3, got {cMrt}");

            // Add a volumetric Freeform Light2D (non-Point -> Blend SrcAlpha One) with red glow
            var volGo = Track(new GameObject("FreeformVolRed"));
            var vol = volGo.AddComponent<Light2D>();
            vol.lightType = Light2D.LightType.Freeform;
            vol.blendStyleIndex = 0;
            vol.color = new Color(1f, 0f, 0f, 1f);
            vol.intensity = 0.8f;
            vol.volumetricEnabled = true;
            vol.volumeIntensity = 0.75f;
            vol.shadowsEnabled = false;
            vol.shapeLightFalloffSize = 0.2f;
            vol.SetShapePath(new[]
            {
                new Vector3(-1f, -1f, 0f),
                new Vector3( 1f, -1f, 0f),
                new Vector3( 1f,  1f, 0f),
                new Vector3(-1f,  1f, 0f),
            });

            cam.Render();
            var texVol = Track(ReadBack(rt));
            Color cVol = SampleCenter(texVol, 0.5f, 0.5f);
            Assert.Greater(cVol.r, cMrt.r + 0.35f, $"Volumetric Freeform Light2D (Blend SrcAlpha One) must add red glow over scene, before={cMrt}, after={cVol}");

            // Verify deterministic shader time globals uploaded by SetShaderTimeValues
            Vector4 timeVec = Shader.GetGlobalVector("_Time");
            Vector4 timeParams = Shader.GetGlobalVector("_TimeParameters");
            Assert.AreEqual(timeVec.y, timeParams.x, 1e-3f, "_Time.y and _TimeParameters.x must be synchronized by SetShaderTimeValues");
            Assert.AreEqual(Mathf.Sin(timeParams.x), timeParams.y, 1e-3f, "_TimeParameters.y must equal sin(time)");
            Assert.AreEqual(Mathf.Cos(timeParams.x), timeParams.z, 1e-3f, "_TimeParameters.z must equal cos(time)");
        }

        // =========================================================================================
        // V7 Regression 4: Punctual Shadow Casting Keyword, Pixel-Readback Shadow & Deferred Anti-Double-SSAO
        // =========================================================================================
        [UnityTest]
        public IEnumerator Gpu3D_V7_PunctualShadowCastingKeyword_AndDeferredAntiDoubleSsao()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Deferred;
            var ssao = Track(ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>());
            ssao.Create();
            ssao.settings.Intensity = 2.5f;
            ssao.settings.Radius = 0.8f;
            ssao.settings.Falloff = 50f;
            rd.rendererFeatures.Add(ssao);
            var asset = CreatePipeline(rd, hdr: false, shadows: true);
            typeof(UniversalRenderPipelineAsset).GetField("m_AdditionalLightShadowsSupported", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(asset, true);
            asset.additionalLightsShadowmapResolution = 512;

            var rt = Track(new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.6f, 0.6f, 0.6f, 1f);

            var camGo = Track(new GameObject("V7_DefCam"));
            camGo.transform.position = new Vector3(0f, 0f, -4f);
            camGo.transform.LookAt(Vector3.zero);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            // Part A: Deferred anti-double-SSAO with a real L-corner occluder so SSAO is genuinely < 1.0 at the corner!
            var wallGo = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            wallGo.transform.position = Vector3.zero;
            wallGo.transform.localScale = new Vector3(8f, 8f, 1f);

            // Perpendicular protruding occluder cube on the left of center (right face at x = -0.15, z = [-2.5, 0.0])
            // creates a deep concave corner right at x = +0.05..+0.25 on the back wall where SSAO < 1.0.
            var occluderGo = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            occluderGo.transform.position = new Vector3(-0.9f, 0f, -1.25f);
            occluderGo.transform.localScale = new Vector3(1.5f, 6f, 2.5f);

            var litMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            litMat.SetColor("_BaseColor", Color.white);
            litMat.SetFloat("_Smoothness", 0f);
            litMat.SetFloat("_Metallic", 0f);
            wallGo.GetComponent<Renderer>().sharedMaterial = litMat;
            occluderGo.GetComponent<Renderer>().sharedMaterial = litMat;

            // Exercise the material-aware deferred resolve. The no-directional
            // fullscreen resolve has a separate global-texture control in
            // DeferredIndirectVisibility.
            var directional = Track(new GameObject("Indirect control")).AddComponent<Light>();
            directional.type = LightType.Directional;
            directional.intensity = 0.001f;

            // Control 1: Unoccluded material (bakedAO = 1.0) MUST darken at the concave corner when SSAO is active
            Shader.SetGlobalTexture("_CameraNormalsTexture", null);
            ssao.SetActive(false);
            yield return null;
            cam.Render();
            Assert.IsNotNull(Shader.GetGlobalTexture("_CameraNormalsTexture"),
                "Deferred mode must bind _CameraNormalsTexture to GBuffer2 even when SSAO is inactive");
            var texCtrlOff = Track(ReadBack(rt));

            ssao.SetActive(true);
            cam.Render();
            var texCtrlOn = Track(ReadBack(rt));

            // Find the strongest SSAO-darkened pixel just to the right of the occluder crease (u in [0.46, 0.62], v = 0.5)
            float bestDrop = 0f;
            float bestU = 0.52f;
            Color bestCtrlOff = Color.black, bestCtrlOn = Color.black;
            for (int step = 0; step <= 16; step++)
            {
                float u = 0.46f + step * 0.01f;
                Color cOff = SampleCenter(texCtrlOff, u, 0.5f);
                Color cOn = SampleCenter(texCtrlOn, u, 0.5f);
                float drop = cOff.r - cOn.r;
                if (drop > bestDrop)
                {
                    bestDrop = drop;
                    bestU = u;
                    bestCtrlOff = cOff;
                    bestCtrlOn = cOn;
                }
            }
            Assert.Greater(bestDrop, 0.03f,
                $"Control (bakedAO=1.0) must show real SSAO darkening at L-corner (bestDrop={bestDrop:F4} at u={bestU:F2}, off={bestCtrlOff}, on={bestCtrlOn})");

            // Test: With _OCCLUSIONMAP = 0.25 (bakedAO < corner ssao), anti-double-SSAO uses min(bakedAO, ssao) == bakedAO
            // so the corner must NOT double-darken like multiplicative bakedAO * ssao!
            var occTex = Track(new Texture2D(2, 2, TextureFormat.RGBA32, false));
            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 2; x++)
                    occTex.SetPixel(x, y, new Color(0.25f, 0.25f, 0.25f, 1f));
            occTex.Apply();
            litMat.EnableKeyword("_OCCLUSIONMAP");
            litMat.SetTexture("_OcclusionMap", occTex);
            litMat.SetFloat("_OcclusionStrength", 1f);

            ssao.SetActive(false);
            cam.Render();
            var texOccOff = Track(ReadBack(rt));
            Color cOccOff = SampleCenter(texOccOff, bestU, 0.5f);

            ssao.SetActive(true);
            cam.Render();
            var texOccOn = Track(ReadBack(rt));
            Color cOccOn = SampleCenter(texOccOn, bestU, 0.5f);

            float ctrlRatio = bestCtrlOn.r / Mathf.Max(0.001f, bestCtrlOff.r);
            float occRatio = cOccOn.r / Mathf.Max(0.001f, cOccOff.r);
            Assert.Greater(occRatio, ctrlRatio + 0.05f,
                $"Deferred _OCCLUSIONMAP (0.25) must not double-darken multiplicatively under SSAO: occRatio={occRatio:F3} (off={cOccOff}, on={cOccOn}) vs ctrlRatio={ctrlRatio:F3} (off={bestCtrlOff}, on={bestCtrlOn})");
            Assert.Greater(occRatio, 0.88f,
                $"Deferred _OCCLUSIONMAP (0.25) should retain near-100% of bakedAO when bakedAO < ssao: occRatio={occRatio:F3} (off={cOccOff}, on={cOccOn})");

            directional.enabled = false;

            // Part B: Punctual Point Shadow pixel-readback + _CASTING_PUNCTUAL_LIGHT_SHADOW cleanup + point face texel footprint
            ssao.SetActive(false);
            litMat.DisableKeyword("_OCCLUSIONMAP");
            litMat.SetTexture("_OcclusionMap", null);
            RenderSettings.ambientLight = new Color(0.02f, 0.02f, 0.02f, 1f);

            // Reposition cube as a shadow blocker between the point light and the center of the back wall
            occluderGo.transform.position = new Vector3(-0.3f, 0f, -1.6f);
            occluderGo.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            camGo.transform.position = new Vector3(1.6f, 0f, -3.6f);
            camGo.transform.LookAt(new Vector3(0f, 0f, 0f));

            var ptGo = Track(new GameObject("V7_PointLight"));
            ptGo.transform.position = new Vector3(-0.6f, 0f, -3.2f);
            var pt = ptGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1f, 0.9f, 0.8f, 1f);
            pt.intensity = 10f;
            pt.range = 16f;
            pt.shadows = LightShadows.Hard;
            pt.shadowStrength = 1f;
            pt.shadowBias = 0.05f;
            pt.shadowNormalBias = 0.4f;

            cam.Render();
            var texShadow = Track(ReadBack(rt));

            // Verify punctual shadow casting global keyword is cleaned up after shadow pass and the atlas texel footprint matches the point projection.
            Assert.IsFalse(Shader.IsKeywordEnabled("_CASTING_PUNCTUAL_LIGHT_SHADOW"),
                "_CASTING_PUNCTUAL_LIGHT_SHADOW must be disabled immediately after punctual shadow slice loop");
            Vector4 bias = Shader.GetGlobalVector("_ShadowBias");
            Assert.AreEqual((float)LightType.Point, bias.z, 1e-3f,
                $"Punctual point shadow slice must upload _ShadowBias.z == (float)LightType.Point (2), got {bias}");
            // URP 17.0 black-box control: six hard-shadow faces in a 512 atlas,
            // range 16, pipeline depth bias 1. Each 128 face includes a 4.13° guard.
            const float expectedDepthBias = -0.134351343f;
            Assert.AreEqual(expectedDepthBias, bias.x, 0.00001f, "Point face world-space depth bias");
            Assert.AreEqual(0f, bias.y, "Point faces do not use normal bias");

            // Shadow cast by blocker at (-0.3, 0, -1.6) from light at (-0.6, 0, -3.2) lands at (0, 0, 0) (screen center);
            // upper wall above blocker (u=0.5, v=0.82) is unshadowed lit wall!
            Color cShadowed = SampleCenter(texShadow, 0.50f, 0.50f);
            Color cLitWall = SampleCenter(texShadow, 0.50f, 0.82f);
            Assert.Greater(cLitWall.r, cShadowed.r + 0.12f,
                $"Point light shadow blocker must cast dark shadow on wall center ({cShadowed}) vs unshadowed lit wall ({cLitWall})");
        }

        // =========================================================================================
        // V7 Regression 5: Live ScriptableRenderer.rendererFeatures, Dynamic FullScreenPass Material Swap & Bloom _BLOOM_HQ
        // =========================================================================================
        [UnityTest]
        public IEnumerator Gpu3D_V7_LiveRendererFeatures_FullScreenMaterialSwap_AndBloomHQ()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            var fsFeature = Track(ScriptableObject.CreateInstance<FullScreenPassRendererFeature>());
            fsFeature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
            fsFeature.fetchColorBuffer = false;
            var blitShader = Shader.Find("Hidden/Universal/CoreBlit");
            Assert.IsNotNull(blitShader, "Hidden/Universal/CoreBlit shader must exist");

            Texture2D MakeTex(Color c)
            {
                var t = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false));
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                        t.SetPixel(x, y, c);
                t.Apply();
                return t;
            }

            var matRed = Track(new Material(blitShader));
            matRed.SetTexture("_BlitTexture", MakeTex(new Color(0.9f, 0.05f, 0.05f, 1f)));
            var matBlue = Track(new Material(blitShader));
            matBlue.SetTexture("_BlitTexture", MakeTex(new Color(0.05f, 0.1f, 0.9f, 1f)));

            fsFeature.passMaterial = matRed;
            fsFeature.passIndex = 0;
            fsFeature.Create();
            rd.rendererFeatures.Add(fsFeature);
            var asset = CreatePipeline(rd, hdr: true, shadows: false);

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("V7_LiveFeatCam"));
            camGo.transform.position = new Vector3(0f, 0f, -5f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            cam.allowHDR = true;
            var ucd = camGo.AddComponent<UniversalAdditionalCameraData>();
            ucd.renderPostProcessing = true;

            // 1. Verify ScriptableRenderer.rendererFeatures (NonPublic Instance) exposes the live list
            var renderer = asset.scriptableRenderer;
            var featProp = typeof(ScriptableRenderer).GetProperty("rendererFeatures", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(featProp, "ScriptableRenderer.rendererFeatures protected property must exist");
            var liveList = featProp.GetValue(renderer) as List<ScriptableRendererFeature>;
            Assert.IsNotNull(liveList, "ScriptableRenderer.rendererFeatures must return live List<ScriptableRendererFeature>");
            Assert.Contains(fsFeature, liveList, "Live rendererFeatures list must contain FullScreenPassRendererFeature");

            // Frame 1: initial red fullscreen material
            yield return null;
            cam.Render();
            var tex1 = Track(ReadBack(rt));
            Color c1 = SampleCenter(tex1, 0.5f, 0.5f);
            Assert.Greater(c1.r, 0.70f, $"Frame 1 initial red passMaterial must render red, got {c1}");

            // Frame 2: swap passMaterial dynamically on live feature -> must immediately render blue
            ((FullScreenPassRendererFeature)liveList[0]).passMaterial = matBlue;
            cam.Render();
            var tex2 = Track(ReadBack(rt));
            Color c2 = SampleCenter(tex2, 0.5f, 0.5f);
            Assert.Greater(c2.b, 0.70f, $"Frame 2 swapped blue passMaterial must take effect immediately, got {c2}");
            Assert.Less(c2.r, 0.25f, $"Frame 2 swapped blue passMaterial must not keep stale red material, got {c2}");

            // 2. Enable Bloom with highQualityFiltering = true -> BOTH Bloom material and UberPost material must enable _BLOOM_HQ
            fsFeature.SetActive(false);
            var volGo = Track(new GameObject("V7_BloomVol"));
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = Track(ScriptableObject.CreateInstance<VolumeProfile>());
            var bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(0.5f);
            bloom.intensity.Override(1.0f);
            bloom.scatter.Override(0.7f);
            bloom.highQualityFiltering.Override(true);
            vol.sharedProfile = profile;

            var brightGo = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            brightGo.transform.position = Vector3.zero;
            brightGo.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            var brightMat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            brightMat.SetColor("_BaseColor", new Color(4f, 4f, 4f, 1f));
            brightGo.GetComponent<Renderer>().sharedMaterial = brightMat;

            cam.Render();
            var bloomMat = renderer.BloomMaterialForDiagnostics;
            var uberMat = renderer.UberPostMaterialForDiagnostics;
            Assert.IsNotNull(bloomMat, "BloomMaterialForDiagnostics must be created when Bloom runs");
            Assert.IsNotNull(uberMat, "UberPostMaterialForDiagnostics must be created when Bloom runs");
            Assert.IsTrue(bloomMat.IsKeywordEnabled("_BLOOM_HQ"), "Hidden/Universal Render Pipeline/Bloom must enable _BLOOM_HQ when highQualityFiltering=true");
            Assert.IsTrue(uberMat.IsKeywordEnabled("_BLOOM_HQ"), "UberPost must enable _BLOOM_HQ when highQualityFiltering=true");
            var texBloom = Track(ReadBack(rt));
            Color halo = SampleCenter(texBloom, 0.25f, 0.5f);
            Assert.Greater(halo.r, 0.05f, $"Bloom HQ must spread glow halo outside bright center quad, got {halo}");
        }

        // =========================================================================================
        // V7 Regression 6: CameraData Forwarding, AfterRenderingPostProcessing at renderScale < 1,
        // and FullScreenPassRendererFeature CameraType Filtering
        // =========================================================================================
        [UnityTest]
        public IEnumerator Gpu3D_V7_CameraDataForwarding_And_AfterPostFullScreenAtRenderScale()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            var fsFeature = Track(ScriptableObject.CreateInstance<FullScreenPassRendererFeature>());
            fsFeature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.AfterRenderingPostProcessing;
            fsFeature.fetchColorBuffer = false;
            fsFeature.bindDepthStencilAttachment = true;

            var blitShader = Shader.Find("Hidden/Universal/CoreBlit");
            Assert.IsNotNull(blitShader, "Hidden/Universal/CoreBlit shader must exist");
            var redTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false));
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    redTex.SetPixel(x, y, new Color(0.92f, 0.05f, 0.05f, 1f));
            redTex.Apply();

            var matRed = Track(new Material(blitShader));
            matRed.SetTexture("_BlitTexture", redTex);
            fsFeature.passMaterial = matRed;
            fsFeature.passIndex = 0;
            fsFeature.Create();
            rd.rendererFeatures.Add(fsFeature);

            var asset = CreatePipeline(rd, hdr: true, shadows: false);
            asset.renderScale = 0.75f;

            var rt = Track(new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("V7_AfterPostScaleCam"));
            camGo.transform.position = new Vector3(0f, 0f, -5f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.02f, 1f);
            cam.targetTexture = rt;
            cam.allowHDR = true;
            var ucd = camGo.AddComponent<UniversalAdditionalCameraData>();
            ucd.renderPostProcessing = true;

            yield return null;

            // Control 1: CameraType.Reflection and CameraType.Preview MUST skip FullScreenPassRendererFeature
            cam.cameraType = CameraType.Reflection;
            cam.Render();
            var texRefl = Track(ReadBack(rt));
            Color cRefl = SampleCenter(texRefl, 0.5f, 0.5f);
            Assert.Less(cRefl.r, 0.15f,
                $"FullScreenPassRendererFeature must skip CameraType.Reflection (CameraData.cameraType forwarding), got {cRefl}");

            cam.cameraType = CameraType.Preview;
            cam.Render();
            var texPrev = Track(ReadBack(rt));
            Color cPrev = SampleCenter(texPrev, 0.5f, 0.5f);
            Assert.Less(cPrev.r, 0.15f,
                $"FullScreenPassRendererFeature must skip CameraType.Preview (CameraData.cameraType forwarding), got {cPrev}");

            // Control 2: CameraType.Game with renderScale = 0.75f and AfterRenderingPostProcessing MUST fill
            // the FULL unscaled 128x128 finalTarget (both center and top-right corner, zero L-shaped border!)
            cam.cameraType = CameraType.Game;
            cam.Render();
            var texGame = Track(ReadBack(rt));
            Color cCenter = SampleCenter(texGame, 0.5f, 0.5f);
            Color cCorner = SampleCenter(texGame, 0.92f, 0.92f);
            Assert.Greater(cCenter.r, 0.70f,
                $"AfterRenderingPostProcessing fullscreen pass must render red at center, got {cCenter}");
            Assert.Greater(cCorner.r, 0.70f,
                $"AfterRenderingPostProcessing fullscreen pass at renderScale=0.75 must cover full unscaled viewport at (0.92,0.92), got {cCorner}");
            Vector4 screenSize = Shader.GetGlobalVector("_ScreenSize");
            Assert.AreEqual(128f, screenSize.x, 0.5f, $"_ScreenSize.x after post-processing must be unscaled 128, got {screenSize}");
            Assert.AreEqual(128f, screenSize.y, 0.5f, $"_ScreenSize.y after post-processing must be unscaled 128, got {screenSize}");

            // Control 3: Verify CameraData forwards key fields & IsCameraProjectionMatrixFlipped honors SystemInfo.graphicsUVStartsAtTop
            var frameData = new ContextContainer();
            var uCamData = frameData.GetOrCreate<UniversalCameraData>();
            uCamData.Reset();
            uCamData.camera = cam;
            uCamData.baseCamera = cam;
            uCamData.cameraType = CameraType.SceneView;
            uCamData.backgroundColor = Color.cyan;
            uCamData.targetTexture = rt;
            uCamData.isTargetFlipped = true;
            uCamData.requiresDepthTexture = true;
            uCamData.requiresOpaqueTexture = true;
            uCamData.resolveFinalTarget = true;
            var cd = new CameraData(frameData);
            Assert.AreEqual(CameraType.SceneView, cd.cameraType);
            Assert.IsTrue(cd.isSceneViewCamera);
            Assert.IsFalse(cd.isPreviewCamera);
            Assert.AreSame(cam, cd.baseCamera);
            Assert.AreEqual(Color.cyan, cd.backgroundColor);
            Assert.IsTrue(cd.requiresDepthTexture);
            Assert.IsTrue(cd.requiresOpaqueTexture);
            Assert.IsTrue(cd.resolveFinalTarget);
            Assert.AreEqual(SystemInfo.graphicsUVStartsAtTop, cd.IsCameraProjectionMatrixFlipped());
        }

        // =========================================================================================
        // V7 Regression 7: Renderer2D respects asset.renderScale on intermediate target (no viewport crop)
        // =========================================================================================
        [UnityTest]
        public IEnumerator Gpu2D_V7_Renderer2D_RenderScale_CoversFullViewport()
        {
            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            var asset = CreatePipeline(r2d, hdr: false, shadows: false);
            asset.renderScale = 0.75f;

            var rt = Track(new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("V7_2DScaleCam"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var spriteTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false));
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    spriteTex.SetPixel(x, y, Color.white);
            spriteTex.Apply();
            var sprite = Track(Sprite.Create(spriteTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 1f));

            var spGo = Track(new GameObject("V7_FullGreenSprite"));
            spGo.transform.position = Vector3.zero;
            spGo.transform.localScale = new Vector3(2f, 2f, 1f);
            var sr = spGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(0.05f, 0.9f, 0.05f, 1f);
            var unlit2D = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (unlit2D != null)
                sr.sharedMaterial = Track(new Material(unlit2D));

            yield return null;
            cam.Render();
            var tex = Track(ReadBack(rt));
            Color cCenter = SampleCenter(tex, 0.5f, 0.5f);
            Color cTopRight = SampleCenter(tex, 0.92f, 0.92f);
            Assert.Greater(cCenter.g, 0.70f, $"2D sprite at renderScale=0.75 must fill center, got {cCenter}");
            Assert.Greater(cTopRight.g, 0.70f, $"2D sprite at renderScale=0.75 must fill top-right (0.92,0.92) without viewport mismatch crop, got {cTopRight}");
        }

        // =========================================================================================
        // V7 Regression 8: Base + Overlay camera stack honors asset.renderScale (1.5f and 0.75f)
        // =========================================================================================
        [UnityTest]
        public IEnumerator Gpu3D_V7_CameraStackOverlay_RespectsRenderScale_UpAndDown()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            var asset = CreatePipeline(rd, hdr: false, shadows: false);

            var rt = Track(new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            // Base camera clears to red, renders layer 0 only
            var baseGo = Track(new GameObject("V7_StackBaseCam"));
            baseGo.transform.position = new Vector3(0f, 0f, -5f);
            var baseCam = baseGo.AddComponent<Camera>();
            baseCam.clearFlags = CameraClearFlags.SolidColor;
            baseCam.backgroundColor = new Color(0.85f, 0.05f, 0.05f, 1f);
            baseCam.cullingMask = 1 << 0;
            baseCam.targetTexture = rt;
            var baseData = baseGo.AddComponent<UniversalAdditionalCameraData>();
            baseData.renderType = CameraRenderType.Base;

            // Overlay camera renders layer 5 (UI/Overlay layer) with a full-viewport green quad
            var overlayGo = Track(new GameObject("V7_StackOverlayCam"));
            overlayGo.transform.position = new Vector3(0f, 0f, -5f);
            var overlayCam = overlayGo.AddComponent<Camera>();
            overlayCam.orthographic = true;
            overlayCam.orthographicSize = 2f;
            overlayCam.cullingMask = 1 << 5;
            var overlayData = overlayGo.AddComponent<UniversalAdditionalCameraData>();
            overlayData.renderType = CameraRenderType.Overlay;
            baseData.cameraStack.Add(overlayCam);

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.layer = 5;
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(6f, 6f, 1f);
            var greenMat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            greenMat.SetColor("_BaseColor", new Color(0.05f, 0.90f, 0.05f, 1f));
            quad.GetComponent<MeshRenderer>().sharedMaterial = greenMat;

            yield return null;

            // 1. renderScale = 1.5f (upscaled intermediate RT 192x192 -> downscaled to 128x128):
            // Overlay must fill full 192x192 intermediateRT (not shrunk into bottom-left 128x128 quadrant!)
            asset.renderScale = 1.5f;
            baseCam.Render();
            var texUp = Track(ReadBack(rt));
            Color cUpCenter = SampleCenter(texUp, 0.5f, 0.5f);
            Color cUpTopRight = SampleCenter(texUp, 0.92f, 0.92f);
            Assert.Greater(cUpCenter.g, 0.70f, $"Overlay at renderScale=1.5 must fill center green, got {cUpCenter}");
            Assert.Greater(cUpTopRight.g, 0.70f, $"Overlay at renderScale=1.5 must fill top-right (0.92,0.92) without bottom-left shrink, got {cUpTopRight}");
            Assert.Less(cUpTopRight.r, 0.25f, $"Overlay at renderScale=1.5 must cover red base background at (0.92,0.92), got {cUpTopRight}");

            // 2. renderScale = 0.75f (downscaled intermediate RT 96x96 -> upscaled to 128x128)
            asset.renderScale = 0.75f;
            baseCam.Render();
            var texDown = Track(ReadBack(rt));
            Color cDownCenter = SampleCenter(texDown, 0.5f, 0.5f);
            Color cDownTopRight = SampleCenter(texDown, 0.92f, 0.92f);
            Assert.Greater(cDownCenter.g, 0.70f, $"Overlay at renderScale=0.75 must fill center green, got {cDownCenter}");
            Assert.Greater(cDownTopRight.g, 0.70f, $"Overlay at renderScale=0.75 must fill top-right (0.92,0.92), got {cDownTopRight}");

            // 3. Separate-renderer Renderer2D Overlay stacked on 3D UniversalRenderer Base at renderScale = 1.5f and 0.75f
            var r2dOverlay = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            var listField = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.Instance | BindingFlags.NonPublic);
            var renderersField = typeof(UniversalRenderPipelineAsset).GetField("m_Renderers", BindingFlags.Instance | BindingFlags.NonPublic);
            listField.SetValue(asset, new ScriptableRendererData[] { rd, r2dOverlay });
            renderersField?.SetValue(asset, null);
            overlayData.SetRenderer(1);

            quad.SetActive(false);
            var spTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false));
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    spTex.SetPixel(x, y, Color.white);
            spTex.Apply();
            var sp = Track(Sprite.Create(spTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 1f));
            var spGo = Track(new GameObject("V7_Overlay2DSprite"));
            spGo.layer = 5;
            spGo.transform.position = Vector3.zero;
            spGo.transform.localScale = new Vector3(2f, 2f, 1f);
            var sr = spGo.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = new Color(0.05f, 0.10f, 0.90f, 1f);
            var unlit2D = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (unlit2D != null)
                sr.sharedMaterial = Track(new Material(unlit2D));

            asset.renderScale = 1.5f;
            baseCam.Render();
            var tex2DUp = Track(ReadBack(rt));
            Color c2DUpCenter = SampleCenter(tex2DUp, 0.5f, 0.5f);
            Color c2DUpTopRight = SampleCenter(tex2DUp, 0.92f, 0.92f);
            Assert.Greater(c2DUpCenter.b, 0.70f, $"Separate Renderer2D overlay at renderScale=1.5 must fill center blue, got {c2DUpCenter}");
            Assert.Greater(c2DUpTopRight.b, 0.70f, $"Separate Renderer2D overlay at renderScale=1.5 must fill top-right (0.92,0.92), got {c2DUpTopRight}");

            asset.renderScale = 0.75f;
            baseCam.Render();
            var tex2DDown = Track(ReadBack(rt));
            Color c2DDownCenter = SampleCenter(tex2DDown, 0.5f, 0.5f);
            Color c2DDownTopRight = SampleCenter(tex2DDown, 0.92f, 0.92f);
            Assert.Greater(c2DDownCenter.b, 0.70f, $"Separate Renderer2D overlay at renderScale=0.75 must fill center blue, got {c2DDownCenter}");
            Assert.Greater(c2DDownTopRight.b, 0.70f, $"Separate Renderer2D overlay at renderScale=0.75 must fill top-right (0.92,0.92), got {c2DDownTopRight}");
        }

        private sealed class InjectScreenSpaceOcclusionPass : ScriptableRenderPass
        {
            public Texture OcclusionTexture;
            public bool LastRequiresOpaqueTexture;

            public InjectScreenSpaceOcclusionPass()
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingOpaques;
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                LastRequiresOpaqueTexture = renderingData.cameraData.requiresOpaqueTexture;
                var cmd = CommandBufferPool.Get("InjectScreenSpaceOcclusion");
                cmd.SetGlobalTexture("_ScreenSpaceOcclusionTexture", OcclusionTexture);
                cmd.SetGlobalVector("_AmbientOcclusionParam", new Vector4(1f, 0f, 0f, 1f));
                cmd.EnableShaderKeyword("_SCREEN_SPACE_OCCLUSION");
                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }

            public override void RecordRenderGraph(RenderGraphModule.RenderGraph renderGraph, ContextContainer frameData)
            {
                var camData = frameData.Get<UniversalCameraData>();
                LastRequiresOpaqueTexture = camData != null && camData.requiresOpaqueTexture;
                Shader.SetGlobalTexture("_ScreenSpaceOcclusionTexture", OcclusionTexture);
                Shader.SetGlobalVector("_AmbientOcclusionParam", new Vector4(1f, 0f, 0f, 1f));
                Shader.EnableKeyword("_SCREEN_SPACE_OCCLUSION");
            }
        }

        [UnityTest]
        public IEnumerator Gpu3D_ScaleBiasRt_And_NormalizedScreenSpaceUV_Orientation()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            var asset = CreatePipeline(rd, hdr: false, shadows: false);
            asset.msaaSampleCount = 1;
            asset.renderScale = 1f;

            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("ScreenUvCam"));
            camGo.transform.position = new Vector3(0f, 0f, -5f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            var uacd = camGo.AddComponent<UniversalAdditionalCameraData>();
            uacd.renderPostProcessing = false;

            var dirLight = Track(new GameObject("ScreenUvLight")).AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.5f;
            dirLight.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            yield return null;

            // 1. Rendering into a RenderTexture on top-down UV platforms uploads `_ScaleBiasRt = (-1, 1, -1, 1)`.
            cam.Render();
            Vector4 scaleBiasRt = Shader.GetGlobalVector("_ScaleBiasRt");
            Vector4 expectedRt = SystemInfo.graphicsUVStartsAtTop
                ? new Vector4(-1f, 1f, -1f, 1f)
                : new Vector4(1f, 0f, 1f, 1f);
            Assert.AreEqual(expectedRt, scaleBiasRt,
                $"_ScaleBiasRt when rendering into a RenderTexture must match {expectedRt}, got {scaleBiasRt}");

            // 2. Direct backbuffer (`renderIntoTexture == false`) uploads `_ScaleBiasRt = (1, 0, 1, 1)`.
            var cmd = new CommandBuffer { name = "ScaleBiasDirectCheck" };
            UniversalRenderPipeline.UploadCameraFrameGlobals(cmd, cam, 64, 64, renderIntoTexture: false);
            Graphics.ExecuteCommandBuffer(cmd);
            cmd.Dispose();
            Vector4 scaleBiasDirect = Shader.GetGlobalVector("_ScaleBiasRt");
            Assert.AreEqual(new Vector4(1f, 0f, 1f, 1f), scaleBiasDirect,
                $"_ScaleBiasRt for direct backbuffer render must be (1, 0, 1, 1), got {scaleBiasDirect}");

            // 3. Offscreen RT & direct backbuffer sampling of `_ScreenSpaceOcclusionTexture` via
            //    `GetNormalizedScreenSpaceUV` must both keep top bright (mask y>=2 = 1) and
            //    bottom dark (mask y<2 = 0) on top-down UV APIs (Metal / Vulkan).
            var maskTex = Track(new Texture2D(2, 4, TextureFormat.RGBA32, false));
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 2; x++)
                    maskTex.SetPixel(x, y, y >= 2 ? Color.white : Color.black);
            maskTex.filterMode = FilterMode.Point;
            maskTex.wrapMode = TextureWrapMode.Clamp;
            maskTex.Apply();

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(20f, 20f, 1f);
            var litMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            litMat.SetColor("_BaseColor", Color.white);
            litMat.SetFloat("_Smoothness", 0f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = litMat;

            var pass = new InjectScreenSpaceOcclusionPass { OcclusionTexture = maskTex };
            var oldAo = Shader.GetGlobalTexture("_ScreenSpaceOcclusionTexture");
            var oldParam = Shader.GetGlobalVector("_AmbientOcclusionParam");
            bool oldKw = Shader.IsKeywordEnabled("_SCREEN_SPACE_OCCLUSION");
            try
            {
                // 3a. Offscreen RT (`cam.targetTexture = rt`, `_ProjectionParams.x == -1`)
                asset.GetRenderer(0).EnqueuePass(pass);
                cam.Render();
                var snapRt = Track(ReadBack(rt));
                Color rtTop = SampleCenter(snapRt, 0.5f, 0.85f);
                Color rtBottom = SampleCenter(snapRt, 0.5f, 0.15f);
                Assert.Greater(rtTop.r, rtBottom.r + 0.15f,
                    $"Offscreen RT sampling of _ScreenSpaceOcclusionTexture via GetNormalizedScreenSpaceUV must keep top bright and bottom dark, got top={rtTop} bottom={rtBottom}");

                // 3b. Direct backbuffer (`cam.targetTexture = null`, `_ProjectionParams.x == +1`)
                cam.targetTexture = null;
                RenderPipelineManager.beginCameraRendering += EnqueueOnce;
                try
                {
                    yield return new WaitForEndOfFrame();
                    int sw = Mathf.Max(1, Screen.width);
                    int sh = Mathf.Max(1, Screen.height);
                    var screenTex = Track(new Texture2D(sw, sh, TextureFormat.RGBA32, false));
                    screenTex.ReadPixels(new Rect(0, 0, sw, sh), 0, 0);
                    screenTex.Apply();
                    Color scrTop = SampleCenter(screenTex, 0.5f, 0.85f);
                    Color scrBottom = SampleCenter(screenTex, 0.5f, 0.15f);
                    Assert.Greater(scrTop.r, scrBottom.r + 0.15f,
                        $"Direct backbuffer sampling of _ScreenSpaceOcclusionTexture via GetNormalizedScreenSpaceUV must keep top bright and bottom dark (not Y-inverted), got top={scrTop} bottom={scrBottom}");

                    // 4. Screen camera with `supportsCameraOpaqueTexture = true` must allocate a
                    //    sampleable intermediate RT (avoiding blitting from the unsampleable swapchain
                    //    backbuffer, which produced HalfGray) and copy rows upright into
                    //    `_CameraOpaqueTexture`: bright top half and dark bottom half.
                    asset.supportsCameraOpaqueTexture = true;
                    yield return new WaitForEndOfFrame();
                    var opaqueTex = Shader.GetGlobalTexture("_CameraOpaqueTexture") as RenderTexture;
                    Assert.IsNotNull(opaqueTex, "Direct backbuffer render with supportsCameraOpaqueTexture must populate _CameraOpaqueTexture");
                    var opaqueSnap = Track(ReadBack(opaqueTex));
                    Color opTop = SampleCenter(opaqueSnap, 0.5f, 0.85f);
                    Color opBottom = SampleCenter(opaqueSnap, 0.5f, 0.15f);
                    Assert.Greater(opTop.r, opBottom.r + 0.15f,
                        $"_CameraOpaqueTexture copied from direct backbuffer must keep top bright and bottom dark (not Y-inverted), got top={opTop} bottom={opBottom}");
                    Assert.IsTrue(pass.LastRequiresOpaqueTexture,
                        "CameraData.requiresOpaqueTexture must be true when pipeline supportsCameraOpaqueTexture is enabled and camera option uses pipeline settings.");

                    // 5. Control: CameraOverrideOption.Off must override asset.supportsCameraOpaqueTexture = true,
                    //    reporting requiresOpaqueTexture == false to render passes and skipping _CameraOpaqueTexture copy.
                    uacd.requiresColorOption = CameraOverrideOption.Off;
                    Shader.SetGlobalTexture("_CameraOpaqueTexture", Texture2D.blackTexture);
                    yield return new WaitForEndOfFrame();
                    Assert.IsFalse(pass.LastRequiresOpaqueTexture,
                        "CameraData.requiresOpaqueTexture must be false when camera requiresColorOption is Off, even if asset.supportsCameraOpaqueTexture is true.");
                    Assert.AreSame(Texture2D.blackTexture, Shader.GetGlobalTexture("_CameraOpaqueTexture"),
                        "CameraOverrideOption.Off must skip copying _CameraOpaqueTexture.");
                }
                finally
                {
                    RenderPipelineManager.beginCameraRendering -= EnqueueOnce;
                }
            }
            finally
            {
                if (!oldKw) Shader.DisableKeyword("_SCREEN_SPACE_OCCLUSION");
                Shader.SetGlobalTexture("_ScreenSpaceOcclusionTexture", oldAo);
                Shader.SetGlobalVector("_AmbientOcclusionParam", oldParam);
            }

            void EnqueueOnce(ScriptableRenderContext ctx, Camera c)
            {
                if (c == cam)
                    asset.GetRenderer(0).EnqueuePass(pass);
            }
        }
    }
}
