using UnityEngine;

namespace UnityEngine.Rendering.Universal
{
    public static partial class LightExtensions
    {
        public static UniversalAdditionalLightData GetUniversalAdditionalLightData(this Light light)
        {
            if (light == null)
                return null;
            if (!light.TryGetComponent<UniversalAdditionalLightData>(out var data))
                data = light.gameObject.AddComponent<UniversalAdditionalLightData>();
            return data;
        }
    }
}
