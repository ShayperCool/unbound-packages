#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.U2D.PSD;
using UnityEditor.U2D.Sprites;
using UnityEngine;
#if ENABLE_2D_ANIMATION
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;
using UnityEditor.U2D.Animation;
#endif

namespace UnityEditor.U2D.PSD.RegressionTests
{
    public class PSDImporterVisualRegressionTests
    {
        private const string TempDir = "Assets/_PSDImporterRegressionTemp";
        private const string PsdImporterScriptGuid = "b2a9591990af98743ba3ff7cf1000886";

        private struct SyntheticLayer
        {
            public string Name;
            public int LayerId;
            public int Left;
            public int Top;
            public int Width;
            public int Height;
            public bool Visible;
            public int SectionDivider; // 0 = normal, 2 = closed group header, 3 = bounding divider
            public Func<int, int, Color32> PixelAt; // (x, y) in top-down layer coords
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(TempDir))
            {
                AssetDatabase.DeleteAsset(TempDir);
                if (Directory.Exists(TempDir))
                    Directory.Delete(TempDir, true);
                if (File.Exists(TempDir + ".meta"))
                    File.Delete(TempDir + ".meta");
                AssetDatabase.Refresh();
            }
        }

        [Test]
        public void Mosaic_TransparentLayerInteriorDoesNotTintAtlasMips()
        {
            Directory.CreateDirectory(TempDir);
            string path = TempDir + "/Window.psb";
            // An opaque border keeps the full rect. Its wide hole has a hidden RGB
            // payload well beyond the packer's edge dilation. One strip has alpha 1.
            var layers = new List<SyntheticLayer>
            {
                new SyntheticLayer
                {
                    Name = "Window", LayerId = 1, Width = 256, Height = 256, Visible = true,
                    PixelAt = (x, y) => x < 8 || y < 8 || x >= 248 || y >= 248
                        ? new Color32(16, 64, 192, 255)
                        : new Color32(211, 65, 19, (byte)(x < 16 ? 1 : 0))
                },
                new SyntheticLayer
                {
                    Name = "Swatch", LayerId = 2, Width = 16, Height = 16, Visible = true,
                    PixelAt = (x, y) => new Color32(42, 90, 15, 255)
                }
            };
            WritePsdV1(path, 256, 256, layers);
            File.WriteAllText(path + ".meta", $@"fileFormatVersion: 2
guid: dd1ab8d2976840238b0c96773cf29658
ScriptedImporter:
  serializedVersion: 2
  script: {{fileID: 11500000, guid: {PsdImporterScriptGuid}, type: 3}}
  textureImporterSettings:
    alphaSource: 1
    alphaIsTransparency: 0
    enableMipMap: 1
    isReadable: 1
    textureType: 8
    textureShape: 1
    spriteMode: 2
    spritePixelsToUnits: 100
  platformSettings:
  - name: DefaultTexturePlatform
    maxTextureSize: 1024
    textureFormat: 4
    textureCompression: 0
  mosaicLayers: 1
  characterMode: 0
  padding: 4
");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
            var sprite = sprites["Window"];
            Assert.AreEqual(new Vector2(256, 256), sprite.rect.size);
            var texture = sprite.texture;
            var pixels = texture.GetPixels32(0);
            var swatch = sprites["Swatch"].rect.center;
            Assert.AreEqual(new Color32(42, 90, 15, 255),
                pixels[(int)swatch.y * texture.width + (int)swatch.x]);
            Assert.Greater(texture.mipmapCount, 1);
            int x = (int)sprite.rect.x;
            int y = (int)sprite.rect.center.y;
            Assert.AreEqual(new Color32(16, 64, 192, 255), pixels[y * texture.width + x + 4]);
            Assert.AreEqual(new Color32(211, 65, 19, 1), pixels[y * texture.width + x + 12]);
            int center = (int)sprite.rect.center.x;
            Assert.AreEqual(default(Color32), pixels[y * texture.width + center]);
            var mip = texture.GetPixels32(1);
            Assert.AreEqual(default(Color32), mip[(y / 2) * (texture.width / 2) + center / 2]);
        }

        [Test]
        public void ManualMosaicSpriteRect_IsPreservedAndTracksMovedLayerAcrossRepack()
        {
            Directory.CreateDirectory(TempDir);
            string repackPath = TempDir + "/ManualSliceRepack.psb";
            string reslicePath = TempDir + "/ManualSliceReslice.psb";

            // BaseFrame (64x64): top half (PSD y < 32 = Unity y >= 32) BLUE, bottom half RED.
            // GiantBanner (128x96): YELLOW (forces mosaic repack relocation).
            // HiddenLayer (32x32): hidden in PSD (control: previously imported layer MUST be purged).
            var layers = new List<SyntheticLayer>
            {
                new SyntheticLayer
                {
                    Name = "GiantBanner",
                    LayerId = 103,
                    Left = 0,
                    Top = 0,
                    Width = 128,
                    Height = 96,
                    Visible = true,
                    PixelAt = (x, y) => new Color32(220, 190, 20, 255)
                },
                new SyntheticLayer
                {
                    Name = "BaseFrame",
                    LayerId = 101,
                    Left = 0,
                    Top = 0,
                    Width = 64,
                    Height = 64,
                    Visible = true,
                    PixelAt = (x, y) => y < 32 ? new Color32(20, 80, 240, 255) : new Color32(230, 40, 30, 255)
                },
                new SyntheticLayer
                {
                    Name = "HiddenLayer",
                    LayerId = 102,
                    Left = 64,
                    Top = 0,
                    Width = 32,
                    Height = 32,
                    Visible = false,
                    PixelAt = (x, y) => new Color32(30, 210, 60, 255)
                }
            };

            const string baseSpriteId = "10000000000000000000000000000101";
            const string hiddenSpriteId = "10000000000000000000000000000102";
            const string manualTopSpriteId = "87ca5f3a75ed541bf8eb906de0e8e1a2";

            WritePsdV1(repackPath, 128, 128, layers);
            File.WriteAllText(repackPath + ".meta", BuildManualSliceMeta("a1111111111111111111111111111101", baseSpriteId, hiddenSpriteId, manualTopSpriteId, resliceFromLayer: false));

            WritePsdV1(reslicePath, 128, 128, layers);
            File.WriteAllText(reslicePath + ".meta", BuildManualSliceMeta("a1111111111111111111111111111102", baseSpriteId, hiddenSpriteId, manualTopSpriteId, resliceFromLayer: true));

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1. Verify manual SpriteRect preservation + mosaic delta tracking + deleted-layer purge
            var allAssets = AssetDatabase.LoadAllAssetsAtPath(repackPath);
            var sprites = allAssets.OfType<Sprite>().ToDictionary(s => s.name);
            var tex = allAssets.OfType<Texture2D>().FirstOrDefault();
            Assert.IsNotNull(tex, "Packed mosaic texture must exist.");

            Assert.IsTrue(sprites.ContainsKey("BaseFrame"), "BaseFrame sprite must exist.");
            Assert.IsTrue(sprites.ContainsKey("GiantBanner"), "GiantBanner sprite must exist.");
            Assert.IsFalse(sprites.ContainsKey("HiddenLayer"), "Hidden PSD layer previously in m_PsdLayers must be purged.");
            Assert.IsTrue(sprites.ContainsKey("BaseFrame_Top"),
                "User-created manual SpriteRect 'BaseFrame_Top' must be preserved across mosaic repack.");

            Sprite topSprite = sprites["BaseFrame_Top"];
            Sprite bottomSprite = sprites["BaseFrame"];
            Assert.AreEqual(new GUID(manualTopSpriteId), topSprite.GetSpriteID(), "Manual SpriteRect must retain its exact spriteID.");
            Assert.AreEqual(32f, topSprite.rect.height, 0.5f, "Manual SpriteRect height must be preserved.");
            Assert.AreEqual(32f, bottomSprite.rect.height, 0.5f, "Edited BaseFrame SpriteRect height must be preserved.");

            // BaseFrame moved from oldMosaicPos (500, 500) to new packed coordinates inside the 256x256 atlas;
            // BaseFrame_Top MUST have shifted by the exact same delta to sample the BLUE top half of BaseFrame.
            Color topCenter = SampleSpriteCenter(tex, topSprite.rect);
            Color botCenter = SampleSpriteCenter(tex, bottomSprite.rect);
            Assert.Greater(topCenter.b, 0.7f, $"BaseFrame_Top must track BaseFrame's blue top half after repack (got {topCenter} at {topSprite.rect}).");
            Assert.Less(topCenter.r, 0.3f, $"BaseFrame_Top must not sample red/yellow pixels (got {topCenter} at {topSprite.rect}).");
            Assert.Greater(botCenter.r, 0.7f, $"BaseFrame must track its red bottom half after repack (got {botCenter} at {bottomSprite.rect}).");
            Assert.Less(botCenter.b, 0.3f, $"BaseFrame must not sample blue pixels (got {botCenter} at {bottomSprite.rect}).");

            // 2. Control: Automatic Reslice (m_ResliceFromLayer = true) must discard manual SpriteRects
            var reslicedSprites = AssetDatabase.LoadAllAssetsAtPath(reslicePath).OfType<Sprite>().ToDictionary(s => s.name);
            Assert.IsFalse(reslicedSprites.ContainsKey("BaseFrame_Top"),
                "Automatic Reslice (resliceFromLayer=1) must discard user-created manual SpriteRects.");
            Assert.AreEqual(64f, reslicedSprites["BaseFrame"].rect.height, 0.5f,
                "Automatic Reslice must reset BaseFrame rect to full layer bounds.");
        }

#if ENABLE_2D_ANIMATION
        [Test]
        public void CharacterMode_MultiLabelSpriteCategories_ConsolidateToSingleCategoryGameObject()
        {
            Directory.CreateDirectory(TempDir);
            string assetPath = TempDir + "/CategorizedCharacter.psb";

            var layers = new List<SyntheticLayer>
            {
                new SyntheticLayer { Name = "head", LayerId = 10, Left = 16, Top = 16, Width = 32, Height = 32, Visible = true, PixelAt = (x, y) => new Color32(240, 200, 170, 255) },
                new SyntheticLayer { Name = "eye L", LayerId = 20, Visible = true, SectionDivider = 2 },
                new SyntheticLayer { Name = "eye L closed", LayerId = 21, Left = 20, Top = 22, Width = 10, Height = 8, Visible = true, PixelAt = (x, y) => new Color32(40, 40, 40, 255) },
                new SyntheticLayer { Name = "eye L open", LayerId = 22, Left = 20, Top = 20, Width = 10, Height = 12, Visible = true, PixelAt = (x, y) => new Color32(255, 255, 255, 255) },
                new SyntheticLayer { Name = "</Layer group>", LayerId = 23, Visible = true, SectionDivider = 3 },
                new SyntheticLayer { Name = "mouth", LayerId = 30, Visible = true, SectionDivider = 2 },
                new SyntheticLayer { Name = "mouth open", LayerId = 31, Left = 22, Top = 36, Width = 14, Height = 8, Visible = true, PixelAt = (x, y) => new Color32(180, 40, 40, 255) },
                new SyntheticLayer { Name = "mouth teeth", LayerId = 32, Left = 22, Top = 36, Width = 14, Height = 8, Visible = true, PixelAt = (x, y) => new Color32(240, 240, 240, 255) },
                new SyntheticLayer { Name = "mouth normal", LayerId = 33, Left = 22, Top = 36, Width = 14, Height = 8, Visible = true, PixelAt = (x, y) => new Color32(120, 50, 50, 255) },
                new SyntheticLayer { Name = "</Layer group>", LayerId = 34, Visible = true, SectionDivider = 3 },
                new SyntheticLayer { Name = "scarf", LayerId = 40, Left = 12, Top = 48, Width = 40, Height = 12, Visible = true, PixelAt = (x, y) => new Color32(50, 110, 220, 255) }
            };

            WritePsdV1(assetPath, 64, 64, layers);
            File.WriteAllText(assetPath + ".meta", BuildCategorizedCharacterMeta("a2222222222222222222222222222201"));

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var allAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            var prefab = AssetDatabase.LoadMainAssetAtPath(assetPath) as GameObject;
            Assert.IsNotNull(prefab, "Character mode must produce a root prefab GameObject.");

            var libAsset = allAssets.OfType<SpriteLibraryAsset>().FirstOrDefault();
            Assert.IsNotNull(libAsset, "Populated m_SpriteCategoryList must generate a SpriteLibraryAsset.");
            Assert.AreEqual(7, allAssets.OfType<Sprite>().Count(), "All 7 individual Sprite sub-assets must remain present.");

            // Consolidated category GameObjects MUST exist; secondary per-label GameObjects MUST NOT exist
            Transform headTr = prefab.transform.Find("head");
            Transform eyeTr = prefab.transform.Find("eye L");
            Transform mouthTr = prefab.transform.Find("mouth");
            Transform scarfTr = prefab.transform.Find("scarf");

            Assert.IsNotNull(headTr, "Category 'head' GameObject must exist.");
            Assert.IsNotNull(eyeTr, "Multi-label category 'eye L' must consolidate into a single GameObject named 'eye L'.");
            Assert.IsNotNull(mouthTr, "Multi-label category 'mouth' must consolidate into a single GameObject named 'mouth'.");
            Assert.IsNotNull(scarfTr, "Uncategorized layer 'scarf' must still produce its own GameObject.");

            Assert.IsNull(prefab.transform.Find("eye L closed"), "Label 'eye L closed' must not create a separate GameObject.");
            Assert.IsNull(prefab.transform.Find("eye L open"), "Label 'eye L open' must not create a separate GameObject.");
            Assert.IsNull(prefab.transform.Find("mouth open"), "Label 'mouth open' must not create a separate GameObject.");
            Assert.IsNull(prefab.transform.Find("mouth teeth"), "Label 'mouth teeth' must not create a separate GameObject.");
            Assert.IsNull(prefab.transform.Find("mouth normal"), "Label 'mouth normal' must not create a separate GameObject.");

            var eyeSr = eyeTr.GetComponent<SpriteRenderer>();
            var eyeResolver = eyeTr.GetComponent<SpriteResolver>();
            Assert.IsNotNull(eyeSr);
            Assert.IsNotNull(eyeResolver, "'eye L' GameObject must have a SpriteResolver.");
            Assert.AreEqual("eye L", eyeResolver.GetCategory());
            Assert.AreEqual("eye L closed", eyeResolver.GetLabel());

            var mouthSr = mouthTr.GetComponent<SpriteRenderer>();
            var mouthResolver = mouthTr.GetComponent<SpriteResolver>();
            Assert.IsNotNull(mouthSr);
            Assert.IsNotNull(mouthResolver, "'mouth' GameObject must have a SpriteResolver.");
            Assert.AreEqual("mouth", mouthResolver.GetCategory());
            Assert.AreEqual("mouth open", mouthResolver.GetLabel());

            Assert.IsNull(scarfTr.GetComponent<SpriteResolver>(), "Uncategorized 'scarf' must not have a SpriteResolver.");

            // Verify runtime Sprite Swap via SpriteResolver on an instantiated copy
            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var instEyeResolver = instance.transform.Find("eye L").GetComponent<SpriteResolver>();
                var instEyeSr = instance.transform.Find("eye L").GetComponent<SpriteRenderer>();
                Assert.IsTrue(instEyeResolver.SetCategoryAndLabel("eye L", "eye L open"));
                Assert.AreEqual("eye L open", instEyeSr.sprite.name);

                var instMouthResolver = instance.transform.Find("mouth").GetComponent<SpriteResolver>();
                var instMouthSr = instance.transform.Find("mouth").GetComponent<SpriteRenderer>();
                Assert.IsTrue(instMouthResolver.SetCategoryAndLabel("mouth", "mouth normal"));
                Assert.AreEqual("mouth normal", instMouthSr.sprite.name);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }

            // SpriteLibraryAsset must match the asset stem (not "assetStem SpriteLibrary")
            Assert.AreEqual("CategorizedCharacter", libAsset.name,
                "Generated SpriteLibraryAsset must be named after the asset stem.");
        }

