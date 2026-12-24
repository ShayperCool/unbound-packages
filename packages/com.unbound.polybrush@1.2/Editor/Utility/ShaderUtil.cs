// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal static class PolyShaderUtil
    {
        internal static string GetMetaDataPath(Shader shader)
        {
            if (shader == null)
                return string.Empty;

            string shaderPath = AssetDatabase.GetAssetPath(shader);
            if (string.IsNullOrEmpty(shaderPath))
                return string.Empty;

            return shaderPath + ".pbs.json";
        }

        internal static bool SupportsVertexColors(Material material)
        {
            if (material == null || material.shader == null)
                return false;

            string name = material.shader.name ?? string.Empty;
            return name.IndexOf("Vertex", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Polybrush", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Particles", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Sprites", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static List<string> GetTexturePropertyNames(Shader shader)
        {
            var names = new List<string>();
            if (shader == null)
                return names;

            int count = ShaderUtil.GetPropertyCount(shader);
            for (int i = 0; i < count; i++)
            {
                if (ShaderUtil.GetPropertyType(shader, i) == ShaderUtil.ShaderPropertyType.TexEnv)
                    names.Add(ShaderUtil.GetPropertyName(shader, i));
            }
            return names;
        }

        internal static AttributeLayout[] GetAttributeLayout(Material material)
        {
            if (material == null || material.shader == null)
                return System.Array.Empty<AttributeLayout>();

            AttributeLayout[] fromMeta = ShaderMetaDataUtility.ReadMetaData(material.shader);
            if (fromMeta != null && fromMeta.Length > 0)
            {
                PopulatePreviewTextures(material, fromMeta);
                return fromMeta;
            }

            List<string> texProps = GetTexturePropertyNames(material.shader);
            int count = Mathf.Min(texProps.Count, 4);
            var layouts = new AttributeLayout[count];
            for (int i = 0; i < count; i++)
            {
                string prop = texProps[i];
                Texture2D preview = material.HasProperty(prop) ? material.GetTexture(prop) as Texture2D : null;
                layouts[i] = new AttributeLayout(
                    MeshChannel.Color,
                    (ComponentIndex)i,
                    AttributeLayout.NormalizedRange,
                    AttributeLayout.DefaultMask,
                    prop,
                    preview)
                {
                    isBaseTexture = (i == 0)
                };
            }
            return layouts;
        }

        internal static void PopulatePreviewTextures(Material material, AttributeLayout[] layouts)
        {
            if (material == null || layouts == null)
                return;

            for (int i = 0; i < layouts.Length; i++)
            {
                var attr = layouts[i];
                if (attr != null && !string.IsNullOrEmpty(attr.propertyTarget) && material.HasProperty(attr.propertyTarget))
                    attr.previewTexture = material.GetTexture(attr.propertyTarget) as Texture2D;
            }
        }
    }
}
