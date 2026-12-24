// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.IO;
using UnityEditor;
using UnityEngine;

public class PolyAsset : ScriptableObject
{
    protected virtual void Reset()
    {
        string assetPath = AssetDatabase.GetAssetPath(this);
        if (!string.IsNullOrEmpty(assetPath))
            name = Path.GetFileNameWithoutExtension(assetPath);
    }
}
