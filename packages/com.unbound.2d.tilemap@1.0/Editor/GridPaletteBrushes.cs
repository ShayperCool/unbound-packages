#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    internal class GridPaletteBrushes : ScriptableSingleton<GridPaletteBrushes>
    {
        [SerializeField]
        private List<GridBrushBase> m_Brushes;

        private static readonly List<GridBrushBase> s_EmptyList = new List<GridBrushBase>();

        public static List<GridBrushBase> brushes
        {
            get
            {
                if (instance.m_Brushes == null || instance.m_Brushes.Count == 0)
                    instance.RefreshBrushesCache();
                return instance.m_Brushes ?? s_EmptyList;
            }
        }

        internal static void FlushCache()
        {
            if (instance.m_Brushes != null)
            {
                instance.m_Brushes.Clear();
                instance.m_Brushes = null;
            }
        }

        private void RefreshBrushesCache()
        {
            if (m_Brushes == null)
                m_Brushes = new List<GridBrushBase>();
            else
                m_Brushes.Clear();

            GridBrush defaultBrush = ScriptableObject.CreateInstance<GridBrush>();
            defaultBrush.name = "Default Brush";
            defaultBrush.hideFlags = HideFlags.HideAndDontSave;
            m_Brushes.Add(defaultBrush);

            var customTypes = TypeCache.GetTypesWithAttribute<CustomGridBrushAttribute>();
            var defaultOverrideBrushes = new List<GridBrushBase>();

            for (int i = 0; i < customTypes.Count; i++)
            {
                Type type = customTypes[i];
                if (type == null || type.IsAbstract || !typeof(GridBrushBase).IsAssignableFrom(type))
                    continue;
                if (type == typeof(GridBrush))
                    continue;

                var attrs = type.GetCustomAttributes(typeof(CustomGridBrushAttribute), false);
                if (attrs == null || attrs.Length == 0)
                    continue;

                var attr = (CustomGridBrushAttribute)attrs[0];
                if (!attr.hideDefaultInstance)
                {
                    var brushInstance = ScriptableObject.CreateInstance(type) as GridBrushBase;
                    if (brushInstance != null)
                    {
                        brushInstance.name = string.IsNullOrEmpty(attr.defaultName) ? type.Name : attr.defaultName;
                        brushInstance.hideFlags = HideFlags.HideAndDontSave;
                        if (attr.defaultBrush)
                            defaultOverrideBrushes.Add(brushInstance);
                        else
                            m_Brushes.Add(brushInstance);
                    }
                }

                if (!attr.hideAssetInstances)
                {
                    string[] guids = AssetDatabase.FindAssets("t:" + type.Name);
                    if (guids != null)
                    {
                        for (int g = 0; g < guids.Length; g++)
                        {
                            string path = AssetDatabase.GUIDToAssetPath(guids[g]);
                            if (string.IsNullOrEmpty(path))
                                continue;
                            var asset = AssetDatabase.LoadAssetAtPath(path, type) as GridBrushBase;
                            if (asset != null && !m_Brushes.Contains(asset))
                                m_Brushes.Add(asset);
                        }
                    }
                }
            }

            if (defaultOverrideBrushes.Count == 1)
            {
                m_Brushes.Insert(0, defaultOverrideBrushes[0]);
            }
            else
            {
                for (int i = 0; i < defaultOverrideBrushes.Count; i++)
                    m_Brushes.Add(defaultOverrideBrushes[i]);
            }
        }
    }
}
#endif
