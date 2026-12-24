using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEditor.TerrainTools
{
    public static class FilterUtility
    {
        public enum BuiltinPasses
        {
            Abs = 0,
            Add = 1,
            Clamp = 2,
            Complement = 3,
            Max = 4,
            Min = 5,
            Negate = 6,
            Power = 7,
            Remap = 8,
            Multiply = 9,
            Layer = 10,
        }

        public static readonly string filterPreviewKeyword = "TERRAINTOOLS_FILTERS_ENABLED";

        private static Material s_BuiltinMaterial;
        private static Material s_BlendModesMaterial;

        public static GraphicsFormat defaultFormat
        {
            get
            {
                if (SystemInfo.IsFormatSupported(GraphicsFormat.R16_SFloat, FormatUsage.Render))
                    return GraphicsFormat.R16_SFloat;
                if (SystemInfo.IsFormatSupported(GraphicsFormat.R16_UNorm, FormatUsage.Render))
                    return GraphicsFormat.R16_UNorm;
                return Terrain.heightmapFormat;
            }
        }

        public static Material builtinMaterial
        {
            get
            {
                if (s_BuiltinMaterial == null)
                {
                    Shader shader = Shader.Find("Hidden/TerrainTools/Filters");
                    if (shader != null)
                    {
                        s_BuiltinMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    }
                }
                return s_BuiltinMaterial;
            }
        }

        public static Material blendModesMaterial
        {
            get
            {
                if (s_BlendModesMaterial == null)
                {
                    Shader shader = Shader.Find("Hidden/TerrainTools/BlendModes");
                    if (shader != null)
                    {
                        s_BlendModesMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    }
                }
                return s_BlendModesMaterial;
            }
        }

        public static T CreateInstance<T>() where T : Filter
        {
            T instance = ScriptableObject.CreateInstance<T>();
            if (instance != null)
            {
                instance.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            }
            return instance;
        }

        public static Filter CreateInstance(Type t)
        {
            if (t == null || !typeof(Filter).IsAssignableFrom(t))
                return null;

            Filter instance = ScriptableObject.CreateInstance(t) as Filter;
            if (instance != null)
            {
                instance.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            }
            return instance;
        }
    }
}