        [Test]
        public void CyclicBoneParents_DoNotLeavePrefabObjectsBehind()
        {
            Directory.CreateDirectory(TempDir);
            string path = TempDir + "/InvalidChain.psb";
            string source = AssetDatabase.GUIDToAssetPath("7b0edca35e0b405dad7bb67ff5ecea90");
            File.Copy(source, path);
            string meta = File.ReadAllText(source + ".meta")
                .Replace("7b0edca35e0b405dad7bb67ff5ecea90", "d1f23106e90541fe874f1db92f829fed")
                .Replace("name: Base", "name: InvalidChainRoot")
                .Replace("parentId: 0", "parentId: 2");
            File.WriteAllText(path + ".meta", meta);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                Assert.IsNull(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                Assert.IsFalse(Resources.FindObjectsOfTypeAll<GameObject>()
                    .Any(go => go.name == "InvalidChainRoot"), "A rejected rig leaked a bone GameObject.");
            }
        }

        private static void Exact(float expected, float actual, string field)
        {
            Assert.AreEqual(BitConverter.SingleToInt32Bits(expected), BitConverter.SingleToInt32Bits(actual),
                $"{field} expected {expected:R}, got {actual:R}");
        }

        private static void CheckBone(Transform root, string path, float x, float y,
            float zRotation, float wRotation, float scale)
        {
            Transform bone = root.Find(path);
            Assert.IsNotNull(bone, path);
            Vector3 position = bone.localPosition;
            Quaternion rotation = bone.localRotation;
            Vector3 localScale = bone.localScale;
            Exact(x, position.x, path + ".localPosition.x");
            Exact(y, position.y, path + ".localPosition.y");
            Exact(0f, position.z, path + ".localPosition.z");
            Exact(0f, rotation.x, path + ".localRotation.x");
            Exact(0f, rotation.y, path + ".localRotation.y");
            Exact(zRotation, rotation.z, path + ".localRotation.z");
            Exact(wRotation, rotation.w, path + ".localRotation.w");
            Exact(scale, localScale.x, path + ".localScale.x");
            Exact(scale, localScale.y, path + ".localScale.y");
            Exact(1f, localScale.z, path + ".localScale.z");
        }

