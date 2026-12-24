namespace UnityEngine.Rendering
{
    public partial class GPUResidentDrawer
    {
        static int s_PipelineId;
        static bool s_Enabled;
        static SHCoefficients s_Ambient;
        static bool s_AmbientValid;
        static readonly int ProbeAr = Shader.PropertyToID("unity_DOTS_SHAr");
        static readonly int ProbeAg = Shader.PropertyToID("unity_DOTS_SHAg");
        static readonly int ProbeAb = Shader.PropertyToID("unity_DOTS_SHAb");
        static readonly int ProbeBr = Shader.PropertyToID("unity_DOTS_SHBr");
        static readonly int ProbeBg = Shader.PropertyToID("unity_DOTS_SHBg");
        static readonly int ProbeBb = Shader.PropertyToID("unity_DOTS_SHBb");
        static readonly int ProbeC = Shader.PropertyToID("unity_DOTS_SHC");

        public static bool IsEnabled() => s_Enabled;
        public static bool IsInstanceOcclusionCullingEnabled() => false;
        public static bool IsProjectSupported() => IsProjectSupported(out _, out _);
        public static bool IsProjectSupported(out string message, out LogType severity)
        {
            severity = LogType.Warning;
            if (!SystemInfo.supportsInstancing || !SystemInfo.supportsComputeShaders ||
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.OpenGLES3)
            {
                message = "The resident drawer requires instancing and compute shaders on a non-ES device.";
                return false;
            }
            if (BatchRendererGroup.BufferTarget != BatchBufferTarget.RawBuffer)
            {
                message = "The resident drawer requires raw instance buffers.";
                return false;
            }
            message = null;
            severity = LogType.Log;
            return true;
        }

        public static void ReinitializeIfNeeded()
        {
            var asset = GraphicsSettings.currentRenderPipeline;
            bool enabled = false;
            if (asset && asset is IGPUResidentRenderPipeline pipeline &&
                pipeline.gpuResidentDrawerMode == GPUResidentDrawerMode.InstancedDrawing &&
                (Application.isPlaying || pipeline.gpuResidentDrawerSettings.allowInEditMode))
                enabled = IsProjectSupported() && pipeline.IsGPUResidentDrawerSupportedBySRP(false);

            int id = enabled ? asset.GetInstanceID() : 0;
            if (id == s_PipelineId && s_Enabled == enabled) return;
            s_Enabled = enabled;
            s_PipelineId = id;
            TrackScene(enabled);
            s_AmbientValid = false;
            s_Ambient = default;
        }

        public static void OnSetupAmbientProbe()
        {
            if (!s_Enabled) return;
            s_Ambient = new SHCoefficients(RenderSettings.ambientProbe);
            s_AmbientValid = true;
        }

        public static void PostCullBeginCameraRendering(RenderRequestBatcherContext context)
        {
            if (!s_Enabled || context.commandBuffer == null) return;
            if (!s_AmbientValid) OnSetupAmbientProbe();
            var cmd = context.commandBuffer;
            cmd.SetGlobalVector(ProbeAr, s_Ambient.SHAr);
            cmd.SetGlobalVector(ProbeAg, s_Ambient.SHAg);
            cmd.SetGlobalVector(ProbeAb, s_Ambient.SHAb);
            cmd.SetGlobalVector(ProbeBr, s_Ambient.SHBr);
            cmd.SetGlobalVector(ProbeBg, s_Ambient.SHBg);
            cmd.SetGlobalVector(ProbeBb, s_Ambient.SHBb);
            cmd.SetGlobalVector(ProbeC, s_Ambient.SHC);
            context.batch?.Submit(cmd);
        }
    }
}
