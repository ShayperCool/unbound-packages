using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class BrushJitterHandler
    {
        public float JitterValue(float value, float jitter, float min, float max)
        {
            if (jitter <= 0f)
                return Mathf.Clamp(value, min, max);
            float offset = (UnityEngine.Random.value * 2f - 1f) * jitter * (max - min) * 0.5f;
            return Mathf.Clamp(value + offset, min, max);
        }
    }
}
