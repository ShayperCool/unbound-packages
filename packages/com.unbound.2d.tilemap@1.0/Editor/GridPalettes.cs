#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    internal class GridPalettes : ScriptableSingleton<GridPalettes>
    {
        private List<GameObject> m_PalettesCache;

        public static List<GameObject> palettes
        {
            get
            {
                if (instance.m_PalettesCache == null)
                    instance.RefreshPalettesCache();
                return instance.m_PalettesCache;
            }
        }

        internal static void CleanCache()
        {
            if (instance.m_PalettesCache != null)
            {
                instance.m_PalettesCache.Clear();
                instance.m_PalettesCache = null;
            }
        }

        private void RefreshPalettesCache()
        {
            if (m_PalettesCache == null)
                m_PalettesCache = new List<GameObject>();
            else
                m_PalettesCache.Clear();

            string[] guids = AssetDatabase.FindAssets("t:GridPalette");
            if (guids == null)
                return;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(path))
                    continue;
                GameObject paletteGo = AssetDatabase.LoadMainAssetAtPath(path) as GameObject;
                if (paletteGo != null && !m_PalettesCache.Contains(paletteGo))
                    m_PalettesCache.Add(paletteGo);
            }
        }
    }
}
#endif
