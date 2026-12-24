using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace UnityEditor.Rendering.Universal
{
    internal static class URP2DConverterUtility
    {
    public static bool IsPrefabOrScenePath(string path, string extension)
    {
        if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(extension))
            return false;
        return path.EndsWith(extension, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsPrefabPath(string path)
        => IsPrefabOrScenePath(path, ".prefab");

    public static bool IsScenePath(string path)
        => IsPrefabOrScenePath(path, ".unity");

    public static bool IsPSB(string path)
        => IsPrefabOrScenePath(path, ".psb");

    public static bool IsSceneOrPrefab(string path)
        => IsPrefabPath(path) || IsScenePath(path);

    public static bool IsUsingURP()
        => GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset;

    public static bool IsUsing2DRenderer()
    {
        var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (asset == null)
            return false;
        return asset.scriptableRenderer is Renderer2D;
    }

    public static bool IsBuiltIn(Material material)
    {
        if (material == null || material.shader == null)
            return false;
        string name = material.shader.name;
        return name == "Sprites/Default"
            || name == "Sprites/Diffuse"
            || name == "Sprites/Mask"
            || name.StartsWith("Legacy Shaders/", StringComparison.Ordinal)
            || name == "Standard";
    }

    public static bool IsAssetEditable(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath))
            return false;
        if (assetPath.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase))
            return false;
        return File.Exists(assetPath);
    }

    public static bool CheckAndCheckoutFile(string assetPath)
        => IsAssetEditable(assetPath);

    public static bool PrepareAssetForConversion(string assetPath, out string errorMessage)
    {
        if (!IsAssetEditable(assetPath))
        {
            errorMessage = $"Asset at '{assetPath}' is read-only or does not exist.";
            return false;
        }
        errorMessage = string.Empty;
        return true;
    }

    public static string GetPath(UnityEngine.Object obj)
        => obj != null ? AssetDatabase.GetAssetPath(obj) : string.Empty;

    public static string[] GetAllPrefabs()
    {
        var guids = AssetDatabase.FindAssets("t:Prefab");
        var paths = new string[guids.Length];
        for (int i = 0; i < guids.Length; i++)
            paths[i] = AssetDatabase.GUIDToAssetPath(guids[i]);
        return paths;
    }

    public static string[] GetAllScenes()
    {
        var guids = AssetDatabase.FindAssets("t:Scene");
        var paths = new string[guids.Length];
        for (int i = 0; i < guids.Length; i++)
            paths[i] = AssetDatabase.GUIDToAssetPath(guids[i]);
        return paths;
    }

    public static bool UpgradePrefab(string prefabPath, Func<GameObject, bool> upgradeAction)
    {
        if (upgradeAction == null || !IsAssetEditable(prefabPath))
            return false;
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (root == null)
            return false;
        bool modified = upgradeAction(root);
        if (modified)
        {
            EditorUtility.SetDirty(root);
            AssetDatabase.SaveAssets();
        }
        return modified;
    }

    public static string UpgradePrefab(string prefabPath, Action<GameObject> upgradeAction)
    {
        if (upgradeAction == null)
            return "Upgrade action is null.";
        if (!IsAssetEditable(prefabPath))
            return $"Asset at '{prefabPath}' is read-only or does not exist.";
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (root == null)
            return $"Failed to load prefab at '{prefabPath}'.";
        upgradeAction(root);
        EditorUtility.SetDirty(root);
        AssetDatabase.SaveAssets();
        return string.Empty;
    }

    public static bool UpgradeScene(string scenePath, Func<GameObject, bool> upgradeAction)
    {
        if (upgradeAction == null || !IsAssetEditable(scenePath))
            return false;
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
            return false;
        bool modified = false;
        var roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (upgradeAction(roots[i]))
                modified = true;
        }
        if (modified)
            EditorSceneManager.SaveScene(scene);
        return modified;
    }

    public static string UpgradeScene(string scenePath, Action<GameObject> upgradeAction)
    {
        if (upgradeAction == null)
            return "Upgrade action is null.";
        if (!IsAssetEditable(scenePath))
            return $"Scene at '{scenePath}' is read-only or does not exist.";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
            return $"Failed to open scene at '{scenePath}'.";
        var roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
            upgradeAction(roots[i]);
        EditorSceneManager.SaveScene(scene);
        return string.Empty;
    }

    public static bool UpgradeObjectInPrefab(string prefabPath, Func<GameObject, bool> upgradeAction)
        => UpgradePrefab(prefabPath, upgradeAction);

    public static bool UpgradeObjectInScene(string scenePath, Func<GameObject, bool> upgradeAction)
        => UpgradeScene(scenePath, upgradeAction);

    public static bool UpgradeGameObject(GameObject go, Func<GameObject, bool> upgradeAction)
    {
        if (go == null || upgradeAction == null)
            return false;
        return upgradeAction(go);
    }
    }
}
