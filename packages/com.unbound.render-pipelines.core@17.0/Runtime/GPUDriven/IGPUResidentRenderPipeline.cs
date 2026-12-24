namespace UnityEngine.Rendering
{
    public partial interface IGPUResidentRenderPipeline
    {
        GPUResidentDrawerMode gpuResidentDrawerMode { get; set; }
        GPUResidentDrawerSettings gpuResidentDrawerSettings { get; }

        public static bool IsGPUResidentDrawerEnabled() => GPUResidentDrawer.IsEnabled();

        public static bool IsGPUResidentDrawerSupportedByProjectConfiguration(bool logReason = false)
        {
            bool supports = GPUResidentDrawer.IsProjectSupported(out string message, out LogType severity);
            if (logReason && !supports)
                Debug.unityLogger.Log(severity, message);
            return supports;
        }

        bool IsGPUResidentDrawerSupportedBySRP(bool logReason = false)
        {
            bool supports = IsGPUResidentDrawerSupportedBySRP(out string message, out LogType severity);
            if (!supports && logReason)
                Debug.unityLogger.Log(severity, message);
            return supports;
        }

        bool IsGPUResidentDrawerSupportedBySRP(out string message, out LogType severity) =>
            GPUResidentDrawer.IsProjectSupported(out message, out severity);

        public static void ReinitializeGPUResidentDrawer() => GPUResidentDrawer.ReinitializeIfNeeded();
    }
}
