#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    internal class GridBrushPickStoreSettings : ScriptableObject
    {
        [SerializeField]
        public GridBrushPickStore m_UserPickStore;
    }

    internal class GridBrushPickStoreSettingsProvider : ScriptableSingleton<GridBrushPickStoreSettingsProvider>
    {
        [SerializeField]
        private GridBrushPickStore m_PickStorePreference;

        [SerializeField]
        private GridBrushPickStoreSettings m_PickStoreSettings;

        internal GridBrushPickStore pickStorePreference
        {
            get => m_PickStorePreference;
            set => m_PickStorePreference = value;
        }

        internal GridBrushPickStoreSettings pickStoreSettings
        {
            get => m_PickStoreSettings;
            set => m_PickStoreSettings = value;
        }
    }
}
#endif
