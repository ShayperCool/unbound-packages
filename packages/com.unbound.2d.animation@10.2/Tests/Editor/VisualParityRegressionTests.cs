using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEditor.U2D;
using UnityEditor.U2D.Animation;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Rendering;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;
using UnityEngine.U2D.IK;
#if HAS_UNITY_2D_SPRITE
using UnityEditor.U2D.Sprites;
#endif

namespace UnityEditor.U2D.Animation.Tests
{
    [TestFixture]
    public class VisualParityRegressionTests
    {
        private readonly List<UnityEngine.Object> _objectsToDestroy = new List<UnityEngine.Object>();
        private readonly List<string> _assetPathsToDelete = new List<string>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _objectsToDestroy.Count - 1; i >= 0; i--)
            {
                if (_objectsToDestroy[i] != null)
                    UnityEngine.Object.DestroyImmediate(_objectsToDestroy[i]);
            }
            _objectsToDestroy.Clear();

            for (int i = _assetPathsToDelete.Count - 1; i >= 0; i--)
            {
                if (!string.IsNullOrEmpty(_assetPathsToDelete[i]) && AssetDatabase.AssetPathExists(_assetPathsToDelete[i]))
                    AssetDatabase.DeleteAsset(_assetPathsToDelete[i]);
            }
            _assetPathsToDelete.Clear();
        }

        private static Transform Joint(Transform parent, Vector3 offset, float angle = 0f)
        {
            Transform bone = new GameObject().transform;
            bone.SetParent(parent, false);
            bone.localPosition = offset;
            bone.localRotation = Quaternion.Euler(0f, 0f, angle);
            return bone;
        }

        [Test]
        public void IKChain2D_LengthsExcludeDrawingDepthAndIncludePlanarScale()
        {
            var root = new GameObject();
            _objectsToDestroy.Add(root);
            var tip = Joint(root.transform, new Vector3(3f, 4f, 12f));
            var chain = new IKChain2D { effector = tip, transformCount = 2 };
            chain.Initialize();
            Assert.AreEqual(13f, Vector3.Distance(root.transform.position, tip.position));
            Assert.AreEqual(5f, chain.lengths[0]);
            tip.localPosition = new Vector3(3f, 4f, 0f);
            Assert.AreEqual(5f, chain.lengths[0]);
            root.transform.localScale = new Vector3(-2f, 1f, 1f);
            Assert.AreEqual(Mathf.Sqrt(52f), chain.lengths[0]);
        }

        [Test]
        public void Solvers2D_ScaleOnJointUsesLocalAimingFrame()
        {
            // A reflection on the rotating joint itself differs from one on its parent.
            // The tip poses below are 10.2 observations, including the reflected miss.
            void Check(bool limb, float scaleX, Vector3 expected)
            {
                var root = new GameObject();
                _objectsToDestroy.Add(root);
                var joint = Joint(root.transform, Vector3.zero);
                joint.localScale = new Vector3(scaleX, 1f, 1f);
                var child = Joint(joint, Vector3.right);
                Solver2D solver;
                if (limb)
                    solver = root.AddComponent<LimbSolver2D>();
                else
                {
                    var ccd = root.AddComponent<CCDSolver2D>();
                    ccd.velocity = 1f;
                    ccd.iterations = 1;
                    solver = ccd;
                }
                solver.constrainRotation = false;
                var chain = solver.GetChain(0);
                chain.transformCount = limb ? 3 : 2;
                chain.effector = limb ? Joint(child, Vector3.right) : child;
                chain.target = Joint(root.transform, Vector3.up);
                solver.Initialize();
                solver.UpdateIK(1f);
                Assert.Less(Vector3.Distance(expected, chain.effector.position), 1e-6f);
            }
            Check(false, 1f, Vector3.up);
            Check(true, 1f, Vector3.up);
            Check(false, -1f, Vector3.down);
            Check(true, -1f, new Vector3(0.3660251f, 0.3660251f, 0f));
        }

        [Test]
        public void CCDSolver2D_SliderControlsOneStep_WhileDirectSolveTakesRawVelocity()
        {
            var root = new GameObject();
            _objectsToDestroy.Add(root);
            Transform joint = Joint(root.transform, Vector3.zero);
            var solver = root.AddComponent<CCDSolver2D>();
            solver.iterations = 1;
            solver.constrainRotation = false;
            var chain = solver.GetChain(0);
            chain.effector = Joint(joint, Vector3.right);
            chain.target = Joint(root.transform, Vector3.up);
            chain.transformCount = 2;
            solver.Initialize();

            // One quarter turn measured with 2D Animation 10.2, including the slider minimum.
            void Check(float slider, float degrees)
            {
                solver.velocity = slider;
                solver.UpdateIK(1f);
                Assert.AreEqual(degrees, joint.localEulerAngles.z, 0.0003f);
            }
            Check(0f, 0.9f);
            Check(0.5f, 45.45f);
            Check(1f, 90f);
            var points = new[] { Vector3.zero, Vector3.right };
            CCD2D.Solve(Vector3.up, Vector3.forward, 1, 0.01f, 0f, ref points);
            Assert.AreEqual(Vector3.right, points[1]);
        }

        [Test]
        public void LimbSolver2D_UsesPlanarLengthsAndLocalHeadingsUnderTranslatedRoot()
        {
            var root = new GameObject();
            _objectsToDestroy.Add(root);
            root.transform.localScale = Vector3.one * 0.87f;
            root.transform.position = new Vector3(15.42f, -3.7f, 0f);
            root.transform.rotation = Quaternion.Euler(0f, 0f, -28.49f);
            Transform upper = Joint(root.transform, new Vector3(0.12f, 0.71f, 0f), 18.34f);
            Transform lower = Joint(upper, new Vector3(0.72f, 0.11f, 0.03f), -41.17f);
            var solver = root.AddComponent<LimbSolver2D>();
            solver.constrainRotation = false;
            var chain = solver.GetChain(0);
            chain.effector = Joint(lower, new Vector3(0.792f, -0.18f, 0f));
            chain.target = Joint(root.transform, new Vector3(0.52f, 1.32f, 0.2f));
            solver.Initialize();

            // Depth offsets must not change either joint's planar bend. These are the
            // observed local quaternions for the same geometry at zero depth in 10.2.
            void Check(bool flip, float upperZ, float upperW, float lowerZ, float lowerW)
            {
                solver.flip = flip;
                solver.UpdateIK(1f);
                Assert.AreEqual(upperZ, upper.localRotation.z);
                Assert.AreEqual(upperW, upper.localRotation.w);
                Assert.AreEqual(lowerZ, lower.localRotation.z);
                Assert.AreEqual(lowerW, lower.localRotation.w);
            }
            Check(false, 0.8470068f, 0.5315822f, -0.7788073f, 0.627263367f);
            Check(true, -0.170696452f, 0.9853237f, 0.954459965f, 0.298339039f);
            lower.localPosition = new Vector3(0.72f, 0.11f, 0f);
            Check(false, 0.8470068f, 0.5315822f, -0.7788073f, 0.627263367f);
        }

        [Test]
        public void Limb_AtMinimumReachFoldsBack_AndOutsideReachReturnsZeroAngles()
        {
            var points = new[] { Vector3.zero, 2f * Vector3.right, 3f * Vector3.right };
            var lengths = new[] { 2f, 1f };
            var angles = new float[2];
            Assert.IsTrue(Limb.Solve(Vector3.right, lengths, points, ref angles));
            Assert.AreEqual(0f, angles[0]);
            Assert.AreEqual(180f, angles[1]);
            Assert.IsTrue(Limb.Solve(0.5f * Vector3.right, lengths, points, ref angles));
            Assert.AreEqual(0f, angles[0]);
            Assert.AreEqual(0f, angles[1]);
        }

