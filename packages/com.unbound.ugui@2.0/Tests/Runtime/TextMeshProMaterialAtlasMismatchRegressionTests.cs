// Clean-room Unbound TMP m_sharedMaterial / m_fontAsset atlas mismatch fallback
// and valid material preset preservation regression tests (MIT License)
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.UI;

namespace TMPro.Tests
{
    public class TextMeshProMaterialAtlasMismatchRegressionTests
    {
        private readonly List<UnityEngine.Object> m_Created = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            ShaderUtilities.GetShaderPropertyIDs();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = m_Created.Count - 1; i >= 0; i--)
            {
                if (m_Created[i] != null)
                    UnityEngine.Object.DestroyImmediate(m_Created[i]);
            }
            m_Created.Clear();
            TMP_MaterialManager.ClearMaterials();
        }

        private static void SetField(object target, string fieldName, object value)
        {
            Type t = target.GetType();
            while (t != null)
            {
                var fi = t.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (fi != null)
                {
                    fi.SetValue(target, value);
                    return;
                }
                t = t.BaseType;
            }
            Assert.Fail($"Expected field '{fieldName}' on {target.GetType().Name}");
        }

        private TMP_FontAsset CreateTestFont(string label, float gradientScale, out Texture2D atlas, out Material baseMat)
        {
            const int atlasSize = 128;
            atlas = new Texture2D(atlasSize, atlasSize, TextureFormat.Alpha8, false);
            atlas.name = label + "_Atlas";
            var pixels = new Color32[atlasSize * atlasSize];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, 180);
            atlas.SetPixels32(pixels);
            atlas.Apply(false, false);
            m_Created.Add(atlas);

            Shader shader = Shader.Find("TextMeshPro/Mobile/Distance Field")
                ?? Shader.Find("TextMeshPro/Distance Field")
                ?? Shader.Find("Hidden/Unbound/Tests/LegacyTmpSdfMobileUv2");
            Assert.IsNotNull(shader, "An SDF TMP shader must be available.");

            baseMat = new Material(shader);
            baseMat.name = label + "_BaseMat";
            baseMat.SetTexture(ShaderUtilities.ID_MainTex, atlas);
            if (baseMat.HasProperty(ShaderUtilities.ID_TextureWidth)) baseMat.SetFloat(ShaderUtilities.ID_TextureWidth, atlasSize);
            if (baseMat.HasProperty(ShaderUtilities.ID_TextureHeight)) baseMat.SetFloat(ShaderUtilities.ID_TextureHeight, atlasSize);
            if (baseMat.HasProperty(ShaderUtilities.ID_GradientScale)) baseMat.SetFloat(ShaderUtilities.ID_GradientScale, gradientScale);
            if (baseMat.HasProperty(ShaderUtilities.ID_ScaleRatio_A)) baseMat.SetFloat(ShaderUtilities.ID_ScaleRatio_A, 1f);
            m_Created.Add(baseMat);

            var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
            fa.name = label + "_Font";
            m_Created.Add(fa);

            fa.atlasTextures = new[] { atlas };
            SetField(fa, "m_AtlasTextureIndex", 0);
            SetField(fa, "m_AtlasWidth", atlasSize);
            SetField(fa, "m_AtlasHeight", atlasSize);
            SetField(fa, "m_AtlasPadding", 9);
            fa.material = baseMat;
            fa.faceInfo = new FaceInfo
            {
                familyName = "Test",
                pointSize = 64,
                scale = 1f,
                lineHeight = 64f,
                ascentLine = 52f,
                capLine = 44f,
                descentLine = -12f,
            };

            var glyphA = new Glyph(1u, new GlyphMetrics(40, 40, 4f, 44f, 48f), new GlyphRect(12, 12, 40, 40), 1f, 0);
            var glyphB = new Glyph(2u, new GlyphMetrics(40, 40, 4f, 44f, 48f), new GlyphRect(64, 12, 40, 40), 1f, 0);
            fa.glyphTable.Add(glyphA);
            fa.glyphTable.Add(glyphB);
            fa.characterTable.Add(new TMP_Character('A', fa, glyphA));
            fa.characterTable.Add(new TMP_Character('B', fa, glyphB));
            fa.ReadFontAssetDefinition();
            return fa;
        }

        [Test]
        public void TextMeshPro3D_MismatchedSharedMaterial_FallsBackToFontAssetMaterial()
        {
            var fontA = CreateTestFont("FontA", 9f, out var atlasA, out var matA);
            var fontB = CreateTestFont("FontB", 5f, out _, out var matB);

            // Simulate a prefab/scene deserialized with m_fontAsset = FontA while both
            // m_sharedMaterial and MeshRenderer.sharedMaterial still point to FontB's material.
            var go = new GameObject("TMP3D_Mismatch");
            go.SetActive(false);
            m_Created.Add(go);

            var tmp = go.AddComponent<TextMeshPro>();
            SetField(tmp, "m_fontAsset", fontA);
            SetField(tmp, "m_sharedMaterial", matB);
            SetField(tmp, "m_fontSharedMaterials", new[] { matB });
            tmp.renderer.sharedMaterial = matB;
            tmp.text = "AB";

            go.SetActive(true);

            Assert.AreSame(matA, tmp.fontSharedMaterial,
                "3D TextMeshPro Awake/LoadFontAsset must fall back to m_fontAsset.material when m_sharedMaterial atlas mismatches.");
            Assert.AreSame(matA, tmp.renderer.sharedMaterial,
                "3D TextMeshPro MeshRenderer.sharedMaterial must be updated to m_fontAsset.material on atlas mismatch.");
            Assert.AreSame(atlasA, tmp.renderer.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex));
            if (matA.HasProperty(ShaderUtilities.ID_GradientScale))
            {
                Assert.AreEqual(9f, tmp.renderer.sharedMaterial.GetFloat(ShaderUtilities.ID_GradientScale), 1e-4f,
                    "Fallback must use FontA's material (preserving FontA's SDF parameters), not a clone of FontB's material.");
            }

            tmp.ForceMeshUpdate(true, true);
            Assert.AreSame(matA, tmp.renderer.sharedMaterial);
            Assert.AreSame(matA, tmp.textInfo.meshInfo[0].material);
        }

        [Test]
        public void TextMeshPro3D_NullSharedMaterialWithStaleRendererMaterial_FallsBackToFontAssetMaterial()
        {
            var fontA = CreateTestFont("FontA_NullShared", 9f, out var atlasA, out var matA);
            var fontB = CreateTestFont("FontB_NullShared", 5f, out _, out var matB);

            var go = new GameObject("TMP3D_NullSharedMismatch");
            go.SetActive(false);
            m_Created.Add(go);

            var tmp = go.AddComponent<TextMeshPro>();
            SetField(tmp, "m_fontAsset", fontA);
            SetField(tmp, "m_sharedMaterial", null);
            tmp.renderer.sharedMaterial = matB;
            tmp.text = "AB";

            go.SetActive(true);

            Assert.AreSame(matA, tmp.fontSharedMaterial);
            Assert.AreSame(matA, tmp.renderer.sharedMaterial);
            Assert.AreSame(atlasA, tmp.renderer.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex));
        }

        [Test]
        public void TextMeshPro3D_ValidPresetSharingFontAtlas_IsPreserved()
        {
            var fontA = CreateTestFont("FontA_Preset", 9f, out var atlasA, out var matA);
            var presetA = new Material(matA);
            presetA.name = "FontA_OutlinePreset";
            if (presetA.HasProperty(ShaderUtilities.ID_FaceColor)) presetA.SetColor(ShaderUtilities.ID_FaceColor, Color.cyan);
            if (presetA.HasProperty(ShaderUtilities.ID_OutlineWidth)) presetA.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
            m_Created.Add(presetA);

            // Control 1: preset serialized on m_sharedMaterial and MeshRenderer.
            var go1 = new GameObject("TMP3D_ValidPreset_Shared");
            go1.SetActive(false);
            m_Created.Add(go1);
            var tmp1 = go1.AddComponent<TextMeshPro>();
            SetField(tmp1, "m_fontAsset", fontA);
            SetField(tmp1, "m_sharedMaterial", presetA);
            tmp1.renderer.sharedMaterial = presetA;
            tmp1.text = "AB";

            go1.SetActive(true);
            tmp1.UpdateFontAsset();
            tmp1.ForceMeshUpdate(true, true);

            Assert.AreSame(presetA, tmp1.fontSharedMaterial,
                "Valid material preset sharing m_fontAsset.atlasTexture must be preserved.");
            Assert.AreSame(presetA, tmp1.renderer.sharedMaterial);
            Assert.AreSame(atlasA, tmp1.renderer.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex));
            if (presetA.HasProperty(ShaderUtilities.ID_FaceColor))
                Assert.AreEqual(Color.cyan, tmp1.renderer.sharedMaterial.GetColor(ShaderUtilities.ID_FaceColor));

            // Control 2: preset serialized only on MeshRenderer.sharedMaterial (m_sharedMaterial == null).
            var go2 = new GameObject("TMP3D_ValidPreset_RendererOnly");
            go2.SetActive(false);
            m_Created.Add(go2);
            var tmp2 = go2.AddComponent<TextMeshPro>();
            SetField(tmp2, "m_fontAsset", fontA);
            SetField(tmp2, "m_sharedMaterial", null);
            tmp2.renderer.sharedMaterial = presetA;
            tmp2.text = "AB";

            go2.SetActive(true);
            tmp2.ForceMeshUpdate(true, true);

            Assert.AreSame(presetA, tmp2.fontSharedMaterial,
                "Valid preset on MeshRenderer.sharedMaterial must be adopted and preserved when m_sharedMaterial is null.");
            Assert.AreSame(presetA, tmp2.renderer.sharedMaterial);
        }

        [Test]
        public void TextMeshProUGUI_MismatchedSharedMaterial_FallsBackToFontAssetMaterial_AndPreservesValidPreset()
        {
            var fontA = CreateTestFont("FontA_UGUI", 9f, out var atlasA, out var matA);
            var fontB = CreateTestFont("FontB_UGUI", 5f, out _, out var matB);
            var presetA = new Material(matA);
            presetA.name = "FontA_UGUI_Preset";
            if (presetA.HasProperty(ShaderUtilities.ID_FaceColor)) presetA.SetColor(ShaderUtilities.ID_FaceColor, Color.yellow);
            m_Created.Add(presetA);

            var canvasGo = new GameObject("Canvas_Mismatch", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);

            // Mismatch case
            var uiGo = new GameObject("TMPUGUI_Mismatch", typeof(RectTransform), typeof(CanvasRenderer));
            uiGo.transform.SetParent(canvasGo.transform, false);
            uiGo.SetActive(false);
            var uiTmp = uiGo.AddComponent<TextMeshProUGUI>();
            SetField(uiTmp, "m_fontAsset", fontA);
            SetField(uiTmp, "m_sharedMaterial", matB);
            SetField(uiTmp, "m_baseMaterial", matB);
            uiTmp.text = "AB";

            uiGo.SetActive(true);
            uiTmp.ForceMeshUpdate(true, true);

            Assert.AreSame(matA, uiTmp.fontSharedMaterial,
                "TextMeshProUGUI must fall back to m_fontAsset.material when m_sharedMaterial atlas mismatches.");
            Assert.AreSame(matA, uiTmp.materialForRendering);
            Assert.AreSame(matA, uiTmp.textInfo.meshInfo[0].material);
            Assert.AreSame(matA, uiTmp.canvasRenderer.GetMaterial(0));
            Assert.AreSame(atlasA, uiTmp.canvasRenderer.GetMaterial(0).GetTexture(ShaderUtilities.ID_MainTex));

            // Control: valid preset sharing FontA's atlas is preserved
            var presetGo = new GameObject("TMPUGUI_Preset", typeof(RectTransform), typeof(CanvasRenderer));
            presetGo.transform.SetParent(canvasGo.transform, false);
            presetGo.SetActive(false);
            var presetTmp = presetGo.AddComponent<TextMeshProUGUI>();
            SetField(presetTmp, "m_fontAsset", fontA);
            SetField(presetTmp, "m_sharedMaterial", presetA);
            SetField(presetTmp, "m_baseMaterial", presetA);
            presetTmp.text = "AB";

            presetGo.SetActive(true);
            presetTmp.UpdateFontAsset();
            presetTmp.ForceMeshUpdate(true, true);

            Assert.AreSame(presetA, presetTmp.fontSharedMaterial,
                "TextMeshProUGUI must preserve valid material presets sharing m_fontAsset.atlasTexture.");
            Assert.AreSame(presetA, presetTmp.materialForRendering);
            Assert.AreSame(presetA, presetTmp.canvasRenderer.GetMaterial(0));
        }

        [Test]
        public void TextMeshPro_NullMainTexMaterial_AndInactiveForceMeshUpdate_FallBackToFontAssetMaterial()
        {
            var fontA = CreateTestFont("FontA_NullTex", 9f, out _, out var matA);
            var fontB = CreateTestFont("FontB_NullTex", 5f, out _, out var matB);

            var nullTexMat = new Material(matA);
            nullTexMat.name = "FontA_NullMainTex";
            nullTexMat.SetTexture(ShaderUtilities.ID_MainTex, null);
            m_Created.Add(nullTexMat);

            // Null _MainTex material must fall back to fontA.material.
            var go1 = new GameObject("TMP3D_NullMainTex");
            go1.SetActive(false);
            m_Created.Add(go1);
            var tmp1 = go1.AddComponent<TextMeshPro>();
            SetField(tmp1, "m_fontAsset", fontA);
            SetField(tmp1, "m_sharedMaterial", nullTexMat);
            tmp1.renderer.sharedMaterial = nullTexMat;
            tmp1.text = "AB";
            go1.SetActive(true);
            Assert.AreSame(matA, tmp1.fontSharedMaterial);
            Assert.AreSame(matA, tmp1.renderer.sharedMaterial);

            // Inactive GameObject where Awake has not fired: ForceMeshUpdate still corrects mismatched material.
            var go2 = new GameObject("TMP3D_InactiveMismatch");
            go2.SetActive(false);
            m_Created.Add(go2);
            var tmp2 = go2.AddComponent<TextMeshPro>();
            SetField(tmp2, "m_fontAsset", fontA);
            SetField(tmp2, "m_sharedMaterial", matB);
            tmp2.renderer.sharedMaterial = matB;
            tmp2.text = "AB";

            tmp2.ForceMeshUpdate(true, true);
            Assert.AreSame(matA, tmp2.fontSharedMaterial);
            Assert.AreSame(matA, tmp2.renderer.sharedMaterial);
        }

        [Test]
        public void TextMeshPro_EdgeCases_NullFontMaterial_DestroyedSharedMaterial_AndUguiBaseMaterialBeforeAwake()
        {
            var fontA = CreateTestFont("FontA_Edge", 9f, out var atlasA, out var matA);
            var fontB = CreateTestFont("FontB_Edge", 5f, out _, out var matB);

            // 1. Font with m_fontAsset.material == null and mismatched m_sharedMaterial:
            //    3D renderer falls back to TMP_MaterialManager.GetFallbackMaterial bound to atlasA.
            var fontNoMat = CreateTestFont("FontNoMat", 9f, out var atlasNoMat, out _);
            fontNoMat.material = null;
            var goNoMat = new GameObject("TMP3D_NullFontMat");
            goNoMat.SetActive(false);
            m_Created.Add(goNoMat);
            var tmpNoMat = goNoMat.AddComponent<TextMeshPro>();
            SetField(tmpNoMat, "m_fontAsset", fontNoMat);
            SetField(tmpNoMat, "m_sharedMaterial", matB);
            tmpNoMat.renderer.sharedMaterial = matB;
            tmpNoMat.text = "AB";
            goNoMat.SetActive(true);
            Assert.IsNotNull(tmpNoMat.renderer.sharedMaterial);
            Assert.AreSame(atlasNoMat, tmpNoMat.renderer.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex),
                "When m_fontAsset.material is null, 3D TextMeshPro must still bind fontA's atlas texture via fallback material.");

            // 2. Destroyed (pseudo-null) m_sharedMaterial falls back cleanly to m_baseMaterial preset / fontA.material.
            var presetA = new Material(matA);
            presetA.name = "FontA_BasePreset";
            m_Created.Add(presetA);

            var destroyedMat = new Material(matB);
            UnityEngine.Object.DestroyImmediate(destroyedMat);

            var canvasGo = new GameObject("Canvas_Edge", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);

            var uiDestroyedGo = new GameObject("TMPUGUI_DestroyedShared", typeof(RectTransform), typeof(CanvasRenderer));
            uiDestroyedGo.transform.SetParent(canvasGo.transform, false);
            uiDestroyedGo.SetActive(false);
            var uiDestroyed = uiDestroyedGo.AddComponent<TextMeshProUGUI>();
            SetField(uiDestroyed, "m_fontAsset", fontA);
            SetField(uiDestroyed, "m_sharedMaterial", destroyedMat);
            SetField(uiDestroyed, "m_baseMaterial", presetA);
            Assert.AreSame(presetA, uiDestroyed.materialForRendering,
                "Destroyed m_sharedMaterial must fall back to valid m_baseMaterial preset even before Awake.");

            uiDestroyedGo.SetActive(true);
            Assert.AreSame(presetA, uiDestroyed.fontSharedMaterial);
            Assert.AreSame(atlasA, uiDestroyed.fontSharedMaterial.GetTexture(ShaderUtilities.ID_MainTex));

            // 3. UGUI with m_sharedMaterial == null and valid m_baseMaterial preset checked before Awake.
            var uiBaseGo = new GameObject("TMPUGUI_NullSharedValidBase", typeof(RectTransform), typeof(CanvasRenderer));
            uiBaseGo.transform.SetParent(canvasGo.transform, false);
            uiBaseGo.SetActive(false);
            var uiBase = uiBaseGo.AddComponent<TextMeshProUGUI>();
            SetField(uiBase, "m_fontAsset", fontA);
            SetField(uiBase, "m_sharedMaterial", null);
            SetField(uiBase, "m_baseMaterial", presetA);
            Assert.AreSame(presetA, uiBase.materialForRendering,
                "materialForRendering must preserve a valid m_baseMaterial preset when m_sharedMaterial is null.");
        }

        [Test]
        public void TextMeshPro_LoadFontAssetAndMaterialResolution_ZeroAllocSteadyState()
        {
            var fontA = CreateTestFont("FontA_ZeroAlloc", 9f, out _, out var matA);
            var go = new GameObject("TMP3D_ZeroAlloc");
            m_Created.Add(go);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = fontA;
            tmp.fontSharedMaterial = matA;
            tmp.text = "AB";
            tmp.ForceMeshUpdate(true, true);
            tmp.UpdateFontAsset();

            var canvasGo = new GameObject("Canvas_ZeroAlloc", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var uiGo = new GameObject("TMPUGUI_ZeroAlloc", typeof(RectTransform), typeof(CanvasRenderer));
            uiGo.transform.SetParent(canvasGo.transform, false);
            var uiTmp = uiGo.AddComponent<TextMeshProUGUI>();
            uiTmp.font = fontA;
            uiTmp.fontSharedMaterial = matA;
            uiTmp.text = "AB";
            uiTmp.ForceMeshUpdate(true, true);
            uiTmp.UpdateFontAsset();
            _ = uiTmp.materialForRendering;

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++)
            {
                tmp.UpdateFontAsset();
                uiTmp.UpdateFontAsset();
                _ = uiTmp.materialForRendering;
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, alloc,
                $"Steady-state UpdateFontAsset() and materialForRendering must allocate 0 bytes (allocated {alloc} B).");
        }
    }
}
