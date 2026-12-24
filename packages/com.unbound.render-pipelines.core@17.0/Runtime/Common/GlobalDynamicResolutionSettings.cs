// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    public partial struct GlobalDynamicResolutionSettings
    {
        public global::UnityEngine.Rendering.DynamicResolutionHandler.UpsamplerScheduleType DLSSInjectionPoint;
        public uint DLSSPerfQualitySetting;
        public float DLSSSharpness;
        public bool DLSSUseOptimalSettings;
        public bool FSR2EnableSharpness;
        public global::UnityEngine.Rendering.DynamicResolutionHandler.UpsamplerScheduleType FSR2InjectionPoint;
        public uint FSR2QualitySetting;
        public float FSR2Sharpness;
        public bool FSR2UseOptimalSettings;
        public global::UnityEngine.Rendering.DynamicResolutionHandler.UpsamplerScheduleType STPInjectionPoint;
        public global::UnityEngine.Rendering.DynamicResolutionHandler.UpsamplerScheduleType TAAUInjectionPoint;
        public global::System.Collections.Generic.List<global::UnityEngine.Rendering.AdvancedUpscalers> advancedUpscalersByPriority;
        public global::UnityEngine.Rendering.DynamicResolutionHandler.UpsamplerScheduleType defaultInjectionPoint;
        public global::UnityEngine.Rendering.DynamicResolutionType dynResType;
        [global::System.Obsolete("Obsolete, used only for data migration. Use the advancedUpscalersByPriority list instead to add the proper supported advanced upscaler by priority.", false)]
        public bool enableDLSS;
        public bool enabled;
        public bool forceResolution;
        public float forcedPercentage;
        public bool fsrOverrideSharpness;
        public float fsrSharpness;
        public float lowResSSGIMinimumThreshold;
        public float lowResTransparencyMinimumThreshold;
        public float lowResVolumetricCloudsMinimumThreshold;
        public float maxPercentage;
        public float minPercentage;
        public float rayTracingHalfResThreshold;
        public global::UnityEngine.Rendering.DynamicResUpscaleFilter upsampleFilter;
        public bool useMipBias;
    }
}