        // PSD Importer 9.1.3 on Unbound, 8 pixels per unit, bottom-center pivot.
        // The synthetic layer has two independent chains and a forward parent reference.
        [Test]
        public void RotatedChain_ImportPreservesExactLocalPose()
        {
            string path = AssetDatabase.GUIDToAssetPath("7b0edca35e0b405dad7bb67ff5ecea90");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, "RotatedChain.psb must import as a character prefab.");
            Transform root = prefab.transform;
            CheckBone(root, "Anchor", 0.375f, 0.75f, 0f, 1f, 1f);
            CheckBone(root, "Anchor/Level", 0.25f, 0.375f, 0f, 1f, 1f);
            CheckBone(root, "Base", -0.125f, 0.25f, 0.7071068f, 0.7071068f, 1f);
            CheckBone(root, "Base/Hinge", 0.125f, -0.25f, 0.32556814f, 0.945518553f, 0.999999762f);
            CheckBone(root, "Base/Hinge/Wrist", 0.25f, 0f, -0.902585268f, 0.4305111f, 1f);
            CheckBone(root, "Base/Hinge/Wrist/Tip", 0f, 0.125f, 0.19936794f, 0.9799247f, 1.00000024f);
            CheckBone(root, "Base/Hinge/Branch", -0.125f, 0.375f, -0.4305111f, 0.902585268f, 1f);
            CheckBone(root, "Base/Late", 0.5f, 0.125f, 0.398749083f, 0.9170601f, 0.999999762f);
            CheckBone(root, "Base/Late/Early", 0.375f, 0.5f, 0f, 1f, 0.9999999f);
        }

        [Test]
        public void CharacterMode_BonesUnderMaxTextureSizeDownscale_UseDocumentPpuAndDeduplicateNames()
        {
            Directory.CreateDirectory(TempDir);
            string assetPath = TempDir + "/DownscaledRig.psb";

            // Two 128x128 layers force a >=256px mosaic atlas; setting Default maxTextureSize=128
            // produces defScale = 0.5 while document space stays 256x256 at 100 PPU.
            var layers = new List<SyntheticLayer>
            {
                new SyntheticLayer { Name = "Hero", LayerId = 10, Left = 0, Top = 0, Width = 128, Height = 128, Visible = true, PixelAt = (x, y) => new Color32(200, 90, 60, 255) },
                new SyntheticLayer { Name = "Arm", LayerId = 11, Left = 128, Top = 0, Width = 128, Height = 128, Visible = true, PixelAt = (x, y) => new Color32(60, 140, 220, 255) }
            };

            WritePsdV1(assetPath, 256, 256, layers);
            File.WriteAllText(assetPath + ".meta", BuildDownscaledRigMeta("a4444444444444444444444444444401"));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var tex = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Texture2D>().FirstOrDefault();
            Assert.IsNotNull(tex);
            Assert.LessOrEqual(Math.Max(tex.width, tex.height), 128, "Texture must be downscaled to maxTextureSize=128.");

            var prefab = AssetDatabase.LoadMainAssetAtPath(assetPath) as GameObject;
            Assert.IsNotNull(prefab, "Character mode must generate root prefab GameObject.");

            // Sprite "Hero" + colliding root bone "Hero_1" + colliding child bone "Hero_2"
            Transform spriteHero = prefab.transform.Find("Hero");
            Transform rootBone = prefab.transform.Find("Hero_1");
            Assert.IsNotNull(spriteHero, "Sprite GameObject 'Hero' must exist.");
            Assert.IsNotNull(rootBone, "Colliding root bone must be deduplicated to 'Hero_1'.");
            Transform childBone = rootBone.Find("Hero_2");
            Assert.IsNotNull(childBone, "Colliding child bone must be deduplicated to 'Hero_2'.");

            // Document pivot is BottomCenter (alignment=7 -> x=1.28, y=0) for 256x256 @ 100 PPU.
            // Bone positions MUST use document space / ppu (NOT multiplied by defScale = 0.5).
            Assert.AreEqual(1.00f - 1.28f, rootBone.localPosition.x, 1e-3f, "Root bone X must use document PPU, not downscaled atlas defScale.");
            Assert.AreEqual(0.50f, rootBone.localPosition.y, 1e-3f, "Root bone Y must use document PPU, not downscaled atlas defScale.");
            Assert.AreEqual(0.20f, childBone.localPosition.x, 1e-3f, "Child bone X must use document PPU, not downscaled atlas defScale.");
            Assert.AreEqual(0.10f, childBone.localPosition.y, 1e-3f, "Child bone Y must use document PPU, not downscaled atlas defScale.");

            // Generated bone GameObjects must carry only a Transform (no spurious Bone component)
            var rootComponents = rootBone.GetComponents<Component>();
            var childComponents = childBone.GetComponents<Component>();
            Assert.AreEqual(1, rootComponents.Length, "Root bone GameObject must contain only a Transform component.");
            Assert.AreEqual(1, childComponents.Length, "Child bone GameObject must contain only a Transform component.");
            Assert.IsInstanceOf<Transform>(rootComponents[0], "Root bone's sole component must be Transform.");
            Assert.IsInstanceOf<Transform>(childComponents[0], "Child bone's sole component must be Transform.");
            Assert.IsNull(rootBone.GetComponent("Bone"), "Root bone GameObject must not attach a Bone component.");
            Assert.IsNull(childBone.GetComponent("Bone"), "Child bone GameObject must not attach a Bone component.");

            // Verify every GameObject in the prefab hierarchy has a unique name (no uniqueness violations)
            var allNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var tr in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (tr == prefab.transform)
                    continue;
                Assert.IsTrue(allNames.Add(tr.name), $"Duplicate GameObject name '{tr.name}' in prefab hierarchy.");
            }
        }
