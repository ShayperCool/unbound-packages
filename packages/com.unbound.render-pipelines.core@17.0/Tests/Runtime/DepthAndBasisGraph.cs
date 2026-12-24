using System.Collections;
using NUnit.Framework;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Tests
{
    internal sealed class ReadbackAsset : RenderPipelineAsset<ReadbackPipeline>
    {
        public System.Action<ScriptableRenderContext, Camera> draw;
        protected override RenderPipeline CreatePipeline() => new ReadbackPipeline(this);
    }

    internal sealed class ReadbackPipeline : RenderPipeline
    {
        readonly ReadbackAsset asset;
        public ReadbackPipeline(ReadbackAsset asset) => this.asset = asset;
        protected override void Render(ScriptableRenderContext context, Camera[] cameras)
        {
            foreach (var camera in cameras)
                asset.draw(context, camera);
        }
    }


    public sealed class PublishedDepthTests
    {
        sealed class DrawData { public Material material; }

        static void Draw(DrawData data, RasterGraphContext ctx)
        {
            ctx.cmd.DrawProcedural(Matrix4x4.identity, data.material, 0, MeshTopology.Triangles, 3);
        }

        [UnityTest]
        public IEnumerator PublishedDepthDoesNotLeakIntoTheNextDraw()
        {
            const int width = 64, height = 32;
            int prop = Shader.PropertyToID("_PublishedDepth");
            var saved = Shader.GetGlobalTexture(prop);
            var pipeline = GraphicsSettings.defaultRenderPipeline;
            var prior = RenderTexture.active;
            var asset = ScriptableObject.CreateInstance<ReadbackAsset>();
            var go = new GameObject("Depth publication");
            var camera = go.AddComponent<Camera>();
            camera.enabled = false;
            var graph = new RenderGraph("Depth visibility");
            var handles = new RTHandleSystem();
            handles.Initialize(width, height);
            var depth = handles.Alloc(width, height, colorFormat: GraphicsFormat.R32_SFloat);
            var output = handles.Alloc(width, height, colorFormat: GraphicsFormat.R32G32B32A32_SFloat);
            var read = new Texture2D(width, height, TextureFormat.RGBAFloat, false, true);
            var writer = new Material(Shader.Find("Hidden/CoreSRP/Tests/DepthAndBasis"));
            var sample = new Material(writer.shader);
            try
            {
                writer.SetFloat("_Operation", 7);
                sample.SetFloat("_Operation", 8);
                Shader.SetGlobalTexture(prop, Texture2D.grayTexture);
                asset.draw = (context, cam) =>
                {
                    if (camera != cam) return;
                    var cmd = CommandBufferPool.Get("Depth visibility");
                    try
                    {
                        graph.BeginRecording(new RenderGraphParameters
                        {
                            executionName = "Depth visibility", scriptableRenderContext = context,
                            commandBuffer = cmd, currentFrameIndex = Time.frameCount
                        });
                        var source = graph.ImportTexture(depth);
                        var target = graph.ImportTexture(output);
                        using (var builder = graph.AddRasterRenderPass<DrawData>("Publish", out var pass))
                        {
                            pass.material = writer;
                            builder.SetRenderAttachment(source, 0);
                            builder.SetGlobalTextureAfterPass(source, prop);
                            builder.SetRenderFunc<DrawData>(Draw);
                        }
                        using (var builder = graph.AddRasterRenderPass<DrawData>("Sample", out var pass))
                        {
                            pass.material = sample;
                            builder.UseGlobalTexture(prop);
                            builder.SetRenderAttachment(target, 0);
                            builder.SetRenderFunc<DrawData>(Draw);
                        }
                        graph.EndRecordingAndExecute();
                        graph.EndFrame();
                        context.ExecuteCommandBuffer(cmd);
                        context.Submit();
                    }
                    finally { CommandBufferPool.Release(cmd); }
                };
                GraphicsSettings.defaultRenderPipeline = asset;
                yield return null;
                camera.Render();
                yield return null;
                // Both phases use the same fade. The graph sees the real depth.
                // The next draw sees black, even if the RT is still alive.
                for (int phase = 0; phase < 2; ++phase)
                {
                    if (phase == 1)
                    {
                        Graphics.Blit(Texture2D.whiteTexture, output.rt, sample);
                        yield return null;
                    }
                    RenderTexture.active = output.rt;
                    read.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    read.Apply();
                    RenderTexture.active = prior;
                    float raw = phase == 0 ? .375f : 0;
                    float eye = phase == 0 ? 64f / 29 : 8;
                    ReadbackChecks.CheckImage(read.GetPixels(), width, height, (x, y) =>
                        new Color(raw, eye, Mathf.Clamp01(eye - (.5f + y / 16f))),
                        $"Published depth phase {phase}", 1e-6f, 2e-6f, 2e-6f);
                }
            }
            finally
            {
                Shader.SetGlobalTexture(prop, saved);
                GraphicsSettings.defaultRenderPipeline = pipeline;
                RenderTexture.active = prior;
                graph.Cleanup();
                depth.Release();
                output.Release();
                handles.Dispose();
                Object.DestroyImmediate(read);
                Object.DestroyImmediate(writer);
                Object.DestroyImmediate(sample);
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(asset);
            }
        }
    }
}