#if HAS_UNITY_2D_SPRITE
        private sealed class PartBones : ISpriteBoneDataProvider
        {
            public List<SpriteBone> bones;
            public List<SpriteBone> GetBones(GUID id) => bones;
            public void SetBones(GUID id, List<SpriteBone> value) => bones = value;
        }

        [Test]
        public void SpritePostProcess_LocalRigTakesPrecedenceAndResolvesParentAfterChild()
        {
            var texture = new Texture2D(64, 64);
            _objectsToDestroy.Add(texture);
            const float ppu = 100f;
            var sprite = Sprite.Create(texture, new Rect(0, 0, 64, 64), Vector2.one * 0.5f, ppu);
            _objectsToDestroy.Add(sprite);
            var id = new GUID("5e97eb03825dee720800000000000032");
            sprite.SetSpriteID(id);
            var bones = new PartBones
            {
                bones = new List<SpriteBone>
                {
                    new SpriteBone { name = "Tip", parentId = 1, position = new Vector3(9, 3, 4), rotation = Quaternion.identity },
                    new SpriteBone { name = "Base", parentId = -1, position = new Vector3(23, 49, 3), rotation = Quaternion.Euler(0, 0, 37) }
                }
            };
            var parts = new Dictionary<string, CharacterPart>
            {
                [id.ToString()] = new CharacterPart { spriteId = id.ToString(), bones = new[] { 0 } }
            };
            var fallback = new SpriteBone { name = "Fallback", parentId = -1, rotation = Quaternion.identity };
            var processor = typeof(SpriteLibrarySourceAssetImporter).Assembly.GetType("UnityEditor.U2D.Animation.SpritePostProcess");
            var process = processor.GetMethod("ProcessSingleSprite", BindingFlags.NonPublic | BindingFlags.Static);
            void Import(bool shared = false) => process.Invoke(null, new object[] { sprite, 1f, 1f, shared ? null : bones, null, parts,
                new[] { fallback }, new[] { Vector3.zero }, new[] { Quaternion.identity } });

            Import();
            var result = sprite.GetBones();
            Assert.AreEqual(2, result.Length);
            Assert.AreEqual(1, result[0].parentId);
            Assert.AreEqual(9f / ppu, result[0].position.x);
            Assert.AreEqual(-9f / ppu, result[1].position.x);
            Assert.AreEqual(17f / ppu, result[1].position.y);
            Assert.AreEqual(0f, result[0].position.z);
            var poses = sprite.GetBindPoses();
            var parent = poses[1].inverse;
            Vector3 tip = parent.MultiplyPoint3x4(result[0].position);
            var inverse = Matrix4x4.Rotate(parent.rotation).transpose;
            Vector3 translation = inverse.MultiplyVector(-tip);
            Assert.AreEqual(translation.x, poses[0].m03);
            Assert.AreEqual(translation.y, poses[0].m13);

            Import(shared: true);
            Assert.AreEqual("Fallback", sprite.GetBones()[0].name);
            bones.bones.Clear();
            Import();
            Assert.AreEqual("Fallback", sprite.GetBones()[0].name);
        }
