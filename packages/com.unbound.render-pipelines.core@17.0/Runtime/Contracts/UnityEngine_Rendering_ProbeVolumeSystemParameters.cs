// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial struct ProbeVolumeSystemParameters
    {
        public global::UnityEngine.Rendering.ProbeVolumeBlendingTextureMemoryBudget blendingMemoryBudget;
        [global::System.Obsolete("This field is not used anymore.", false)]
        public global::UnityEngine.Shader fragmentationDebugShader;
        public global::UnityEngine.Rendering.ProbeVolumeTextureMemoryBudget memoryBudget;
        [global::System.Obsolete("This field is not used anymore.", false)]
        public global::UnityEngine.Shader offsetDebugShader;
        [global::System.Obsolete("This field is not used anymore.", false)]
        public global::UnityEngine.Shader probeDebugShader;
        [global::System.Obsolete("This field is not used anymore.", false)]
        public global::UnityEngine.Mesh probeSamplingDebugMesh;
        [global::System.Obsolete("This field is not used anymore.", false)]
        public global::UnityEngine.Shader probeSamplingDebugShader;
        [global::System.Obsolete("This field is not used anymore.", false)]
        public global::UnityEngine.Texture probeSamplingDebugTexture;
        [global::System.Obsolete("This field is not used anymore.", false)]
        public global::UnityEngine.ComputeShader scenarioBlendingShader;
        [global::System.Obsolete("This field is not used anymore.", false)]
        public global::UnityEngine.Rendering.ProbeVolumeSceneData sceneData;
        public global::UnityEngine.Rendering.ProbeVolumeSHBands shBands;
        [global::System.Obsolete("This field is not used anymore.", false)]
        public global::UnityEngine.ComputeShader streamingUploadShader;
        public bool supportDiskStreaming;
        public bool supportGPUStreaming;
        public bool supportScenarioBlending;
        public bool supportScenarios;
        [global::System.Obsolete("This field is not used anymore. Used with the current Shader Stripping Settings. #from(2023.3)", false)]
        public bool supportsRuntimeDebug;
    }
}