#endif

        [Test]
        public void NonCustomSpriteAlignment_ResolvesCanonicalPivot_InImportAndDataProvider()
        {
            Directory.CreateDirectory(TempDir);
            string assetPath = TempDir + "/AlignmentPivot.psb";

            var layers = new List<SyntheticLayer>
            {
                new SyntheticLayer { Name = "CenterSprite", LayerId = 1, Left = 0, Top = 0, Width = 32, Height = 32, Visible = true, PixelAt = (x, y) => new Color32(220, 50, 50, 255) },
                new SyntheticLayer { Name = "TopLeftSprite", LayerId = 2, Left = 32, Top = 0, Width = 32, Height = 32, Visible = true, PixelAt = (x, y) => new Color32(50, 220, 50, 255) },
                new SyntheticLayer { Name = "CustomSprite", LayerId = 3, Left = 0, Top = 32, Width = 32, Height = 32, Visible = true, PixelAt = (x, y) => new Color32(50, 50, 220, 255) }
            };

            WritePsdV1(assetPath, 64, 64, layers);
            File.WriteAllText(assetPath + ".meta", BuildAlignmentPivotMeta("a3333333333333333333333333333301"));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToDictionary(s => s.name);
            Assert.AreEqual(3, sprites.Count);

            // Imported Sprite.pivot is in pixel space (pivotNormalized * rect.size)
            Vector2 centerNorm = sprites["CenterSprite"].pivot / sprites["CenterSprite"].rect.size;
            Vector2 topLeftNorm = sprites["TopLeftSprite"].pivot / sprites["TopLeftSprite"].rect.size;
            Vector2 customNorm = sprites["CustomSprite"].pivot / sprites["CustomSprite"].rect.size;

            Assert.AreEqual(0.5f, centerNorm.x, 1e-3f, "Center alignment must resolve to pivot X=0.5 even when serialized pivot was (0,0).");
            Assert.AreEqual(0.5f, centerNorm.y, 1e-3f, "Center alignment must resolve to pivot Y=0.5 even when serialized pivot was (0,0).");
            Assert.AreEqual(0.0f, topLeftNorm.x, 1e-3f, "TopLeft alignment must resolve to pivot X=0.0.");
            Assert.AreEqual(1.0f, topLeftNorm.y, 1e-3f, "TopLeft alignment must resolve to pivot Y=1.0.");
            // Control: Custom alignment (9) must preserve explicit custom pivot (0.25, 0.75)
            Assert.AreEqual(0.25f, customNorm.x, 1e-3f, "Custom alignment control must preserve custom pivot X=0.25.");
            Assert.AreEqual(0.75f, customNorm.y, 1e-3f, "Custom alignment control must preserve custom pivot Y=0.75.");

            // ISpriteEditorDataProvider.GetSpriteRects() must also expose canonicalized pivots
            var importer = AssetImporter.GetAtPath(assetPath) as PSDImporter;
            Assert.IsNotNull(importer);
            var dp = (ISpriteEditorDataProvider)importer;
            dp.InitSpriteEditorDataProvider();
            var rects = dp.GetSpriteRects().ToDictionary(r => r.name);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), rects["CenterSprite"].pivot);
            Assert.AreEqual(new Vector2(0.0f, 1.0f), rects["TopLeftSprite"].pivot);
            Assert.AreEqual(new Vector2(0.25f, 0.75f), rects["CustomSprite"].pivot);
        }

        [Test]
        public void SteadyStateProviderAndPropertyQueries_AllocateZeroBytes()
        {
            Directory.CreateDirectory(TempDir);
            string assetPath = TempDir + "/ZeroAllocQuery.psb";

            var layers = new List<SyntheticLayer>
            {
                new SyntheticLayer { Name = "Body", LayerId = 1, Left = 0, Top = 0, Width = 32, Height = 32, Visible = true, PixelAt = (x, y) => new Color32(180, 180, 180, 255) }
            };
            WritePsdV1(assetPath, 32, 32, layers);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(assetPath) as PSDImporter;
            Assert.IsNotNull(importer);
            var dp = (ISpriteEditorDataProvider)importer;
            dp.InitSpriteEditorDataProvider();

            Type spriteRectType = typeof(ISpriteEditorDataProvider);
            Type textureDataType = typeof(ITextureDataProvider);

            // Warm up JIT & internal caches
            for (int i = 0; i < 16; i++)
            {
                _ = dp.HasDataProvider(spriteRectType);
                _ = dp.HasDataProvider(textureDataType);
                _ = importer.spriteImportMode;
                _ = importer.useMosaicMode;
                _ = importer.useCharacterMode;
                _ = importer.spritePixelsPerUnit;
                _ = importer.textureType;
                _ = importer.filterMode;
                _ = importer.wrapMode;
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            bool accum = false;
            float ppuSum = 0f;
            for (int i = 0; i < 1000; i++)
            {
                accum ^= dp.HasDataProvider(spriteRectType);
                accum ^= dp.HasDataProvider(textureDataType);
                accum ^= importer.useMosaicMode;
                accum ^= importer.useCharacterMode;
                ppuSum += importer.spritePixelsPerUnit;
                if (importer.spriteImportMode == SpriteImportMode.Multiple &&
                    importer.textureType == TextureImporterType.Sprite &&
                    importer.filterMode == FilterMode.Bilinear &&
                    importer.wrapMode == TextureWrapMode.Clamp)
                {
                    accum = !accum;
                }
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.Greater(ppuSum, 0f);
            Assert.AreEqual(0L, allocated, $"Steady-state PSDImporter/ISpriteEditorDataProvider queries must allocate 0 B (got {allocated} B, accum={accum}).");
        }

        [Test]
        public void PSDImporterScriptMetaGuid_MatchesCanonicalGuidAndPreservesCharacterPrefabSettings()
        {
            // P0 V8 R2 regression guard: PSDImporter.cs.meta MUST retain Unity's canonical ScriptedImporter GUID
            // (b2a9591990af98743ba3ff7cf1000886) so projects referencing it in .psb.meta never have their
            // ScriptedImporter settings (prefabAssetName, textureAssetName, characterMode, bones) wiped on import.
            string scriptPath = AssetDatabase.GUIDToAssetPath(PsdImporterScriptGuid);
            Assert.IsFalse(string.IsNullOrEmpty(scriptPath),
                $"Canonical PSDImporter script GUID '{PsdImporterScriptGuid}' must resolve to an asset path.");
            Assert.IsTrue(scriptPath.EndsWith("/PSDImporter.cs", StringComparison.OrdinalIgnoreCase),
                $"Canonical PSDImporter GUID '{PsdImporterScriptGuid}' must resolve to PSDImporter.cs, got '{scriptPath}'.");

            Directory.CreateDirectory(TempDir);
            string assetPath = TempDir + "/CanonicalGuidRig.psb";
            var layers = new List<SyntheticLayer>
            {
                new SyntheticLayer { Name = "Torso", LayerId = 10, Left = 0, Top = 0, Width = 64, Height = 64, Visible = true, PixelAt = (x, y) => new Color32(200, 120, 80, 255) },
                new SyntheticLayer { Name = "Shield", LayerId = 11, Left = 64, Top = 0, Width = 64, Height = 64, Visible = true, PixelAt = (x, y) => new Color32(80, 150, 220, 255) }
            };
            WritePsdV1(assetPath, 128, 128, layers);
            File.WriteAllText(assetPath + ".meta", $@"fileFormatVersion: 2
guid: a5555555555555555555555555555501
ScriptedImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 2
  userData: 
  assetBundleName: 
  assetBundleVariant: 
  script: {{fileID: 11500000, guid: {PsdImporterScriptGuid}, type: 3}}
  textureImporterSettings:
    alphaSource: 1
    enableMipMap: 0
    isReadable: 1
    nPOTScale: 0
    sRGBTexture: 1
    spriteMode: 2
    spriteExtrude: 1
    spriteMeshType: 0
    alignment: 0
    spritePivot: {{x: 0.5, y: 0.5}}
    spritePixelsToUnits: 100
    spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
    alphaIsTransparency: 1
    spriteTessellationDetail: -1
    textureType: 8
    textureShape: 1
    filterMode: 1
    aniso: 1
    wrapU: 1
    wrapV: 1
    wrapW: 1
  prefabAssetName: CustomHeroRigPrefab
  textureAssetName: CustomHeroRigAtlas
  mosaicLayers: 1
  characterMode: 1
  documentPivot: {{x: 0, y: 0}}
  documentAlignment: 7
  importHiddenLayers: 0
  layerMappingOption: 2
  generatePhysicsShape: 0
  paperDollMode: 0
  keepDupilcateSpriteName: 0
  padding: 4
  spriteSizeExpand: 0
  resliceFromLayer: 0
  pSDLayerImportSetting: []
  psdLayers: []
  generateGOHierarchy: 0
");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(assetPath) as PSDImporter;
            Assert.IsNotNull(importer, "Imported .psb must use PSDImporter.");
            Assert.IsTrue(importer.useCharacterMode,
                "characterMode: 1 from .psb.meta referencing canonical PSDImporter GUID must be preserved (not wiped).");

            var mainPrefab = AssetDatabase.LoadMainAssetAtPath(assetPath) as GameObject;
            Assert.IsNotNull(mainPrefab, "Character-mode .psb must produce a non-null root GameObject prefab.");
            Assert.IsNotNull(mainPrefab.transform.Find("Torso"), "Imported character prefab must contain 'Torso' child.");
            Assert.IsNotNull(mainPrefab.transform.Find("Shield"), "Imported character prefab must contain 'Shield' child.");
        }

        private static string BuildManualSliceMeta(string assetGuid, string baseId, string hiddenId, string manualTopId, bool resliceFromLayer)
        {
            return $@"fileFormatVersion: 2
guid: {assetGuid}
ScriptedImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 2
  userData: 
  assetBundleName: 
  assetBundleVariant: 
  script: {{fileID: 11500000, guid: {PsdImporterScriptGuid}, type: 3}}
  textureImporterSettings:
    alphaSource: 1
    enableMipMap: 0
    isReadable: 1
    nPOTScale: 0
    sRGBTexture: 1
    spriteMode: 2
    spriteExtrude: 1
    spriteMeshType: 0
    alignment: 0
    spritePivot: {{x: 0.5, y: 0.5}}
    spritePixelsToUnits: 100
    spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
    alphaIsTransparency: 1
    spriteTessellationDetail: -1
    textureType: 8
    textureShape: 1
    filterMode: 0
    aniso: 1
    wrapU: 1
    wrapV: 1
    wrapW: 1
  singleSpriteImportData: []
  multiSpriteImportData: []
  layeredSpriteImportData:
  - name: BaseFrame
    originalName: 
    pivot: {{x: 0.5, y: 0.5}}
    alignment: 0
    border: {{x: 0, y: 0, z: 0, w: 0}}
    customData: 
    rect:
      serializedVersion: 2
      x: 500
      y: 500
      width: 64
      height: 32
    spriteID: {baseId}
    uvTransform: {{x: 500, y: 500}}
    spritePosition: {{x: 0, y: 64}}
  - name: HiddenLayer
    originalName: 
    pivot: {{x: 0.5, y: 0.5}}
    alignment: 0
    border: {{x: 0, y: 0, z: 0, w: 0}}
    customData: 
    rect:
      serializedVersion: 2
      x: 600
      y: 500
      width: 32
      height: 32
    spriteID: {hiddenId}
    uvTransform: {{x: 600, y: 500}}
    spritePosition: {{x: 64, y: 96}}
  - name: BaseFrame_Top
    originalName: 
    pivot: {{x: 0.5, y: 0.5}}
    alignment: 0
    border: {{x: 0, y: 0, z: 0, w: 0}}
    customData: 
    rect:
      serializedVersion: 2
      x: 500
      y: 532
      width: 64
      height: 32
    spriteID: {manualTopId}
    uvTransform: {{x: 500, y: 532}}
    spritePosition: {{x: 0, y: 0}}
  platformSettings: []
  mosaicLayers: 1
  characterMode: 0
  documentPivot: {{x: 0, y: 0}}
  documentAlignment: 7
  importHiddenLayers: 0
  layerMappingOption: 2
  generatePhysicsShape: 0
  paperDollMode: 0
  keepDupilcateSpriteName: 1
  padding: 4
  spriteSizeExpand: 0
  resliceFromLayer: {(resliceFromLayer ? 1 : 0)}
  pSDLayerImportSetting: []
  psdLayers:
  - name: BaseFrame
    spriteName: BaseFrame
    isGroup: 0
    parentIndex: -1
    spriteID: {baseId}
    layerID: 101
    mosaicPosition: {{x: 500, y: 500}}
    flatten: 0
    isImported: 1
    isVisible: 1
  - name: HiddenLayer
    spriteName: HiddenLayer
    isGroup: 0
    parentIndex: -1
    spriteID: {hiddenId}
    layerID: 102
    mosaicPosition: {{x: 600, y: 500}}
    flatten: 0
    isImported: 1
    isVisible: 1
  generateGOHierarchy: 0
";
        }

        private static string BuildCategorizedCharacterMeta(string assetGuid)
        {
            return $@"fileFormatVersion: 2
guid: {assetGuid}
ScriptedImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 2
  userData: 
  assetBundleName: 
  assetBundleVariant: 
  script: {{fileID: 11500000, guid: {PsdImporterScriptGuid}, type: 3}}
  textureImporterSettings:
    alphaSource: 1
    enableMipMap: 0
    isReadable: 1
    nPOTScale: 0
    sRGBTexture: 1
    spriteMode: 2
    spriteExtrude: 1
    spriteMeshType: 0
    alignment: 0
    spritePivot: {{x: 0.5, y: 0.5}}
    spritePixelsToUnits: 100
    spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
    alphaIsTransparency: 1
    spriteTessellationDetail: -1
    textureType: 8
    textureShape: 1
    filterMode: 0
    aniso: 1
    wrapU: 1
    wrapV: 1
    wrapW: 1
  singleSpriteImportData: []
  multiSpriteImportData: []
  layeredSpriteImportData: []
  platformSettings: []
  mosaicLayers: 1
  characterMode: 1
  documentPivot: {{x: 0, y: 0}}
  documentAlignment: 7
  importHiddenLayers: 0
  layerMappingOption: 2
  generatePhysicsShape: 0
  paperDollMode: 0
  keepDupilcateSpriteName: 0
  padding: 4
  spriteSizeExpand: 0
  spriteCategoryList:
    categories:
    - name: head
      labels:
      - name: head
        spriteId: 20000000000000000000000000000010
    - name: eye L
      labels:
      - name: eye L closed
        spriteId: 20000000000000000000000000000021
      - name: eye L open
        spriteId: 20000000000000000000000000000022
    - name: mouth
      labels:
      - name: mouth open
        spriteId: 20000000000000000000000000000031
      - name: mouth teeth
        spriteId: 20000000000000000000000000000032
      - name: mouth normal
        spriteId: 20000000000000000000000000000033
  resliceFromLayer: 0
  pSDLayerImportSetting: []
  psdLayers:
  - name: head
    spriteName: head
    isGroup: 0
    parentIndex: -1
    spriteID: 20000000000000000000000000000010
    layerID: 10
    mosaicPosition: {{x: 0, y: 0}}
    flatten: 0
    isImported: 1
    isVisible: 1
  - name: eye L
    spriteName: 
    isGroup: 1
    parentIndex: -1
    spriteID: 20000000000000000000000000000020
    layerID: 20
    mosaicPosition: {{x: 0, y: 0}}
    flatten: 0
    isImported: 0
    isVisible: 1
  - name: eye L closed
    spriteName: eye L closed
    isGroup: 0
    parentIndex: 1
    spriteID: 20000000000000000000000000000021
    layerID: 21
    mosaicPosition: {{x: 0, y: 0}}
    flatten: 0
    isImported: 1
    isVisible: 1
  - name: eye L open
    spriteName: eye L open
    isGroup: 0
    parentIndex: 1
    spriteID: 20000000000000000000000000000022
    layerID: 22
    mosaicPosition: {{x: 0, y: 0}}
    flatten: 0
    isImported: 1
    isVisible: 1
  - name: mouth
    spriteName: 
    isGroup: 1
    parentIndex: -1
    spriteID: 20000000000000000000000000000030
    layerID: 30
    mosaicPosition: {{x: 0, y: 0}}
    flatten: 0
    isImported: 0
    isVisible: 1
  - name: mouth open
    spriteName: mouth open
    isGroup: 0
    parentIndex: 4
    spriteID: 20000000000000000000000000000031
    layerID: 31
    mosaicPosition: {{x: 0, y: 0}}
    flatten: 0
    isImported: 1
    isVisible: 1
  - name: mouth teeth
    spriteName: mouth teeth
    isGroup: 0
    parentIndex: 4
    spriteID: 20000000000000000000000000000032
    layerID: 32
    mosaicPosition: {{x: 0, y: 0}}
    flatten: 0
    isImported: 1
    isVisible: 1
  - name: mouth normal
    spriteName: mouth normal
    isGroup: 0
    parentIndex: 4
    spriteID: 20000000000000000000000000000033
    layerID: 33
    mosaicPosition: {{x: 0, y: 0}}
    flatten: 0
    isImported: 1
    isVisible: 1
  - name: scarf
    spriteName: scarf
    isGroup: 0
    parentIndex: -1
    spriteID: 20000000000000000000000000000040
    layerID: 40
    mosaicPosition: {{x: 0, y: 0}}
    flatten: 0
    isImported: 1
    isVisible: 1
  generateGOHierarchy: 0
";
        }

        private static string BuildDownscaledRigMeta(string assetGuid)
        {
            return $@"fileFormatVersion: 2
guid: {assetGuid}
ScriptedImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 2
  userData: 
  assetBundleName: 
  assetBundleVariant: 
  script: {{fileID: 11500000, guid: {PsdImporterScriptGuid}, type: 3}}
  textureImporterSettings:
    alphaSource: 1
    enableMipMap: 0
    isReadable: 1
    nPOTScale: 0
    sRGBTexture: 1
    spriteMode: 2
    spriteExtrude: 1
    spriteMeshType: 0
    alignment: 0
    spritePivot: {{x: 0.5, y: 0.5}}
    spritePixelsToUnits: 100
    spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
    alphaIsTransparency: 1
    spriteTessellationDetail: -1
    textureType: 8
    textureShape: 1
    filterMode: 0
    aniso: 1
    wrapU: 1
    wrapV: 1
    wrapW: 1
  singleSpriteImportData: []
  multiSpriteImportData: []
  layeredSpriteImportData: []
  characterData:
    bones:
    - name: Hero
      guid: 11111111111111111111111111111111
      position: {{x: 100, y: 50, z: 0}}
      rotation: {{x: 0, y: 0, z: 0, w: 1}}
      length: 30
      parentId: -1
      color: {{r: 255, g: 255, b: 255, a: 255}}
    - name: Hero
      guid: 22222222222222222222222222222222
      position: {{x: 20, y: 10, z: 0}}
      rotation: {{x: 0, y: 0, z: 0, w: 1}}
      length: 15
      parentId: 0
      color: {{r: 255, g: 255, b: 255, a: 255}}
    parts: []
    dimension: {{x: 256, y: 256}}
    characterGroups: []
    pivot: {{x: 0, y: 0}}
  platformSettings:
  - name: DefaultTexturePlatform
    maxTextureSize: 128
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  mosaicLayers: 1
  characterMode: 1
  documentPivot: {{x: 0, y: 0}}
  documentAlignment: 7
  importHiddenLayers: 0
  layerMappingOption: 2
  generatePhysicsShape: 0
  paperDollMode: 0
  keepDupilcateSpriteName: 0
  padding: 4
  spriteSizeExpand: 0
  resliceFromLayer: 0
  pSDLayerImportSetting: []
  psdLayers: []
  generateGOHierarchy: 0
";
        }

        private static string BuildAlignmentPivotMeta(string assetGuid)
        {
            return $@"fileFormatVersion: 2
guid: {assetGuid}
ScriptedImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 2
  userData: 
  assetBundleName: 
  assetBundleVariant: 
  script: {{fileID: 11500000, guid: {PsdImporterScriptGuid}, type: 3}}
  textureImporterSettings:
    alphaSource: 1
    enableMipMap: 0
    isReadable: 1
    nPOTScale: 0
    sRGBTexture: 1
    spriteMode: 2
    spriteExtrude: 1
    spriteMeshType: 0
    alignment: 0
    spritePivot: {{x: 0.5, y: 0.5}}
    spritePixelsToUnits: 100
    spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
    alphaIsTransparency: 1
    spriteTessellationDetail: -1
    textureType: 8
    textureShape: 1
    filterMode: 0
    aniso: 1
    wrapU: 1
    wrapV: 1
    wrapW: 1
  singleSpriteImportData: []
  multiSpriteImportData: []
  layeredSpriteImportData:
  - name: CenterSprite
    originalName: 
    pivot: {{x: 0, y: 0}}
    alignment: 0
    border: {{x: 0, y: 0, z: 0, w: 0}}
    customData: 
    rect:
      serializedVersion: 2
      x: 0
      y: 0
      width: 32
      height: 32
    spriteID: 30000000000000000000000000000001
    uvTransform: {{x: 0, y: 0}}
    spritePosition: {{x: 0, y: 32}}
  - name: TopLeftSprite
    originalName: 
    pivot: {{x: 0.9, y: 0.1}}
    alignment: 1
    border: {{x: 0, y: 0, z: 0, w: 0}}
    customData: 
    rect:
      serializedVersion: 2
      x: 36
      y: 0
      width: 32
      height: 32
    spriteID: 30000000000000000000000000000002
    uvTransform: {{x: 36, y: 0}}
    spritePosition: {{x: 32, y: 32}}
  - name: CustomSprite
    originalName: 
    pivot: {{x: 0.25, y: 0.75}}
    alignment: 9
    border: {{x: 0, y: 0, z: 0, w: 0}}
    customData: 
    rect:
      serializedVersion: 2
      x: 0
      y: 36
      width: 32
      height: 32
    spriteID: 30000000000000000000000000000003
    uvTransform: {{x: 0, y: 36}}
    spritePosition: {{x: 0, y: 0}}
  platformSettings: []
  mosaicLayers: 1
  characterMode: 0
  documentPivot: {{x: 0, y: 0}}
  documentAlignment: 7
  importHiddenLayers: 0
  layerMappingOption: 2
  generatePhysicsShape: 0
  paperDollMode: 0
  keepDupilcateSpriteName: 0
  padding: 4
  spriteSizeExpand: 0
  resliceFromLayer: 0
  pSDLayerImportSetting: []
  psdLayers:
  - name: CenterSprite
    spriteName: CenterSprite
    isGroup: 0
    parentIndex: -1
    spriteID: 30000000000000000000000000000001
    layerID: 1
    mosaicPosition: {{x: 0, y: 0}}
    flatten: 0
    isImported: 1
    isVisible: 1
  - name: TopLeftSprite
    spriteName: TopLeftSprite
    isGroup: 0
    parentIndex: -1
    spriteID: 30000000000000000000000000000002
    layerID: 2
    mosaicPosition: {{x: 36, y: 0}}
    flatten: 0
    isImported: 1
    isVisible: 1
  - name: CustomSprite
    spriteName: CustomSprite
    isGroup: 0
    parentIndex: -1
    spriteID: 30000000000000000000000000000003
    layerID: 3
    mosaicPosition: {{x: 0, y: 36}}
    flatten: 0
    isImported: 1
    isVisible: 1
  generateGOHierarchy: 0
";
        }

        private static Color SampleSpriteCenter(Texture2D tex, Rect rect)
        {
            int cx = Mathf.Clamp(Mathf.RoundToInt(rect.center.x), 0, tex.width - 1);
            int cy = Mathf.Clamp(Mathf.RoundToInt(rect.center.y), 0, tex.height - 1);
            return tex.GetPixel(cx, cy);
        }

        private static void WritePsdV1(string path, int docW, int docH, List<SyntheticLayer> topDownLayers)
        {
            // PSD stores layers bottom-to-top
            var rawLayers = new List<SyntheticLayer>(topDownLayers.Count);
            for (int i = topDownLayers.Count - 1; i >= 0; i--)
                rawLayers.Add(topDownLayers[i]);

            using var layerInfoMs = new MemoryStream();
            WriteInt16BE(layerInfoMs, (short)(-rawLayers.Count));

            var channelBlobs = new List<byte[]>();

            for (int i = 0; i < rawLayers.Count; i++)
            {
                SyntheticLayer L = rawLayers[i];
                int w = L.SectionDivider != 0 ? 0 : L.Width;
                int h = L.SectionDivider != 0 ? 0 : L.Height;
                int left = w > 0 ? L.Left : 0;
                int top = h > 0 ? L.Top : 0;
                int right = left + w;
                int bottom = top + h;

                int plane = w * h;
                byte[] chA = new byte[2 + plane];
                byte[] chR = new byte[2 + plane];
                byte[] chG = new byte[2 + plane];
                byte[] chB = new byte[2 + plane];
                if (plane > 0 && L.PixelAt != null)
                {
                    for (int y = 0; y < h; y++)
                    {
                        for (int x = 0; x < w; x++)
                        {
                            Color32 c = L.PixelAt(x, y);
                            int off = 2 + y * w + x;
                            chA[off] = c.a;
                            chR[off] = c.r;
                            chG[off] = c.g;
                            chB[off] = c.b;
                        }
                    }
                }

                WriteInt32BE(layerInfoMs, top);
                WriteInt32BE(layerInfoMs, left);
                WriteInt32BE(layerInfoMs, bottom);
                WriteInt32BE(layerInfoMs, right);
                WriteUInt16BE(layerInfoMs, 4);

                WriteInt16BE(layerInfoMs, -1); WriteUInt32BE(layerInfoMs, (uint)chA.Length);
                WriteInt16BE(layerInfoMs, 0); WriteUInt32BE(layerInfoMs, (uint)chR.Length);
                WriteInt16BE(layerInfoMs, 1); WriteUInt32BE(layerInfoMs, (uint)chG.Length);
                WriteInt16BE(layerInfoMs, 2); WriteUInt32BE(layerInfoMs, (uint)chB.Length);

                channelBlobs.Add(chA);
                channelBlobs.Add(chR);
                channelBlobs.Add(chG);
                channelBlobs.Add(chB);

                WriteAscii(layerInfoMs, "8BIM");
                WriteAscii(layerInfoMs, "norm");
                layerInfoMs.WriteByte(255);
                layerInfoMs.WriteByte(0);
                layerInfoMs.WriteByte(L.Visible ? (byte)0x00 : (byte)0x02);
                layerInfoMs.WriteByte(0);

                using var extraMs = new MemoryStream();
                WriteUInt32BE(extraMs, 0); // mask size = 0
                WriteUInt32BE(extraMs, 0); // blending ranges = 0

                byte[] nameBytes = Encoding.ASCII.GetBytes(L.Name ?? string.Empty);
                int pLen = Math.Min(255, nameBytes.Length);
                extraMs.WriteByte((byte)pLen);
                extraMs.Write(nameBytes, 0, pLen);
                int pad = (4 - ((1 + pLen) % 4)) % 4;
                for (int p = 0; p < pad; p++) extraMs.WriteByte(0);

                WriteAscii(extraMs, "8BIM");
                WriteAscii(extraMs, "lyid");
                WriteUInt32BE(extraMs, 4);
                WriteInt32BE(extraMs, L.LayerId);

                if (L.SectionDivider != 0)
                {
                    WriteAscii(extraMs, "8BIM");
                    WriteAscii(extraMs, "lsct");
                    WriteUInt32BE(extraMs, 4);
                    WriteInt32BE(extraMs, L.SectionDivider);
                }

                byte[] extraBytes = extraMs.ToArray();
                WriteUInt32BE(layerInfoMs, (uint)extraBytes.Length);
                layerInfoMs.Write(extraBytes, 0, extraBytes.Length);
            }

            for (int b = 0; b < channelBlobs.Count; b++)
                layerInfoMs.Write(channelBlobs[b], 0, channelBlobs[b].Length);

            if ((layerInfoMs.Length & 1) != 0)
                layerInfoMs.WriteByte(0);

            byte[] layerInfoBytes = layerInfoMs.ToArray();

            using var layerAndMaskMs = new MemoryStream();
            WriteUInt32BE(layerAndMaskMs, (uint)layerInfoBytes.Length);
            layerAndMaskMs.Write(layerInfoBytes, 0, layerInfoBytes.Length);
            WriteUInt32BE(layerAndMaskMs, 0);
            byte[] layerAndMaskBytes = layerAndMaskMs.ToArray();

            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
            WriteAscii(fs, "8BPS");
            WriteUInt16BE(fs, 1);
            for (int r = 0; r < 6; r++) fs.WriteByte(0);
            WriteUInt16BE(fs, 4);
            WriteUInt32BE(fs, (uint)docH);
            WriteUInt32BE(fs, (uint)docW);
            WriteUInt16BE(fs, 8);
            WriteUInt16BE(fs, 3);
            WriteUInt32BE(fs, 0);
            WriteUInt32BE(fs, 0);
            WriteUInt32BE(fs, (uint)layerAndMaskBytes.Length);
            fs.Write(layerAndMaskBytes, 0, layerAndMaskBytes.Length);

            WriteUInt16BE(fs, 0);
            byte[] merged = new byte[4 * docW * docH];
            fs.Write(merged, 0, merged.Length);
        }

        private static void WriteAscii(Stream s, string text)
        {
            for (int i = 0; i < text.Length; i++)
                s.WriteByte((byte)text[i]);
        }

        private static void WriteInt16BE(Stream s, short v)
        {
            s.WriteByte((byte)((v >> 8) & 0xFF));
            s.WriteByte((byte)(v & 0xFF));
        }

        private static void WriteUInt16BE(Stream s, ushort v)
        {
            s.WriteByte((byte)((v >> 8) & 0xFF));
            s.WriteByte((byte)(v & 0xFF));
        }

        private static void WriteInt32BE(Stream s, int v)
        {
            s.WriteByte((byte)((v >> 24) & 0xFF));
            s.WriteByte((byte)((v >> 16) & 0xFF));
            s.WriteByte((byte)((v >> 8) & 0xFF));
            s.WriteByte((byte)(v & 0xFF));
        }

        private static void WriteUInt32BE(Stream s, uint v)
        {
            s.WriteByte((byte)((v >> 24) & 0xFF));
            s.WriteByte((byte)((v >> 16) & 0xFF));
            s.WriteByte((byte)((v >> 8) & 0xFF));
            s.WriteByte((byte)(v & 0xFF));
        }
    }
}
#endif
