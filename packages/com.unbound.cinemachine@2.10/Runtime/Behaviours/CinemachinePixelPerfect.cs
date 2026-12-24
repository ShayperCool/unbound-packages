// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_PIXEL_PERFECT_2_0_3 || CINEMACHINE_URP
using UnityEngine;

namespace Cinemachine
{
    [AddComponentMenu("")]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachinePixelPerfect.html")]
    public class CinemachinePixelPerfect : CinemachineExtension
    {
        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body)
                return;

            CinemachineBrain brain = CinemachineCore.Instance.FindPotentialTargetBrain(vcam);
            if (brain == null || !brain.IsLive(vcam))
                return;

#if CINEMACHINE_URP
            brain.TryGetComponent(out UnityEngine.Rendering.Universal.PixelPerfectCamera pixelPerfectCamera);
            if (pixelPerfectCamera == null || !pixelPerfectCamera.isActiveAndEnabled)
                return;
            LensSettings lens = state.Lens;
            lens.OrthographicSize = pixelPerfectCamera.orthographicSize;
            state.Lens = lens;
#elif CINEMACHINE_PIXEL_PERFECT_2_0_3
            brain.TryGetComponent(out UnityEngine.U2D.PixelPerfectCamera pixelPerfectCamera);
            if (pixelPerfectCamera == null || !pixelPerfectCamera.isActiveAndEnabled)
                return;
            LensSettings lens = state.Lens;
            lens.OrthographicSize = pixelPerfectCamera.orthographicSize;
            state.Lens = lens;
#endif
        }
    }
}
#endif
