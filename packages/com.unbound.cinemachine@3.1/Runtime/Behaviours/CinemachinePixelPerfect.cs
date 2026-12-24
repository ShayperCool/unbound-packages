using UnityEngine;
#if CINEMACHINE_URP
using UnityEngine.Rendering.Universal;
#elif CINEMACHINE_PIXEL_PERFECT_2_0_3
using UnityEngine.U2D;
#endif

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachinePixelPerfect : CinemachineExtension
    {
        public CinemachinePixelPerfect() { }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body)
                return;

            var brain = CinemachineCore.FindPotentialTargetBrain(vcam);
            if (brain == null || brain.OutputCamera == null)
                return;

#if CINEMACHINE_URP
            if (brain.OutputCamera.TryGetComponent<PixelPerfectCamera>(out var ppc) && ppc.enabled && ppc.assetsPPU > 0)
            {
                if (ppc.upscaleRT || ppc.cropFrame != PixelPerfectCamera.CropFrame.None)
                {
                    if (ppc.refResolutionY > 0)
                        state.Lens.OrthographicSize = ppc.refResolutionY / (2f * ppc.assetsPPU);
                }
                else
                {
                    float ratio = ppc.pixelRatio > 0 ? ppc.pixelRatio : 1f;
                    int screenH = Screen.height > 0 ? Screen.height : ppc.refResolutionY;
                    if (screenH > 0)
                        state.Lens.OrthographicSize = screenH / (2f * ppc.assetsPPU * ratio);
                }
            }
#elif CINEMACHINE_PIXEL_PERFECT_2_0_3
            if (brain.OutputCamera.TryGetComponent<PixelPerfectCamera>(out var ppc) && ppc.enabled && ppc.assetsPPU > 0)
            {
                if (ppc.upscaleRT || ppc.cropFrameX || ppc.cropFrameY)
                {
                    if (ppc.refResolutionY > 0)
                        state.Lens.OrthographicSize = ppc.refResolutionY / (2f * ppc.assetsPPU);
                }
                else
                {
                    float ratio = ppc.pixelRatio > 0 ? ppc.pixelRatio : 1f;
                    int screenH = Screen.height > 0 ? Screen.height : ppc.refResolutionY;
                    if (screenH > 0)
                        state.Lens.OrthographicSize = screenH / (2f * ppc.assetsPPU * ratio);
                }
            }
#endif
        }
    }
}
