// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial struct CommandBufferHelpers
    {
        public static void VFXManager_ProcessCameraCommand(global::UnityEngine.Camera cam, global::UnityEngine.Rendering.UnsafeCommandBuffer cmd, global::UnityEngine.VFX.VFXCameraXRSettings camXRSettings, global::UnityEngine.Rendering.CullingResults results)
        {
            if (cmd != null && cmd.m_WrappedCommandBuffer != null)
                global::UnityEngine.VFX.VFXManager.ProcessCameraCommand(cam, cmd.m_WrappedCommandBuffer, camXRSettings, results);
        }
    }
}
