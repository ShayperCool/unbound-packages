using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    [GenerateHLSL]
    public static class ShaderOptions
    {
        public const int k_MaxVisibleLightCountLowEndMobile = 16;
        public const int k_MaxVisibleLightCountMobile = 32;
        public const int k_MaxVisibleLightCountDesktop = 256;
    }
}
