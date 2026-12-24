using UnityEngine;

namespace UnityEditor.ShaderGraph
{
    [FilePath("ProjectSettings/ShaderGraphSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal class ShaderGraphProjectSettings : ScriptableSingleton<ShaderGraphProjectSettings>
    {
        [SerializeField] internal int shaderVariantLimit = 2048;
        [SerializeField] internal bool overrideShaderVariantLimit = false;
        [SerializeField] internal int customInterpolatorErrorThreshold = 32;
        [SerializeField] internal int customInterpolatorWarningThreshold = 16;
        [SerializeField] internal ShaderGraphHeatmapValues customHeatmapValues;

        internal void SaveSettings()
        {
            Save(true);
        }
    }
}
