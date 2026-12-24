#if UNITY_EDITOR
using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace UnityEditor.U2D.Sprites.Tests
{
    public class DefaultSpriteFileIdRegressionTests
    {
        private const string V2SquarePath =
            "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png";
        private const string V2SquareUnityGuid = "311925a002f4447b3a28927169b83ea6";
        private const long V2SquareUnityFileId = 7482667652216324306L;

        [Test]
        public void DefaultV2SquareSprite_PreservesUnitySubAssetFileIdAndMetadata()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(V2SquarePath);
            Assert.IsNotNull(sprite, "Expected v2/Square.png to load as a Sprite asset.");
            Assert.AreEqual("Square", sprite.name);
            Assert.AreEqual(new Rect(0f, 0f, 256f, 256f), sprite.rect);
            Assert.AreEqual(256f, sprite.pixelsPerUnit, 1e-4f);
            Assert.AreEqual(Vector4.zero, sprite.border);

            bool ok = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string _, out long localId);
            Assert.IsTrue(ok, "Expected TryGetGUIDAndLocalFileIdentifier to succeed for v2/Square.png sprite.");
            Assert.AreEqual(
                V2SquareUnityFileId,
                localId,
                "v2/Square.png sprite sub-asset local FileID must match Unity's serialized FileID (7482667652216324306) so scenes/prefabs resolve m_Sprite.");

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var importer = AssetImporter.GetAtPath(V2SquarePath) as TextureImporter;
            Assert.IsNotNull(importer, "Expected TextureImporter for v2/Square.png.");
            var dp = factories.GetSpriteEditorDataProviderFromObject(importer);
            Assert.IsNotNull(dp, "Expected ISpriteEditorDataProvider for v2/Square.png.");
            dp.InitSpriteEditorDataProvider();
            Assert.AreEqual(SpriteImportMode.Multiple, dp.spriteImportMode);
            var rects = dp.GetSpriteRects();
            Assert.AreEqual(1, rects.Length);
            Assert.AreEqual("Square", rects[0].name);
            Assert.AreEqual(new Rect(0f, 0f, 256f, 256f), rects[0].rect);
        }

        [Test]
        public void PrefabReferencingV2SquareByUnityGuidAndFileId_ResolvesSpriteRendererSprite()
        {
            string tempDir = "Assets/__TempSprite2DFileIdRegression";
            string validPrefabPath = tempDir + "/ValidV2Square.prefab";
            string bogusPrefabPath = tempDir + "/BogusFileIdV2Square.prefab";

            Directory.CreateDirectory(tempDir);
            try
            {
                File.WriteAllText(validPrefabPath, BuildSpriteRendererPrefabYaml(V2SquareUnityFileId, V2SquareUnityGuid));
                File.WriteAllText(bogusPrefabPath, BuildSpriteRendererPrefabYaml(9999999999999L, V2SquareUnityGuid));
                AssetDatabase.Refresh();

                var validGo = AssetDatabase.LoadAssetAtPath<GameObject>(validPrefabPath);
                Assert.IsNotNull(validGo, "Expected valid synthetic prefab to load.");
                var validSr = validGo.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(validSr, "Expected SpriteRenderer component on synthetic prefab.");
                Assert.IsNotNull(
                    validSr.sprite,
                    "SpriteRenderer referencing v2/Square.png with Unity GUID + FileID 7482667652216324306 must resolve non-null Sprite.");
                Assert.AreEqual("Square", validSr.sprite.name);
                Assert.AreEqual(new Rect(0f, 0f, 256f, 256f), validSr.sprite.rect);
                Assert.AreEqual(256f, validSr.sprite.pixelsPerUnit, 1e-4f);
                Assert.IsNotNull(validSr.sprite.texture);

                // Control: a non-existent FileID on the same GUID must remain unresolved (null).
                var bogusGo = AssetDatabase.LoadAssetAtPath<GameObject>(bogusPrefabPath);
                Assert.IsNotNull(bogusGo, "Expected control synthetic prefab to load.");
                var bogusSr = bogusGo.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(bogusSr);
                Assert.IsNull(
                    bogusSr.sprite,
                    "Control: an unmatched FileID on v2/Square.png must NOT falsely resolve to a sprite.");
            }
            finally
            {
                AssetDatabase.DeleteAsset(validPrefabPath);
                AssetDatabase.DeleteAsset(bogusPrefabPath);
                AssetDatabase.DeleteAsset(tempDir);
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);
                string dirMeta = tempDir + ".meta";
                if (File.Exists(dirMeta))
                    File.Delete(dirMeta);
                AssetDatabase.Refresh();
            }
        }

        private static string BuildSpriteRendererPrefabYaml(long spriteFileId, string spriteGuid)
        {
            return
                "%YAML 1.1\n" +
                "%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!1 &100001\n" +
                "GameObject:\n" +
                "  m_ObjectHideFlags: 0\n" +
                "  serializedVersion: 6\n" +
                "  m_Component:\n" +
                "  - component: {fileID: 100002}\n" +
                "  - component: {fileID: 100003}\n" +
                "  m_Layer: 0\n" +
                "  m_Name: DefaultSquareHolder\n" +
                "  m_TagString: Untagged\n" +
                "  m_IsActive: 1\n" +
                "--- !u!4 &100002\n" +
                "Transform:\n" +
                "  m_ObjectHideFlags: 0\n" +
                "  m_GameObject: {fileID: 100001}\n" +
                "  serializedVersion: 2\n" +
                "  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}\n" +
                "  m_LocalPosition: {x: 0, y: 0, z: 0}\n" +
                "  m_LocalScale: {x: 1, y: 1, z: 1}\n" +
                "  m_Children: []\n" +
                "  m_Father: {fileID: 0}\n" +
                "--- !u!212 &100003\n" +
                "SpriteRenderer:\n" +
                "  m_ObjectHideFlags: 0\n" +
                "  m_GameObject: {fileID: 100001}\n" +
                "  m_Enabled: 1\n" +
                "  m_Sprite: {fileID: " + spriteFileId + ", guid: " + spriteGuid + ", type: 3}\n" +
                "  m_Color: {r: 1, g: 1, b: 1, a: 1}\n" +
                "  m_Size: {x: 1, y: 1}\n" +
                "  m_WasSpriteAssigned: 1\n";
        }
    }
}
#endif
