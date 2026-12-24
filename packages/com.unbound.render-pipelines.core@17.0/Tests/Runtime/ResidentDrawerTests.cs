using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Tests
{
    public sealed class ResidentDrawerTests
    {
        sealed class DrawerAsset : RenderPipelineAsset, IGPUResidentRenderPipeline
        {
            public GPUResidentDrawerMode gpuResidentDrawerMode { get; set; }
            public GPUResidentDrawerSettings gpuResidentDrawerSettings => new GPUResidentDrawerSettings
            {
                mode = gpuResidentDrawerMode, allowInEditMode = true
            };
            protected override RenderPipeline CreatePipeline() => null;
        }

        [Test]
        public void LifecycleTracksTheActiveAssetWithoutHotPathAllocations()
        {
            var previous = GraphicsSettings.defaultRenderPipeline;
            var asset = ScriptableObject.CreateInstance<DrawerAsset>();
            var cmd = new CommandBuffer();
            var context = new RenderRequestBatcherContext { commandBuffer = cmd };
            try
            {
                GraphicsSettings.defaultRenderPipeline = asset;
                GPUResidentDrawer.ReinitializeIfNeeded();
                Assert.IsFalse(IGPUResidentRenderPipeline.IsGPUResidentDrawerEnabled());
                asset.gpuResidentDrawerMode = GPUResidentDrawerMode.InstancedDrawing;
                IGPUResidentRenderPipeline.ReinitializeGPUResidentDrawer();
                // The 17.0 reference declines constant-buffer BRG targets.
                // The raw DOTS shader path is tested separately on both APIs.
                bool raw = BatchRendererGroup.BufferTarget == BatchBufferTarget.RawBuffer;
                Assert.AreEqual(raw, IGPUResidentRenderPipeline.IsGPUResidentDrawerSupportedByProjectConfiguration());
                Assert.AreEqual(raw, IGPUResidentRenderPipeline.IsGPUResidentDrawerEnabled());
                GPUResidentDrawer.OnSetupAmbientProbe();
                GPUResidentDrawer.PostCullBeginCameraRendering(context);
                void Tick()
                {
                    GPUResidentDrawer.ReinitializeIfNeeded();
                    GPUResidentDrawer.OnSetupAmbientProbe();
                    GPUResidentDrawer.PostCullBeginCameraRendering(context);
                    cmd.Clear();
                }
                for (int i = 0; i < 16; i++) Tick();
                long start = System.GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 128; i++) Tick();
                long allocated = System.GC.GetAllocatedBytesForCurrentThread() - start;
                Assert.AreEqual(0, allocated);
                asset.gpuResidentDrawerMode = GPUResidentDrawerMode.Disabled;
                GPUResidentDrawer.ReinitializeIfNeeded();
                Assert.IsFalse(IGPUResidentRenderPipeline.IsGPUResidentDrawerEnabled());
            }
            finally
            {
                GraphicsSettings.defaultRenderPipeline = previous;
                GPUResidentDrawer.ReinitializeIfNeeded();
                cmd.Release();
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void ViewAndBatchFiltersKeepDirectDrawsOnTheFirstPass()
        {
            var occluder = new OccluderParameters(71);
            var view = new OccluderSubviewUpdate(2);
            var settings = new OcclusionCullingSettings(71, OcclusionTest.TestAll);
            Assert.AreEqual(71, occluder.viewInstanceID);
            Assert.AreEqual(2, view.subviewIndex);
            Assert.AreEqual(occluder.viewInstanceID, settings.viewInstanceID);
            Assert.AreEqual(OcclusionTest.TestAll, settings.occlusionTest);
            Assert.AreEqual(1, settings.instanceMultiplier);
            Assert.AreEqual(uint.MaxValue, OcclusionTest.None.GetBatchLayerMask());
            Assert.AreEqual(uint.MaxValue, OcclusionTest.TestAll.GetBatchLayerMask());
            Assert.AreEqual(BatchLayer.InstanceCullingIndirectMask, OcclusionTest.TestCulled.GetBatchLayerMask());
        }

        [UnityTest]
        public IEnumerator TwoInstancesSelectArraySharedUniformAndCustomValues() => CheckInstances(false);

        [UnityTest]
        public IEnumerator PackedCurrentInverseAndPreviousTransformsKeepHandedness() => CheckInstances(true);

        [UnityTest]
        public IEnumerator PostCullUsesVisibleIndicesAndAmbientWithoutMutatingMaterial()
        {
            var previous = GraphicsSettings.defaultRenderPipeline;
            var oldProbe = RenderSettings.ambientProbe;
            var oldMode = RenderSettings.ambientMode;
            var oldTarget = RenderTexture.active;
            var asset = ScriptableObject.CreateInstance<DrawerAsset>();
            var mesh = new Mesh { vertices = new[] { Vector3.zero, Vector3.right, Vector3.up }, triangles = new[] { 0, 1, 2 } };
            var mat = new Material(Shader.Find("Hidden/CoreSRP/Tests/InstanceReadback")) { enableInstancing = true };
            var cmd = new CommandBuffer();
            var rt = new RenderTexture(64, 32, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var tex = new Texture2D(64, 32, TextureFormat.RGBAFloat, false, true);
            try
            {
                asset.gpuResidentDrawerMode = GPUResidentDrawerMode.InstancedDrawing;
                GraphicsSettings.defaultRenderPipeline = asset;
                GPUResidentDrawer.ReinitializeIfNeeded();
                var probe = new SphericalHarmonicsL2();
                probe[0, 0] = .25f;
                probe[1, 0] = .5f;
                RenderSettings.ambientMode = AmbientMode.Custom;
                RenderSettings.ambientProbe = probe;
                Color expected = new Color(.25f, .5f, 0);
                if (QualitySettings.activeColorSpace == ColorSpace.Gamma) expected = expected.gamma;
                GPUResidentDrawer.OnSetupAmbientProbe();
                rt.Create();
                mat.SetFloat("_UseMatrices", -1);
                mat.SetVector("_Tint", Vector4.one * .5f);
                var words = new uint[28];
                words[16] = (uint)System.BitConverter.SingleToInt32Bits(.125f);
                words[20] = (uint)System.BitConverter.SingleToInt32Bits(.875f);
                words[24] = (uint)System.BitConverter.SingleToInt32Bits(.375f);
                using var batch = new GPUResidentBatcher(mesh, 0, mat, 0, 2, words, new uint[4],
                    new uint[] { 0x80000040u, 0u, 0u, 96u });
                batch.SetDrawState(1u, Vector4.zero, Vector4.one, Vector4.zero);
                var context = new RenderRequestBatcherContext { commandBuffer = cmd, batch = batch };
                uint[] visible = { 1, 0 };
                void Record(RenderTexture target, int count)
                {
                    batch.SetVisible(cmd, visible, count);
                    cmd.SetRenderTarget(target);
                    cmd.ClearRenderTarget(false, true, Color.clear);
                    GPUResidentDrawer.PostCullBeginCameraRendering(context);
                }
                void Warm(int index)
                {
                    cmd.Clear();
                    batch.UpdateData(cmd, 16, words, 16, 1);
                    Record(rt, 1 + (index & 1));
                }
                for (int i = 0; i < 16; i++) Warm(i);
                long start = System.GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 128; i++) Warm(i);
                long bytes = System.GC.GetAllocatedBytesForCurrentThread() - start;
                Debug.Log($"Retained batch bytes {bytes}");
                Assert.AreEqual(0, bytes);
                for (int count = 2; count >= 0; count--)
                {
                    cmd.Clear();
                    Record(rt, count);
                    Graphics.ExecuteCommandBuffer(cmd);
                    yield return null;
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, 64, 32), 0, 0);
                    tex.Apply();
                    var a = tex.GetPixel(6, 16);
                    var b = tex.GetPixel(38, 16);
                    Debug.Log($"Resident visible {count} {a.ToString("F4")} {b.ToString("F4")}");
                    if (BatchRendererGroup.BufferTarget == BatchBufferTarget.RawBuffer && count > 0)
                    {
                        Assert.AreEqual(.875f, a.r, .001f);
                        Assert.AreEqual(count == 2 ? .125f : 0, b.r, .001f);
                        Assert.AreEqual(expected.r, a.g, .001f);
                        Assert.AreEqual(expected.g, a.b, .001f);
                        Assert.AreEqual(.375f, a.a, .001f);
                    }
                    else
                    {
                        Assert.AreEqual(Color.clear, a);
                        Assert.AreEqual(Color.clear, b);
                    }
                }
                if (BatchRendererGroup.BufferTarget == BatchBufferTarget.RawBuffer)
                {
                    var second = RenderTexture.GetTemporary(rt.descriptor);
                    try
                    {
                        cmd.Clear();
                        Record(rt, 1);
                        visible[0] = 0;
                        // Overwrite both slots. Both lists and their backing
                        // payload must be observed in submission order.
                        words[16] = (uint)System.BitConverter.SingleToInt32Bits(.625f);
                        words[20] = (uint)System.BitConverter.SingleToInt32Bits(.75f);
                        batch.UpdateData(cmd, 16, words, 16, 5);
                        Record(second, 1);
                        Graphics.ExecuteCommandBuffer(cmd);
                        yield return null;
                        float ReadRed(RenderTexture target)
                        {
                            RenderTexture.active = target;
                            tex.ReadPixels(new Rect(0, 0, 64, 32), 0, 0);
                            tex.Apply();
                            return tex.GetPixel(6, 16).r;
                        }
                        float firstRed = ReadRed(rt), secondRed = ReadRed(second);
                        Debug.Log($"Pending visibility {firstRed:F4} {secondRed:F4}");
                        Assert.AreEqual(.875f, firstRed, .001f);
                        Assert.AreEqual(.625f, secondRed, .001f);
                    }
                    finally
                    {
                        RenderTexture.active = oldTarget;
                        RenderTexture.ReleaseTemporary(second);
                    }
                }
                Assert.Throws<System.ArgumentOutOfRangeException>(() => batch.UpdateData(cmd, 15, visible, 0, 1));
                Assert.Throws<System.ArgumentOutOfRangeException>(() => batch.UpdateData(cmd, words.Length, visible, 0, 1));
                Assert.AreEqual(.5f, mat.GetVector("_Tint").x);
                Assert.Throws<System.ArgumentOutOfRangeException>(() => batch.SetVisible(cmd, visible, 3));
            }
            finally
            {
                GraphicsSettings.defaultRenderPipeline = previous;
                RenderSettings.ambientProbe = oldProbe;
                RenderSettings.ambientMode = oldMode;
                GPUResidentDrawer.ReinitializeIfNeeded();
                RenderTexture.active = oldTarget;
                cmd.Release();
                rt.Release();
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(mat);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(asset);
            }
        }

        static IEnumerator CheckInstances(bool transforms)
        {
            var mat = new Material(Shader.Find("Hidden/CoreSRP/Tests/InstanceReadback"));
            var rt = new RenderTexture(64, 32, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var tex = new Texture2D(64, 32, TextureFormat.RGBAFloat, false, true);
            var previous = RenderTexture.active;
            var cmd = new CommandBuffer();
            var metadata = new GraphicsBuffer(GraphicsBuffer.Target.Constant, 1, 16);
            var builtins = new GraphicsBuffer(GraphicsBuffer.Target.Constant, 1, 16);
            var buffer = new GraphicsBuffer(GraphicsBuffer.Target.Raw, 100, sizeof(float));
            try
            {
                var data = new float[100];
                data[0] = 17f; // A disabled property must never load this sentinel.
                data[16] = .125f;
                data[20] = .875f;
                data[24] = .375f;
                for (int i = 0; i < 2; i++)
                {
                    float sx = i == 0 ? 1f : -1f;
                    var m = Matrix4x4.TRS(new Vector3(i - .5f, 0, .25f), Quaternion.identity, new Vector3(sx, .75f, 1));
                    void Pack(Matrix4x4 matrix, int start)
                    {
                        for (int j = 0; j < 12; j++)
                            data[start + 12 * i + j] = matrix[j % 3, j / 3];
                    }
                    Pack(m, 28);
                    Pack(m.inverse, 52);
                    m.m03 *= .5f;
                    Pack(m, 76);
                }
                buffer.SetData(data);
                builtins.SetData(new uint[] { 0x80000070u, 0x800000d0u, 0x80000130u, 0u });
                mat.SetConstantBuffer("BuiltinPropertyMetadata", builtins, 0, 16);
                mat.SetFloat("_UseMatrices", transforms ? 1 : 0);
                mat.SetBuffer("unity_DOTSInstanceData", buffer);
                metadata.SetData(new uint[] {0x80000040u, 0u, 0u, 96u});
                mat.SetConstantBuffer("UserPropertyMetadata", metadata, 0, 16);
                mat.SetVector("_Tint", Vector4.one * .5f);
                mat.SetFloat("_Roughness", .25f);
                mat.SetFloat("_Scale", .75f);
                mat.SetFloat("_Reflectance", .75f);
                rt.Create();
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.DrawProcedural(Matrix4x4.identity, mat, 0, MeshTopology.Triangles, 3, 2);
                Graphics.ExecuteCommandBuffer(cmd);
                yield return null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 64, 32), 0, 0);
                tex.Apply();
                var a = tex.GetPixel(6, 16);
                var b = tex.GetPixel(transforms ? 57 : 38, 16);
                Debug.Log($"Resident instances {a.ToString("F4")} {b.ToString("F4")}");
                if (transforms)
                {
                    Assert.AreEqual(.6f, a.r, .001f);
                    Assert.AreEqual(-.6f, b.r, .001f);
                    Assert.AreEqual(.8f, a.g, .001f);
                    Assert.AreEqual(.8f, b.g, .001f);
                    Assert.AreEqual(1, a.b, .001f);
                    Assert.AreEqual(-1, b.b, .001f);
                    Assert.AreEqual(-.25f, a.a, .001f);
                    Assert.AreEqual(.25f, b.a, .001f);
                    Assert.AreEqual(0, tex.GetPixel(38, 16).b, .001f, "Mirrored triangle coverage");
                    yield break;
                }
                Assert.AreEqual(.125f, a.r, .001f);
                Assert.AreEqual(.875f, b.r, .001f);
                foreach (Color c in new[] { a, b })
                {
                    Assert.AreEqual(.375f, c.g, .001f, "Shared element at a nonzero address");
                    Assert.AreEqual(.25f, c.b, .001f, "Material fallback");
                    Assert.AreEqual(.625f, c.a, .001f, "Custom fallback");
                }
            }
            finally
            {
                RenderTexture.active = previous;
                cmd.Release();
                metadata.Dispose();
                builtins.Dispose();
                buffer.Dispose();
                rt.Release();
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(mat);
            }
        }
    }
}
