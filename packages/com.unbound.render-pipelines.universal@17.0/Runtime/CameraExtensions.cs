using UnityEngine;

namespace UnityEngine.Rendering.Universal
{
    public static partial class CameraExtensions
    {
        public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera camera)
        {
            if (camera == null)
                return null;
            if (!camera.TryGetComponent<UniversalAdditionalCameraData>(out var data))
                data = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            return data;
        }

        public static VolumeFrameworkUpdateMode GetVolumeFrameworkUpdateMode(this Camera camera)
        {
            var data = camera.GetUniversalAdditionalCameraData();
            return data != null ? data.volumeFrameworkUpdateModeOption : VolumeFrameworkUpdateMode.UsePipelineSettings;
        }

        public static void SetVolumeFrameworkUpdateMode(this Camera camera, VolumeFrameworkUpdateMode mode)
        {
            var data = camera.GetUniversalAdditionalCameraData();
            if (data != null)
                data.volumeFrameworkUpdateModeOption = mode;
        }

        public static void UpdateVolumeStack(this Camera camera)
        {
            var data = camera.GetUniversalAdditionalCameraData();
            if (data != null)
                UpdateVolumeStack(camera, data);
        }

        public static void UpdateVolumeStack(this Camera camera, UniversalAdditionalCameraData cameraData)
        {
            if (camera == null || cameraData == null)
                return;
            var trigger = cameraData.volumeTrigger != null ? cameraData.volumeTrigger : camera.transform;
            var stack = cameraData.volumeStack ?? VolumeManager.instance.stack;
            VolumeManager.instance.Update(stack, trigger, cameraData.volumeLayerMask);
        }

        public static void DestroyVolumeStack(this Camera camera)
        {
            if (camera != null && camera.TryGetComponent<UniversalAdditionalCameraData>(out var data))
                DestroyVolumeStack(camera, data);
        }

        public static void DestroyVolumeStack(this Camera camera, UniversalAdditionalCameraData cameraData)
        {
            if (cameraData != null)
                cameraData.DisposeOwnedVolumeStack();
        }
    }
}
