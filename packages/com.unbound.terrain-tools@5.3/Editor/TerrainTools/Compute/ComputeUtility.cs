using System.Collections.Generic;
using UnityEngine;

internal static class ComputeUtility
{
    private static readonly Dictionary<string, ComputeShader> s_Cache = new Dictionary<string, ComputeShader>();

    public static ComputeShader GetComputeShader(string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;

        if (s_Cache.TryGetValue(name, out ComputeShader cached) && cached != null)
            return cached;

        string path = $"Packages/com.unity.terrain-tools/Editor/TerrainTools/Compute/{name}.compute";
        ComputeShader cs = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(path);
        if (cs == null)
        {
            path = $"Packages/com.unbound.terrain-tools/Editor/TerrainTools/Compute/{name}.compute";
            cs = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(path);
        }
        if (cs != null)
            s_Cache[name] = cs;
        return cs;
    }
}
