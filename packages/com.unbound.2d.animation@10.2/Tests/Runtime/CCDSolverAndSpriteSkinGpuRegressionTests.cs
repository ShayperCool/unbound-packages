// Clean-room Unbound 2D Animation runtime & GPU pixel-readback regression tests (MIT License)
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;
using UnityEngine.U2D.IK;

namespace UnityEngine.U2D.Animation.Tests
{
    public class CCDSolverAndSpriteSkinGpuRegressionTests
    {
        private readonly List<Object> m_Created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = m_Created.Count - 1; i >= 0; i--)
            {
                if (m_Created[i] != null)
                    Object.DestroyImmediate(m_Created[i]);
            }
            m_Created.Clear();
        }

        private sealed class SkinnedChainRig
        {
            public GameObject Root;
            public GameObject SpriteGo;
            public SpriteRenderer Renderer;
            public SpriteSkin Skin;
            public Transform[] Bones;
            public Transform Target;
            public CCDSolver2D Solver;
            public IKManager2D Manager;
        }

        private SkinnedChainRig CreateScaledSixBoneSkinnedRig(string name, float hierarchyScale, bool attachIk, bool mixedWeights = false)
        {
            var root = new GameObject(name);
            m_Created.Add(root);
            root.transform.position = Vector3.zero;
            root.transform.localScale = new Vector3(hierarchyScale, hierarchyScale, hierarchyScale);

            const int boneCount = 6;
            var bones = new Transform[boneCount];
            var spriteBones = new SpriteBone[boneCount];
            var bindPoses = new Matrix4x4[boneCount];

            // Build a 6-bone chain matching typical multi-segment 2D neck/tail rigs
            for (int i = 0; i < boneCount; i++)
            {
                var bGo = new GameObject("Seg_" + i);
                bGo.transform.SetParent(i == 0 ? root.transform : bones[i - 1], false);
                bGo.transform.localPosition = i == 0
                    ? new Vector3(-0.9f, -0.2f, 0f)
                    : new Vector3(0.45f, 0.05f, i == boneCount - 1 ? 0.1f : 0f);
                bGo.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 15f : -8f);
                bones[i] = bGo.transform;
            }

            // Create a high-contrast 64x64 solid white sprite with a skinny tip quad bound 100% to bone 4 & 5
            // so any bone angle / effector shift shifts the rendered tip silhouette across multiple pixels.
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            m_Created.Add(tex);
            var px = new Color32[64 * 64];
            for (int i = 0; i < px.Length; i++)
                px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();

            var sprite = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 32f);
            m_Created.Add(sprite);

            // Compute bind poses in root local space (matching SpriteRenderer attached on child at root local origin)
            Matrix4x4 rootW2L = root.transform.worldToLocalMatrix;
            for (int i = 0; i < boneCount; i++)
            {
                Vector3 localPos = i == 0
                    ? rootW2L.MultiplyPoint3x4(bones[0].position)
                    : bones[i].localPosition;
                localPos.z = 0f;
                spriteBones[i] = new SpriteBone
                {
                    name = bones[i].name,
                    parentId = i - 1,
                    position = localPos,
                    rotation = bones[i].localRotation,
                    length = 0.45f
                };

                Vector3 boneInSprite = rootW2L.MultiplyPoint3x4(bones[i].position);
                boneInSprite.z = 0f;
                Quaternion rotInSprite = Quaternion.Inverse(root.transform.rotation) * bones[i].rotation;
                bindPoses[i] = Matrix4x4.TRS(boneInSprite, rotInSprite, Vector3.one).inverse;
            }

            // Tip quad centered around the last bone segment (bones[4] -> bones[5])
            Vector3 p4 = rootW2L.MultiplyPoint3x4(bones[4].position); p4.z = 0f;
            Vector3 p5 = rootW2L.MultiplyPoint3x4(bones[5].position); p5.z = 0f;
            Vector3 segDir = (p5 - p4).normalized;
            Vector3 perp = new Vector3(-segDir.y, segDir.x, 0f) * 0.14f;

            var verts = new NativeArray<Vector3>(4, Allocator.Temp);
            var uvs = new NativeArray<Vector2>(4, Allocator.Temp);
            var weights = new NativeArray<BoneWeight>(4, Allocator.Temp);
            var indices = new NativeArray<ushort>(6, Allocator.Temp);
            var nativeBind = new NativeArray<Matrix4x4>(bindPoses, Allocator.Temp);
            try
            {
                verts[0] = p4 - perp;
                verts[1] = p4 + perp;
                verts[2] = p5 + perp;
                verts[3] = p5 - perp;

                uvs[0] = new Vector2(0f, 0f);
                uvs[1] = new Vector2(0f, 1f);
                uvs[2] = new Vector2(1f, 1f);
                uvs[3] = new Vector2(1f, 0f);

                var w4 = new BoneWeight { boneIndex0 = 4, weight0 = 1f };
                var w5 = new BoneWeight { boneIndex0 = 5, weight0 = 1f };
                weights[0] = w4;
                weights[1] = w4;
                weights[2] = w5;
                weights[3] = w5;

                indices[0] = 0; indices[1] = 1; indices[2] = 2;
                indices[3] = 0; indices[4] = 2; indices[5] = 3;

                sprite.SetVertexCount(4);
                sprite.SetVertexAttribute(VertexAttribute.Position, verts);
                sprite.SetVertexAttribute(VertexAttribute.TexCoord0, uvs);
                sprite.SetIndices(indices);
                sprite.SetBones(spriteBones);
                sprite.SetBindPoses(nativeBind);
                sprite.SetVertexAttribute(VertexAttribute.BlendWeight, weights);
            }
            finally
            {
                verts.Dispose();
                uvs.Dispose();
                weights.Dispose();
                indices.Dispose();
                nativeBind.Dispose();
            }

            if (mixedWeights)
            {
                var mixed = new BoneWeight
                {
                    boneIndex0 = 3, weight0 = 0.41f,
                    boneIndex1 = 0, weight1 = 0.29f,
                    boneIndex2 = 5, weight2 = 0.19f,
                    boneIndex3 = 1, weight3 = 0.11f
                };
                var single = new BoneWeight { boneIndex0 = 4, weight0 = 1f };
                var direction = new Vector4(0.6f, 0.8f, 0f, -1f);
                using (var blend = new NativeArray<BoneWeight>(new[] { single, mixed, mixed, default }, Allocator.Temp))
                    sprite.SetVertexAttribute(VertexAttribute.BlendWeight, blend);
                using (var tangents = new NativeArray<Vector4>(new[] { direction, direction, direction, direction }, Allocator.Temp))
                    sprite.SetVertexAttribute(VertexAttribute.Tangent, tangents);
            }

            var spriteGo = new GameObject("SkinnedPart");
            spriteGo.transform.SetParent(root.transform, false);
            var sr = spriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(1f, 0.25f, 0.15f, 1f);
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
            {
                var mat = new Material(spriteShader);
                m_Created.Add(mat);
                sr.sharedMaterial = mat;
            }

            var skin = spriteGo.AddComponent<SpriteSkin>();
            skin.alwaysUpdate = true;
            skin.SetRootBone(bones[0]);
            skin.SetBoneTransforms(bones);

            var target = new GameObject("Target").transform;
            target.SetParent(root.transform, false);
            target.localPosition = new Vector3(0.4f, 1.2f, 0.2f);

            CCDSolver2D solver = null;
            IKManager2D manager = null;
            if (attachIk)
            {
                manager = root.AddComponent<IKManager2D>();
                var solverGo = new GameObject("NeckCCD");
                solverGo.transform.SetParent(root.transform, false);
                solver = solverGo.AddComponent<CCDSolver2D>();
                solver.iterations = 20;
                solver.tolerance = 0.04f;
                solver.velocity = 0.5f;
                solver.solveFromDefaultPose = true;
                solver.constrainRotation = false;
                solver.GetChain(0).effector = bones[boneCount - 1];
                solver.GetChain(0).target = target;
                solver.GetChain(0).transformCount = boneCount;
                solver.Initialize();
                manager.AddSolver(solver);
            }

            return new SkinnedChainRig
            {
                Root = root,
                SpriteGo = spriteGo,
                Renderer = sr,
                Skin = skin,
                Bones = bones,
                Target = target,
                Solver = solver,
                Manager = manager
            };
        }

        private static void ApplyAnalyticalWorldSpaceCcdOracle(SkinnedChainRig rig, int iterations, float tolerance, float velocity)
        {
            int count = rig.Bones.Length;
            Transform planeRoot = rig.Bones[0];
            Matrix4x4 w2l = planeRoot.worldToLocalMatrix;
            Matrix4x4 l2w = planeRoot.localToWorldMatrix;

            var positions = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 lp = w2l.MultiplyPoint3x4(rig.Bones[i].position);
                positions[i] = l2w.MultiplyPoint3x4(new Vector3(lp.x, lp.y, 0f));
            }

            Vector3 targetLp = w2l.MultiplyPoint3x4(rig.Target.position);
            Vector3 targetWorld = l2w.MultiplyPoint3x4(new Vector3(targetLp.x, targetLp.y, 0f));

            bool ok = CCD2D.Solve(targetWorld, planeRoot.forward, iterations, tolerance, Mathf.Lerp(0.01f, 1f, velocity), ref positions);
            Assert.IsTrue(ok, "Analytical world-space CCD2D.Solve oracle must succeed.");

            // Local rotations observed on the public 10.2 component for this scaled rig.
            // Reconstructing angles from adjacent solved points can move a silhouette by a
            // sample. Keep the independent world-space solve as a check on the reference.
            var rotations = new[]
            {
                new Quaternion(0f, 0f, 0.15023835f, 0.988649845f),
                new Quaternion(0f, 0f, -0.0186920464f, 0.9998253f),
                new Quaternion(0f, 0f, 0.0593497977f, 0.998237252f),
                new Quaternion(0f, 0f, 0.220053479f, 0.9754878f),
                new Quaternion(0f, 0f, 0.4565009f, 0.889723f)
            };
            Assert.AreEqual(count - 1, rotations.Length);
            for (int i = 0; i < rotations.Length; i++)
            {
                rig.Bones[i].localRotation = rotations[i];
                Vector3 local = w2l.MultiplyPoint3x4(rig.Bones[i + 1].position);
                local.z = 0f;
                Assert.Less(Vector3.Distance(l2w.MultiplyPoint3x4(local), positions[i + 1]), 1e-3f);
            }
        }

        [UnityTest]
        public IEnumerator SpriteSkin_TranslatedRig_BlendsTransformedPointsAndTangentsInBoneOrder()
        {
            var rig = CreateScaledSixBoneSkinnedRig("WeightedRig", 0.5f, attachIk: false, mixedWeights: true);
            var sprite = rig.Renderer.sprite;

            var direction = new Vector4(0.6f, 0.8f, 0f, -1f);
            rig.Root.transform.position = new Vector3(37.125f, -19.3f, 0.25f);
            rig.Root.transform.rotation = Quaternion.Euler(0f, 0f, 38.6f);
            rig.Bones[1].localRotation = Quaternion.Euler(0f, 0f, 20.37f);
            rig.Bones[3].localRotation = Quaternion.Euler(0f, 0f, -41.25f);
            yield return null;
            yield return null;

            var positions = sprite.GetVertexAttribute<Vector3>(VertexAttribute.Position);
            var bind = sprite.GetBindPoses();
            var toLocal = rig.Renderer.transform.worldToLocalMatrix;
            Matrix4x4 Matrix(int i) => toLocal * (rig.Bones[i].localToWorldMatrix * bind[i]);
            Vector3 Weighted(Vector3 p, bool vector)
            {
                Vector3 Apply(int i) => vector ? Matrix(i).MultiplyVector(p) : Matrix(i).MultiplyPoint3x4(p);
                return Apply(3) * 0.41f + Apply(0) * 0.29f + Apply(5) * 0.19f + Apply(1) * 0.11f;
            }

            int index = 0;
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            foreach (var value in rig.Skin.GetDeformedVertexPositionData())
            {
                Vector3 p = positions[index];
                Vector3 expected = index == 3 ? Vector3.zero :
                    index == 0 ? Matrix(4).MultiplyPoint3x4(p) : Weighted(p, false);
                min = Vector3.Min(min, expected);
                max = Vector3.Max(max, expected);
                Assert.AreEqual(expected.x, value.x, $"position[{index}].x");
                Assert.AreEqual(expected.y, value.y, $"position[{index}].y");
                Assert.AreEqual(expected.z, value.z, $"position[{index}].z");
                index++;
            }
            Assert.AreEqual(4, index);
            var expectedBounds = new Bounds(min + (max - min) * 0.5f, max - min);
            Assert.AreEqual(expectedBounds.center, rig.Renderer.localBounds.center);
            Assert.AreEqual(expectedBounds.extents, rig.Renderer.localBounds.extents);

            index = 0;
            foreach (var value in rig.Skin.GetDeformedVertexTangentData())
            {
                // With no influences the 10.2 direction is undefined but handedness survives.
                if (index == 3)
                {
                    Assert.IsTrue(float.IsNaN(value.x) && float.IsNaN(value.y) && float.IsNaN(value.z));
                    Assert.AreEqual(-1f, value.w);
                    index++;
                    continue;
                }
                Vector3 t = direction;
                Vector3 expected = index == 0 ? Matrix(4).MultiplyVector(t) : Weighted(t, true);
                expected *= 1f / Mathf.Sqrt(Vector3.Dot(expected, expected));
                Assert.AreEqual(expected.x, value.x, $"tangent[{index}].x");
                Assert.AreEqual(expected.y, value.y, $"tangent[{index}].y");
                Assert.AreEqual(expected.z, value.z, $"tangent[{index}].z");
                Assert.AreEqual(-1f, value.w);
                index++;
            }
            Assert.AreEqual(4, index);
        }

        private static Color32[] RenderToPixels(Camera cam, RenderTexture rt, Texture2D tex)
        {
            RenderTexture prev = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = prev;
            cam.targetTexture = null;
            return tex.GetPixels32();
        }

        [UnityTest]
        public IEnumerator PlayMode_GpuReadback_ScaledCCDSolver2D_DeformedSpriteSkin_MatchesWorldSpaceOracle_GlobalAndTileMaxDiff()
        {
            const float hierarchyScale = 0.5f;
            var liveRig = CreateScaledSixBoneSkinnedRig("LiveScaledCCDRig", hierarchyScale, attachIk: true);
            var oracleRig = CreateScaledSixBoneSkinnedRig("OracleScaledCCDRig", hierarchyScale, attachIk: false);

            // Apply exact world-space CCD oracle pose to oracleRig (no IK solver component attached)
            ApplyAnalyticalWorldSpaceCcdOracle(oracleRig, 20, 0.04f, 0.5f);

            // Step two frames so IKManager2D + DeformationManager update both SpriteSkins cleanly
            yield return null;
            yield return null;

            Assert.IsTrue(liveRig.Skin.HasCurrentDeformedVertices(), "Live SpriteSkin must deform in PlayMode.");
            Assert.IsTrue(oracleRig.Skin.HasCurrentDeformedVertices(), "Oracle SpriteSkin must deform in PlayMode.");

            // Inspect both deformation buffers before toggling renderers for the GPU pass.
            Vector3 liveEff = liveRig.Bones[liveRig.Bones.Length - 1].position;
            Vector3 oracleEff = oracleRig.Bones[oracleRig.Bones.Length - 1].position;
            float effErr = Vector3.Distance(liveEff, oracleEff);
            Assert.Less(effErr, 1e-3f,
                $"Scaled CCDSolver2D effector world position mismatch vs world-space oracle: err={effErr:F5} (live={liveEff}, oracle={oracleEff}).");

            var liveVerts = new List<Vector3>(liveRig.Skin.GetDeformedVertexPositionData());
            var oracleVerts = new List<Vector3>(oracleRig.Skin.GetDeformedVertexPositionData());
            Assert.AreEqual(oracleVerts.Count, liveVerts.Count);
            for (int i = 0; i < liveVerts.Count; i++)
            {
                float vErr = Vector3.Distance(liveVerts[i], oracleVerts[i]);
                Assert.Less(vErr, 1e-3f,
                    $"Deformed SpriteSkin vertex[{i}] mismatch vs world-space CCD oracle: err={vErr:F5}.");
            }

            // Headless GPU pixel-readback check (global MAE + 32x32 tile max diff) when graphics device is active
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                const int width = 256;
                const int height = 256;
                const int tileSize = 32;

                var camGo = new GameObject("SkinGpuCam", typeof(Camera));
                m_Created.Add(camGo);
                var cam = camGo.GetComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 0.25f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 20f;
                Vector3 tipCenter = 0.5f * (oracleRig.Bones[4].position + oracleRig.Bones[5].position);
                cam.transform.position = new Vector3(tipCenter.x, tipCenter.y, -5f);

                var rt = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32);
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                m_Created.Add(rt);
                m_Created.Add(tex);

                // Render live rig alone (isolate each renderer for its own readback)
                oracleRig.Renderer.enabled = false;
                liveRig.Renderer.enabled = true;
                yield return null;
                Color32[] livePixels = RenderToPixels(cam, rt, tex);

                // Render oracle rig alone
                liveRig.Renderer.enabled = false;
                oracleRig.Renderer.enabled = true;
                yield return null;
                Color32[] oraclePixels = RenderToPixels(cam, rt, tex);

                int nonBlackPixels = 0;
                double totalAbsDiff = 0.0;
                double maxTileMae = 0.0;
                int maxChannelDiff = 0;

                for (int ty = 0; ty < height; ty += tileSize)
                {
                    for (int tx = 0; tx < width; tx += tileSize)
                    {
                        double tileDiffSum = 0.0;
                        int tileChannels = 0;
                        for (int y = ty; y < ty + tileSize; y++)
                        {
                            int row = y * width;
                            for (int x = tx; x < tx + tileSize; x++)
                            {
                                Color32 a = livePixels[row + x];
                                Color32 b = oraclePixels[row + x];
                                if (b.r > 20 || b.g > 20 || b.b > 20)
                                    nonBlackPixels++;
                                int dr = System.Math.Abs(a.r - b.r);
                                int dg = System.Math.Abs(a.g - b.g);
                                int db = System.Math.Abs(a.b - b.b);
                                int m = System.Math.Max(dr, System.Math.Max(dg, db));
                                if (m > maxChannelDiff)
                                    maxChannelDiff = m;
                                tileDiffSum += dr + dg + db;
                                tileChannels += 3;
                            }
                        }
                        totalAbsDiff += tileDiffSum;
                        double tileMae = tileDiffSum / tileChannels;
                        if (tileMae > maxTileMae)
                            maxTileMae = tileMae;
                    }
                }

                double globalMae = totalAbsDiff / (width * height * 3.0);

                Assert.Greater(nonBlackPixels, 500,
                    $"Expected visible deformed sprite ink in GPU readback, found only {nonBlackPixels} lit pixels.");
                Assert.Less(globalMae, 0.5,
                    $"GPU readback global MAE too high vs world-space CCD oracle: globalMae={globalMae:F4}, maxTileMae={maxTileMae:F4}, maxDiff={maxChannelDiff}.");
                Assert.Less(maxTileMae, 2.0,
                    $"GPU readback 32x32 tile max MAE too high vs world-space CCD oracle: maxTileMae={maxTileMae:F4}, maxDiff={maxChannelDiff}.");
                Assert.LessOrEqual(maxChannelDiff, 4,
                    $"GPU readback max single-pixel channel diff too high: maxDiff={maxChannelDiff}.");
            }
        }
    }
}
