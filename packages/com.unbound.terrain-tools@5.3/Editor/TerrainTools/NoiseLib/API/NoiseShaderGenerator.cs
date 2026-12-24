using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal abstract class NoiseShaderGenerator<T> : ScriptableObject where T : NoiseShaderGenerator<T>
    {
        public abstract string GetShaderName(string fractalName);
    }
}
