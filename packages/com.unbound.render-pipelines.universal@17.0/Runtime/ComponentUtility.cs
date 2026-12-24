using UnityEngine;

namespace UnityEngine.Rendering.Universal
{
    public static partial class ComponentUtility
    {
        public static bool IsUniversalCamera(Camera camera)
        {
            return camera != null && camera.TryGetComponent<UniversalAdditionalCameraData>(out _);
        }

        public static bool IsUniversalLight(Light light)
        {
            return light != null && light.TryGetComponent<UniversalAdditionalLightData>(out _);
        }
    }
}
