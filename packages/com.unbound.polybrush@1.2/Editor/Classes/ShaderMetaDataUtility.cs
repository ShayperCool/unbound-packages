// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.IO;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal static class ShaderMetaDataUtility
    {
        internal static AttributeLayout[] ReadMetaData(Shader shader)
        {
            if (shader == null)
                return null;

            string path = PolyShaderUtil.GetMetaDataPath(shader);
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;

            string json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
                return null;

            var container = ScriptableObject.CreateInstance<AttributeLayoutContainer>();
            try
            {
                JsonUtility.FromJsonOverwrite(json, container);
                return container.attributes;
            }
            finally
            {
                Object.DestroyImmediate(container);
            }
        }

        internal static bool WriteMetaData(AttributeLayoutContainer container, string assetPath)
        {
            if (container == null || string.IsNullOrEmpty(assetPath))
                return false;

            string json = JsonUtility.ToJson(container, true);
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(assetPath, json);
            AssetDatabase.ImportAsset(assetPath);
            return true;
        }
    }
}