#endif

        [Test]
        public void SpritePostProcess_NullAssetImporterFallback_PopulatesBonesBindPosesMeshAndTangents()
        {
            // Regression test for missing SpritePostProcess and TextureGenerator.GenerateTexture
            // invoking OnPostprocessSprites with assetImporter == null (only assetPath set).
            Type ppType = typeof(SpriteLibrarySourceAssetImporter).Assembly.GetType("UnityEditor.U2D.Animation.SpritePostProcess");
            Assert.IsNotNull(ppType, "SpritePostProcess must exist in Unity.2D.Animation.Editor.");
            Assert.IsTrue(typeof(AssetPostprocessor).IsAssignableFrom(ppType));

            MethodInfo onPostprocess = ppType.GetMethod("OnPostprocessSprites", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(onPostprocess, "SpritePostProcess.OnPostprocessSprites must exist.");

#if HAS_UNITY_2D_SPRITE
            // Create a real PNG asset in Assets/ with ISpriteBoneDataProvider + ISpriteMeshDataProvider data.
            string dir = "Assets/__Unbound2DAnimRegressionTmp";
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string pngPath = dir + "/rigged_sheet.png";
            _assetPathsToDelete.Add(pngPath);
            _assetPathsToDelete.Add(dir);

            var srcTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            _objectsToDestroy.Add(srcTex);
            var pixels = new Color32[64 * 64];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(200, 120, 80, 255);
            srcTex.SetPixels32(pixels);
            srcTex.Apply();
            File.WriteAllBytes(pngPath, srcTex.EncodeToPNG());
            string spriteIdHex = "5e97eb03825dee720800000000000042";
            string metaYaml =
                "fileFormatVersion: 2\n" +
                "guid: c2d01020000040008000000000000042\n" +
                "TextureImporter:\n" +
                "  internalIDToNameTable: []\n" +
                "  externalObjects: {}\n" +
                "  serializedVersion: 13\n" +
                "  spriteMode: 1\n" +
                "  spriteExtrude: 1\n" +
                "  spriteMeshType: 1\n" +
                "  alignment: 0\n" +
                "  spritePivot: {x: 0.5, y: 0.5}\n" +
                "  spritePixelsToUnits: 64\n" +
                "  spriteBorder: {x: 0, y: 0, z: 0, w: 0}\n" +
                "  alphaUsage: 1\n" +
                "  alphaIsTransparency: 1\n" +
                "  textureType: 8\n" +
                "  textureShape: 1\n" +
                "  spriteSheet:\n" +
                "    serializedVersion: 2\n" +
                "    sprites: []\n" +
                "    outline: []\n" +
                "    customData:\n" +
                "    physicsShape: []\n" +
                "    bones:\n" +
                "    - name: RootBone\n" +
                "      position: {x: 32, y: 16, z: 0}\n" +
                "      rotation: {x: 0, y: 0, z: 0.70710677, w: 0.70710677}\n" +
                "      length: 32\n" +
                "      parentId: -1\n" +
                "      guid: 11111111111111111111111111111111\n" +
                "      color: {r: 255, g: 255, b: 255, a: 255}\n" +
                "    spriteID: " + spriteIdHex + "\n" +
                "    internalID: 0\n" +
                "    vertices:\n" +
                "    - {x: 8, y: 8}\n" +
                "    - {x: 56, y: 8}\n" +
                "    - {x: 56, y: 56}\n" +
                "    - {x: 8, y: 56}\n" +
                "    indices: 000001000200000002000300\n" +
                "    edges:\n" +
                "    - {x: 0, y: 1}\n" +
                "    - {x: 1, y: 2}\n" +
                "    - {x: 2, y: 3}\n" +
                "    - {x: 3, y: 0}\n" +
                "    weights:\n" +
                "    - weight[0]: 1\n" +
                "      weight[1]: 0\n" +
                "      weight[2]: 0\n" +
                "      weight[3]: 0\n" +
                "      boneIndex[0]: 0\n" +
                "      boneIndex[1]: 0\n" +
                "      boneIndex[2]: 0\n" +
                "      boneIndex[3]: 0\n" +
                "    - weight[0]: 1\n" +
                "      weight[1]: 0\n" +
                "      weight[2]: 0\n" +
                "      weight[3]: 0\n" +
                "      boneIndex[0]: 0\n" +
                "      boneIndex[1]: 0\n" +
                "      boneIndex[2]: 0\n" +
                "      boneIndex[3]: 0\n" +
                "    - weight[0]: 1\n" +
                "      weight[1]: 0\n" +
                "      weight[2]: 0\n" +
                "      weight[3]: 0\n" +
                "      boneIndex[0]: 0\n" +
                "      boneIndex[1]: 0\n" +
                "      boneIndex[2]: 0\n" +
                "      boneIndex[3]: 0\n" +
                "    - weight[0]: 1\n" +
                "      weight[1]: 0\n" +
                "      weight[2]: 0\n" +
                "      weight[3]: 0\n" +
                "      boneIndex[0]: 0\n" +
                "      boneIndex[1]: 0\n" +
                "      boneIndex[2]: 0\n" +
                "      boneIndex[3]: 0\n";
            File.WriteAllText(pngPath + ".meta", metaYaml);
            AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);

            GUID spriteId = new GUID(spriteIdHex);
            Sprite importedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
            Assert.IsNotNull(importedSprite);

            // Verify normal import postprocess populated mesh, bones, bind poses, weights, and tangents.
            Assert.AreEqual(4, importedSprite.GetVertexCount(), "Custom mesh vertex count must be applied.");
            Assert.AreEqual(1, importedSprite.GetBones().Length, "SpriteBone array must be applied.");
            Assert.AreEqual(1, importedSprite.GetBindPoses().Length, "BindPoses must be applied.");
            Assert.IsTrue(importedSprite.HasVertexAttribute(VertexAttribute.BlendWeight), "BlendWeight stream must be applied.");
            Assert.IsTrue(importedSprite.HasVertexAttribute(VertexAttribute.Tangent), "Tangent stream must be applied for URP 2D Sprite-Lit.");

            // Now simulate PSDImporter/TextureGenerator.GenerateTexture: invoke OnPostprocessSprites
            // with assetImporter == null and only assetPath set on a fresh unskinned sprite clone.
            Texture2D loadedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath);
            Sprite rawSprite = Sprite.Create(loadedTex, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 64f);
            _objectsToDestroy.Add(rawSprite);
            rawSprite.SetSpriteID(spriteId);

            var ppInstance = (AssetPostprocessor)Activator.CreateInstance(ppType);
            ppInstance.assetPath = pngPath;
            Assert.IsNull(ppInstance.assetImporter, "Precondition: assetImporter must be null to exercise fallback.");

            onPostprocess.Invoke(ppInstance, new object[] { loadedTex, new[] { rawSprite } });

            Assert.AreEqual(4, rawSprite.GetVertexCount(), "Null-assetImporter fallback must apply mesh vertices.");
            Assert.AreEqual(1, rawSprite.GetBones().Length, "Null-assetImporter fallback must apply SpriteBones.");
            Assert.AreEqual(1, rawSprite.GetBindPoses().Length, "Null-assetImporter fallback must apply BindPoses.");
            Assert.IsTrue(rawSprite.HasVertexAttribute(VertexAttribute.BlendWeight), "Null-assetImporter fallback must apply BlendWeights.");
            Assert.IsTrue(rawSprite.HasVertexAttribute(VertexAttribute.Tangent), "Null-assetImporter fallback must apply Tangents.");

            // Verify bind pose inverse matches bone world pose in sprite space:
            // bone at (32, 16) px with pivot (32, 32) px, PPU 64 => (0, -0.25, 0), rot 90 deg around Z.
            Matrix4x4 boneWorld = Matrix4x4.TRS(new Vector3(0f, -0.25f, 0f), Quaternion.Euler(0f, 0f, 90f), Vector3.one);
            Matrix4x4 prod = boneWorld * rawSprite.GetBindPoses()[0];
            Assert.AreEqual(1f, prod.m00, 1e-3f);
            Assert.AreEqual(1f, prod.m11, 1e-3f);
            Assert.AreEqual(0f, prod.m03, 1e-3f);
            Assert.AreEqual(0f, prod.m13, 1e-3f);
#endif
        }

        [Test]
        public void SpriteLibrarySourceAssetImporter_UsesSpriteLibIdentifier_AndInheritsVariantEntries()
        {
            // Regression test for SpriteLibrarySourceAssetImporter AddObjectToAsset("SpriteLib", ...)
            // fileID contract and primary/variant inheritance.
            string dir = "Assets/__Unbound2DAnimRegressionTmpLib";
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            _assetPathsToDelete.Add(dir);

            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            _objectsToDestroy.Add(tex);
            var spBase = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            spBase.name = "base_sprite";
            _objectsToDestroy.Add(spBase);

            string baseAssetPath = dir + "/BaseLib.spriteLib";
            string variantAssetPath = dir + "/VariantLib.spriteLib";
            _assetPathsToDelete.Add(baseAssetPath);
            _assetPathsToDelete.Add(variantAssetPath);

            var baseSrcAsset = ScriptableObject.CreateInstance<SpriteLibraryAsset>();
            _objectsToDestroy.Add(baseSrcAsset);
            baseSrcAsset.AddCategoryLabel(null, "Head", "Side");
            baseSrcAsset.AddCategoryLabel(null, "Torso", "Front");
            SpriteLibrarySourceAssetFactory.Create(baseAssetPath, baseSrcAsset);
            AssetDatabase.ImportAsset(baseAssetPath, ImportAssetOptions.ForceUpdate);

            SpriteLibraryAsset importedBase = AssetDatabase.LoadAssetAtPath<SpriteLibraryAsset>(baseAssetPath);
            Assert.IsNotNull(importedBase, "Imported .spriteLib main asset must load as SpriteLibraryAsset.");

            Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(importedBase, out string baseGuid, out long localId));
            Assert.IsFalse(string.IsNullOrEmpty(baseGuid));
            Assert.AreNotEqual(0L, localId, "Imported SpriteLibraryAsset must have a deterministic non-zero ScriptedImporter fileID.");

            // Create variant referencing base library
            var variantSrcAsset = ScriptableObject.CreateInstance<SpriteLibraryAsset>();
            _objectsToDestroy.Add(variantSrcAsset);
            variantSrcAsset.AddCategoryLabel(null, "Hair", "Side");
            SpriteLibrarySourceAssetFactory.Create(variantAssetPath, variantSrcAsset, baseAssetPath);
            AssetDatabase.ImportAsset(variantAssetPath, ImportAssetOptions.ForceUpdate);

            SpriteLibraryAsset importedVariant = AssetDatabase.LoadAssetAtPath<SpriteLibraryAsset>(variantAssetPath);
            Assert.IsNotNull(importedVariant);

            var categories = new HashSet<string>(importedVariant.GetCategoryNames());
            Assert.IsTrue(categories.Contains("Head"), "Variant .spriteLib must inherit Head category from primary.");
            Assert.IsTrue(categories.Contains("Torso"), "Variant .spriteLib must inherit Torso category from primary.");
            Assert.IsTrue(categories.Contains("Hair"), "Variant .spriteLib must contain its own Hair category.");
        }

        [Test]
        public void Solvers2D_ConvergeAccuratelyUnderMirroredNegativeXScale_WithZeroGcAlloc()
        {
            // Regression test for mirrored 2D characters (localScale.x < 0):
            // Applying planar bone deltas via Transform.rotation caused InverseHierarchyRotation
            // to reflect Z rotations under negative ancestor scale, inverting every IK bone.
            foreach (float scaleX in new[] { -0.6f, 0.6f })
            {
                // 1. LimbSolver2D (flip = false and flip = true)
                var (limbRoot, lb0, lb1, lb2, lTarget) = CreateMirroredTwoBoneRig("LimbMirrored", scaleX);
                var limbGo = new GameObject("LimbSolver");
                limbGo.transform.SetParent(limbRoot.transform, false);
                var limb = limbGo.AddComponent<LimbSolver2D>();
                limb.GetChain(0).effector = lb2;
                limb.GetChain(0).target = lTarget;
                limb.Initialize();

                lTarget.localPosition = new Vector3(0.4f, -1.2f, 0f);
                limb.flip = false;
                limb.UpdateIK(1f);
                float distNoFlip = Vector3.Distance(lb2.position, lTarget.position);
                Vector3 elbowNoFlip = lb1.localPosition;
                Vector3 elbowWorldNoFlip = lb1.position;
                Assert.Less(distNoFlip, 0.01f, $"LimbSolver2D (scaleX={scaleX}, flip=false) failed to converge: dist={distNoFlip}");

                // Steady-state zero-alloc check
                long allocBefore = GC.GetAllocatedBytesForCurrentThread();
                limb.UpdateIK(1f);
                long allocAfter = GC.GetAllocatedBytesForCurrentThread();
                Assert.AreEqual(0L, allocAfter - allocBefore, "LimbSolver2D.UpdateIK must allocate 0 bytes.");

                limb.flip = true;
                limb.UpdateIK(1f);
                float distFlip = Vector3.Distance(lb2.position, lTarget.position);
                Vector3 elbowWorldFlip = lb1.position;
                Assert.Less(distFlip, 0.01f, $"LimbSolver2D (scaleX={scaleX}, flip=true) failed to converge: dist={distFlip}");
                Assert.Greater(Vector3.Distance(elbowWorldNoFlip, elbowWorldFlip), 0.1f,
                    $"LimbSolver2D flip must mirror elbow position (scaleX={scaleX}).");

                // 2. CCDSolver2D under negative X scale
                var (ccdRoot, cb0, cb1, cb2, cTarget) = CreateMirroredTwoBoneRig("CCDMirrored", scaleX);
                var ccdGo = new GameObject("CCDSolver");
                ccdGo.transform.SetParent(ccdRoot.transform, false);
                var ccd = ccdGo.AddComponent<CCDSolver2D>();
                ccd.GetChain(0).effector = cb2;
                ccd.GetChain(0).target = cTarget;
                ccd.GetChain(0).transformCount = 3;
                ccd.iterations = 25;
                ccd.velocity = 1f;
                ccd.Initialize();

                cTarget.localPosition = new Vector3(0.5f, -1.1f, 0f);
                ccd.UpdateIK(1f);
                Assert.Less(Vector3.Distance(cb2.position, cTarget.position), 0.03f,
                    $"CCDSolver2D (scaleX={scaleX}) failed to converge.");

                // 3. FabrikSolver2D under negative X scale
                var (fabRoot, fb0, fb1, fb2, fTarget) = CreateMirroredTwoBoneRig("FabrikMirrored", scaleX);
                var fabGo = new GameObject("FabrikSolver");
                fabGo.transform.SetParent(fabRoot.transform, false);
                var fab = fabGo.AddComponent<FabrikSolver2D>();
                fab.GetChain(0).effector = fb2;
                fab.GetChain(0).target = fTarget;
                fab.GetChain(0).transformCount = 3;
                fab.iterations = 20;
                fab.Initialize();

                fTarget.localPosition = new Vector3(0.5f, -1.1f, 0f);
                fab.UpdateIK(1f);
                Assert.Less(Vector3.Distance(fb2.position, fTarget.position), 0.02f,
                    $"FabrikSolver2D (scaleX={scaleX}) failed to converge.");
            }
        }

        [Test]
        public void SpriteResolver_MSpriteHash_HasDiscreteEvaluationAttribute_AndResolvesBitPackedAnimationCurve()
        {
            // Regression test for missing [DiscreteEvaluation] on SpriteResolver.m_SpriteHash:
            // Without it, Animator curves packing 30-bit integer hashes into float channels get rounded
            // via Math.Floor(v + 0.5f) to 0 or 1 instead of BitConverter.SingleToInt32Bits(v).
            FieldInfo hashField = typeof(SpriteResolver).GetField("m_SpriteHash", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(hashField, "SpriteResolver.m_SpriteHash field must exist.");
            Assert.IsTrue(
                hashField.IsDefined(typeof(DiscreteEvaluationAttribute), true),
                "SpriteResolver.m_SpriteHash MUST carry [UnityEngine.Animations.DiscreteEvaluation] so AnimationClip discrete curves preserve bit-packed sprite hashes.");

            // End-to-end AnimationClip sampling test with a real tiny float bit pattern
            var root = new GameObject("SwapChar");
            _objectsToDestroy.Add(root);
            var lib = root.AddComponent<SpriteLibrary>();
            var sr = root.AddComponent<SpriteRenderer>();
            var resolver = root.AddComponent<SpriteResolver>();

            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            _objectsToDestroy.Add(tex);
            var frontSprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
            frontSprite.name = "head_front";
            var sideSprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
            sideSprite.name = "head_side";
            _objectsToDestroy.Add(frontSprite);
            _objectsToDestroy.Add(sideSprite);

            var libAsset = ScriptableObject.CreateInstance<SpriteLibraryAsset>();
            _objectsToDestroy.Add(libAsset);
            libAsset.AddCategoryLabel(frontSprite, "head", "head_front");
            libAsset.AddCategoryLabel(sideSprite, "head", "head_side");
            lib.spriteLibraryAsset = libAsset;

            Assert.IsTrue(resolver.SetCategoryAndLabel("head", "head_front"));
            Assert.AreSame(frontSprite, sr.sprite);

            // Compute side hash by setting it once, reading m_SpriteHash, then resetting to front.
            Assert.IsTrue(resolver.SetCategoryAndLabel("head", "head_side"));
            int sideHash = (int)hashField.GetValue(resolver);
            Assert.AreNotEqual(0, sideHash);
            Assert.IsTrue(resolver.SetCategoryAndLabel("head", "head_front"));
            Assert.AreSame(frontSprite, sr.sprite);

            float bitPackedFloat = BitConverter.Int32BitsToSingle(sideHash);
            var clip = new AnimationClip();
            _objectsToDestroy.Add(clip);
            var curve = AnimationCurve.Constant(0f, 1f, bitPackedFloat);
            clip.SetCurve(string.Empty, typeof(SpriteResolver), "m_SpriteHash", curve);

            clip.SampleAnimation(root, 0.5f);

            int sampledHash = (int)hashField.GetValue(resolver);
            Assert.AreEqual(sideHash, sampledHash,
                "Sampling AnimationClip curve on SpriteResolver.m_SpriteHash must bit-cast float bits instead of rounding.");

            Assert.IsTrue(resolver.ResolveSpriteToSpriteRenderer());
            Assert.AreSame(sideSprite, sr.sprite, "SpriteResolver must swap to sideSprite after discrete curve sample.");
        }

        private sealed class PlaneRootProbeSolver : Solver2D
        {
            private readonly IKChain2D m_Chain = new IKChain2D();
            public Transform CapturedPlaneRoot { get; private set; }
            public Vector3 CapturedPointOnPlane { get; private set; }
            public Vector3 CapturedWorldFromPlane { get; private set; }
            public Vector3 CapturedPointAfterRootRotation { get; private set; }

            protected override int GetChainCount() => 1;
            public override IKChain2D GetChain(int index) => m_Chain;

            protected override void DoUpdateIK(List<Vector3> targetPositions)
            {
                CapturedPlaneRoot = GetPlaneRootTransform();
                Vector3 sampleWorld = m_Chain.rootTransform.TransformPoint(new Vector3(1f, 0.5f, 2.5f));
                CapturedPointOnPlane = GetPointOnSolverPlane(sampleWorld);
                CapturedWorldFromPlane = GetWorldPositionFromSolverPlanePoint(new Vector2(CapturedPointOnPlane.x, CapturedPointOnPlane.y));

                // Rotate rootTransform mid-solve; cached solver plane must stay anchored to pre-solve plane.
                m_Chain.rootTransform.localRotation *= Quaternion.Euler(0f, 0f, 35f);
                CapturedPointAfterRootRotation = GetPointOnSolverPlane(sampleWorld);
            }
        }

        [Test]
        public void Solver2D_DefaultPlaneRootIsChainRootTransform_PreservesPlaneZAndCachesDuringSolve()
        {
            var outer = new GameObject("OuterParent");
            _objectsToDestroy.Add(outer);
            outer.transform.position = new Vector3(1.5f, -0.5f, 0.25f);
            outer.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);

            var b0 = new GameObject("RootBone").transform;
            b0.SetParent(outer.transform, false);
            b0.localPosition = new Vector3(0.2f, 0.4f, 0f);
            b0.localRotation = Quaternion.Euler(0f, 0f, 20f);

            var b1 = new GameObject("MidBone").transform;
            b1.SetParent(b0, false);
            b1.localPosition = new Vector3(1f, 0f, 0f);

            var b2 = new GameObject("TipBone").transform;
            b2.SetParent(b1, false);
            b2.localPosition = new Vector3(1f, 0f, 0f);

            var target = new GameObject("Target").transform;
            target.SetParent(outer.transform, false);
            target.localPosition = new Vector3(1.2f, 1.0f, 0f);

            var probe = outer.AddComponent<PlaneRootProbeSolver>();
            probe.GetChain(0).effector = b2;
            probe.GetChain(0).target = target;
            probe.GetChain(0).transformCount = 3;
            probe.solveFromDefaultPose = false;
            probe.Initialize();

            probe.UpdateIK(1f);

            Assert.AreSame(b0, probe.CapturedPlaneRoot,
                "Solver2D.GetPlaneRootTransform() must return chain.rootTransform (not its parent).");
            Assert.AreEqual(1f, probe.CapturedPointOnPlane.x, 1e-4f);
            Assert.AreEqual(0.5f, probe.CapturedPointOnPlane.y, 1e-4f);
            Assert.AreEqual(2.5f, probe.CapturedPointOnPlane.z, 1e-4f,
                "GetPointOnSolverPlane must preserve local Z offset relative to the plane root.");

            Vector3 expectedProjectedWorld = b0.parent.TransformPoint(
                b0.localPosition + Quaternion.Euler(0f, 0f, 20f) * new Vector3(1f, 0.5f, 0f));
            Assert.That(Vector3.Distance(probe.CapturedWorldFromPlane, expectedProjectedWorld), Is.LessThan(1e-4f),
                "GetWorldPositionFromSolverPlanePoint(Vector2) must project onto z=0 of the solver plane.");
            Assert.That(Vector3.Distance(probe.CapturedPointOnPlane, probe.CapturedPointAfterRootRotation), Is.LessThan(1e-4f),
                "Cached solver plane matrix must remain stable while rootTransform rotates during DoUpdateIK.");
        }

        [Test]
        public void CCDSolver2D_ScaledHierarchy_UsesWorldSpaceToleranceAndFlattensChildZ_WithZeroGcAlloc()
        {
            // Regression test: CCDSolver2D must solve in world space projected onto the solver plane so
            // m_Tolerance is evaluated in world units (independent of ancestor scale) and child Z offsets
            // are projected onto the plane.
            foreach (float scaleX in new[] { 0.5f, -0.5f })
            {
                var root = new GameObject("ScaledCcdRoot_" + scaleX);
                _objectsToDestroy.Add(root);
                root.transform.position = new Vector3(2.0f, -1.0f, 0.5f);
                root.transform.localScale = new Vector3(scaleX, 0.5f, 0.5f);

                const int chainLen = 6;
                var bones = new Transform[chainLen];
                for (int i = 0; i < chainLen; i++)
                {
                    var go = new GameObject("Bone_" + i);
                    go.transform.SetParent(i == 0 ? root.transform : bones[i - 1], false);
                    go.transform.localPosition = i == 0
                        ? new Vector3(0.3f, 0.2f, 0f)
                        : new Vector3(0.45f, 0.05f, i == chainLen - 1 ? 0.12f : 0f);
                    go.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 15f : -8f);
                    bones[i] = go.transform;
                }

                var target = new GameObject("CcdTarget").transform;
                target.SetParent(root.transform, false);
                target.localPosition = new Vector3(1.6f, 1.6f, 0.25f);

                var solverGo = new GameObject("CcdSolver");
                solverGo.transform.SetParent(root.transform, false);
                var ccd = solverGo.AddComponent<CCDSolver2D>();
                ccd.iterations = 20;
                ccd.tolerance = 0.04f;
                ccd.velocity = 0.5f;
                ccd.solveFromDefaultPose = true;
                ccd.constrainRotation = false;
                ccd.GetChain(0).effector = bones[chainLen - 1];
                ccd.GetChain(0).target = target;
                ccd.GetChain(0).transformCount = chainLen;
                ccd.Initialize();

                // Compute analytical world-space reference using CCD2D.Solve on the pre-solve solver plane.
                Transform planeRoot = bones[0];
                Matrix4x4 w2l = planeRoot.worldToLocalMatrix;
                Matrix4x4 l2w = planeRoot.localToWorldMatrix;
                var refPositions = new Vector3[chainLen];
                for (int i = 0; i < chainLen; i++)
                {
                    Vector3 lp = w2l.MultiplyPoint3x4(bones[i].position);
                    refPositions[i] = l2w.MultiplyPoint3x4(new Vector3(lp.x, lp.y, 0f));
                }
                Vector3 targetLp = w2l.MultiplyPoint3x4(target.position);
                Vector3 targetProjectedWorld = l2w.MultiplyPoint3x4(new Vector3(targetLp.x, targetLp.y, 0f));
                bool refSolved = CCD2D.Solve(targetProjectedWorld, planeRoot.forward, ccd.iterations, ccd.tolerance, Mathf.Lerp(0.01f, 1f, ccd.velocity), ref refPositions);
                Assert.IsTrue(refSolved);

                // Run CCDSolver2D
                ccd.UpdateIK(1f);

                // Effector projected onto solver plane must match world-space CCD2D oracle tightly
                // (old local-space solve ran extra iterations under 0.5x scale and diverged by >0.015 world units).
                Vector3 effLp = w2l.MultiplyPoint3x4(bones[chainLen - 1].position);
                Vector3 effProjectedWorld = l2w.MultiplyPoint3x4(new Vector3(effLp.x, effLp.y, 0f));
                float worldErr = Vector3.Distance(effProjectedWorld, refPositions[chainLen - 1]);
                Assert.Less(worldErr, 1e-3f,
                    $"CCDSolver2D (scaleX={scaleX}) diverged from world-space tolerance oracle by {worldErr:F5} world units.");

                for (int i = 1; i < chainLen - 1; i++)
                {
                    Vector3 bLp = w2l.MultiplyPoint3x4(bones[i].position);
                    Vector3 bProj = l2w.MultiplyPoint3x4(new Vector3(bLp.x, bLp.y, 0f));
                    Assert.Less(Vector3.Distance(bProj, refPositions[i]), 1e-3f,
                        $"CCDSolver2D intermediate bone {i} (scaleX={scaleX}) mismatch.");
                }

                // Steady-state zero GC allocation check
                long allocBefore = GC.GetAllocatedBytesForCurrentThread();
                ccd.UpdateIK(1f);
                long allocAfter = GC.GetAllocatedBytesForCurrentThread();
                Assert.AreEqual(0L, allocAfter - allocBefore,
                    $"CCDSolver2D.UpdateIK (scaleX={scaleX}) must allocate 0 bytes in steady state.");
            }
        }

        [Test]
        public void SpritePostProcess_ZeroesEditorBoneDepthZ_InRuntimeBonesAndBindPoses_IncludingDownscaledTextures()
        {
#if HAS_UNITY_2D_SPRITE
            // Regression test: 2D sprite bones store integer depth in editor metadata (position.z != 0),
            // which must be zeroed in runtime SpriteBone.position and bindPoses so deformed vertex Z is
            // not negated or shifted when bones have positive scene Z depth (including downscaled textures).
            string dir = "Assets/__Unbound2DAnimDepthZTmp";
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string pngPath = dir + "/depth_bone_rig.png";
            _assetPathsToDelete.Add(pngPath);
            _assetPathsToDelete.Add(dir);

            var srcTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            _objectsToDestroy.Add(srcTex);
            var pixels = new Color32[64 * 64];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(220, 90, 60, 255);
            srcTex.SetPixels32(pixels);
            srcTex.Apply();
            File.WriteAllBytes(pngPath, srcTex.EncodeToPNG());

            string spriteIdHex = "5e97eb03825dee720800000000000099";
            string metaYaml =
                "fileFormatVersion: 2\n" +
                "guid: c2d01020000040008000000000000099\n" +
                "TextureImporter:\n" +
                "  internalIDToNameTable: []\n" +
                "  externalObjects: {}\n" +
                "  serializedVersion: 13\n" +
                "  spriteMode: 1\n" +
                "  spriteExtrude: 1\n" +
                "  spriteMeshType: 1\n" +
                "  alignment: 0\n" +
                "  spritePivot: {x: 0.5, y: 0.5}\n" +
                "  spritePixelsToUnits: 64\n" +
                "  spriteBorder: {x: 0, y: 0, z: 0, w: 0}\n" +
                "  alphaUsage: 1\n" +
                "  alphaIsTransparency: 1\n" +
                "  textureType: 8\n" +
                "  textureShape: 1\n" +
                "  maxTextureSize: 32\n" +
                "  spriteSheet:\n" +
                "    serializedVersion: 2\n" +
                "    sprites: []\n" +
                "    outline: []\n" +
                "    customData:\n" +
                "    physicsShape: []\n" +
                "    bones:\n" +
                "    - name: RootBone\n" +
                "      position: {x: 32, y: 16, z: 4}\n" +
                "      rotation: {x: 0, y: 0, z: 0, w: 1}\n" +
                "      length: 16\n" +
                "      parentId: -1\n" +
                "      guid: 22222222222222222222222222222221\n" +
                "      color: {r: 255, g: 255, b: 255, a: 255}\n" +
                "    - name: ChildBone\n" +
                "      position: {x: 16, y: 0, z: -3}\n" +
                "      rotation: {x: 0, y: 0, z: 0, w: 1}\n" +
                "      length: 16\n" +
                "      parentId: 0\n" +
                "      guid: 22222222222222222222222222222222\n" +
                "      color: {r: 255, g: 255, b: 255, a: 255}\n" +
                "    spriteID: " + spriteIdHex + "\n" +
                "    internalID: 0\n" +
                "    vertices:\n" +
                "    - {x: 8, y: 8}\n" +
                "    - {x: 56, y: 8}\n" +
                "    - {x: 56, y: 56}\n" +
                "    - {x: 8, y: 56}\n" +
                "    indices: 000001000200000002000300\n" +
                "    edges:\n" +
                "    - {x: 0, y: 1}\n" +
                "    - {x: 1, y: 2}\n" +
                "    - {x: 2, y: 3}\n" +
                "    - {x: 3, y: 0}\n" +
                "    weights:\n" +
                "    - weight[0]: 1\n" +
                "      weight[1]: 0\n" +
                "      weight[2]: 0\n" +
                "      weight[3]: 0\n" +
                "      boneIndex[0]: 0\n" +
                "      boneIndex[1]: 0\n" +
                "      boneIndex[2]: 0\n" +
                "      boneIndex[3]: 0\n" +
                "    - weight[0]: 0.5\n" +
                "      weight[1]: 0.5\n" +
                "      weight[2]: 0\n" +
                "      weight[3]: 0\n" +
                "      boneIndex[0]: 0\n" +
                "      boneIndex[1]: 1\n" +
                "      boneIndex[2]: 0\n" +
                "      boneIndex[3]: 0\n" +
                "    - weight[0]: 0\n" +
                "      weight[1]: 1\n" +
                "      weight[2]: 0\n" +
                "      weight[3]: 0\n" +
                "      boneIndex[0]: 0\n" +
                "      boneIndex[1]: 1\n" +
                "      boneIndex[2]: 0\n" +
                "      boneIndex[3]: 0\n" +
                "    - weight[0]: 1\n" +
                "      weight[1]: 0\n" +
                "      weight[2]: 0\n" +
                "      weight[3]: 0\n" +
                "      boneIndex[0]: 0\n" +
                "      boneIndex[1]: 0\n" +
                "      boneIndex[2]: 0\n" +
                "      boneIndex[3]: 0\n";
            File.WriteAllText(pngPath + ".meta", metaYaml);
            AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);

            Sprite importedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
            Assert.IsNotNull(importedSprite);

            SpriteBone[] bones = importedSprite.GetBones();
            var bindPoses = importedSprite.GetBindPoses();
            Assert.AreEqual(2, bones.Length);
            Assert.AreEqual(2, bindPoses.Length);

            for (int i = 0; i < bones.Length; i++)
            {
                Assert.AreEqual(0f, bones[i].position.z, 1e-5f,
                    $"Runtime SpriteBone[{i}].position.z must be 0 (editor depth Z must not leak into runtime bones).");
                Assert.AreEqual(0f, bindPoses[i].m23, 1e-5f,
                    $"Runtime bindPoses[{i}].m23 must be 0 (editor depth Z must not leak into bind pose inverse).");
            }

            // Control: deform sprite with scene bones at positive Z = +0.08 and verify deformed vertex Z stays +0.08.
            var host = new GameObject("DepthZHost");
            _objectsToDestroy.Add(host);
            var sr = host.AddComponent<SpriteRenderer>();
            sr.sprite = importedSprite;
            var skin = host.AddComponent<SpriteSkin>();
            skin.alwaysUpdate = true;

            var t0 = new GameObject("RootBone").transform;
            t0.SetParent(host.transform, false);
            t0.localPosition = new Vector3(bones[0].position.x, bones[0].position.y, 0.08f);
            var t1 = new GameObject("ChildBone").transform;
            t1.SetParent(t0, false);
            t1.localPosition = new Vector3(bones[1].position.x, bones[1].position.y, 0f);

            skin.SetRootBone(t0);
            Assert.AreEqual(SpriteSkinState.Ready, skin.SetBoneTransforms(new[] { t0, t1 }),
                "SpriteSkin must be Ready for the deformed-vertex Z-depth control check.");
            skin.OnPreviewUpdate();
            Assert.IsTrue(skin.HasCurrentDeformedVertices(),
                "SpriteSkin must produce deformed vertices for the Z-depth control check.");

            int checkedVerts = 0;
            foreach (Vector3 v in skin.GetDeformedVertexPositionData())
            {
                checkedVerts++;
                Assert.AreEqual(0.08f, v.z, 1e-3f,
                    $"Deformed vertex Z should match scene bone Z (+0.08), got {v.z:F5}.");
            }
            Assert.AreEqual(4, checkedVerts, "All 4 deformed vertices must be verified.");
#endif
        }

        private (GameObject root, Transform b0, Transform b1, Transform b2, Transform target) CreateMirroredTwoBoneRig(string name, float scaleX)
        {
            var root = new GameObject(name);
            _objectsToDestroy.Add(root);
            root.transform.localScale = new Vector3(scaleX, MathF.Abs(scaleX), MathF.Abs(scaleX));

            var b0 = new GameObject("Upper").transform;
            b0.SetParent(root.transform, false);
            b0.localPosition = Vector3.zero;

            var b1 = new GameObject("Lower").transform;
            b1.SetParent(b0, false);
            b1.localPosition = new Vector3(1f, 0f, 0f);

            var b2 = new GameObject("Effector").transform;
            b2.SetParent(b1, false);
            b2.localPosition = new Vector3(1f, 0f, 0f);

            var target = new GameObject("Target").transform;
            target.SetParent(root.transform, false);

            return (root, b0, b1, b2, target);
        }
    }
}
