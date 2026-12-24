#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal class SpriteEditorMenuSetting : ScriptableObject
    {
        public enum SlicingType
        {
            Automatic = 0,
            GridByCellSize = 1,
            GridByCellCount = 2,
            IsometricGrid = 3
        }

        [SerializeField]
        public Vector2 gridCellCount = new Vector2(1f, 1f);

        [SerializeField]
        public Vector2 gridSpriteSize = new Vector2(64f, 64f);

        [SerializeField]
        public Vector2 gridSpriteOffset = Vector2.zero;

        [SerializeField]
        public Vector2 gridSpritePadding = Vector2.zero;

        [SerializeField]
        public Vector2 pivot = new Vector2(0.5f, 0.5f);

        [SerializeField]
        public int autoSlicingMethod = 0;

        [SerializeField]
        public int spriteAlignment = 0;

        [SerializeField]
        public SlicingType slicingType = SlicingType.Automatic;

        [SerializeField]
        public bool keepEmptyRects = false;

        [SerializeField]
        public bool isAlternate = false;
    }

    internal class SpriteEditorMenu : EditorWindow
    {
        private SpriteEditorMenuSetting m_Setting;
        private SpriteFrameModule m_SpriteFrameModule;

        internal void Init(SpriteFrameModule module)
        {
            m_SpriteFrameModule = module;
            if (m_Setting == null)
            {
                m_Setting = ScriptableObject.CreateInstance<SpriteEditorMenuSetting>();
                m_Setting.hideFlags = HideFlags.HideAndDontSave;
            }
        }

        private void OnDisable()
        {
            if (m_Setting != null)
            {
                DestroyImmediate(m_Setting);
                m_Setting = null;
            }
        }

        private void OnGUI()
        {
            if (m_Setting == null || m_SpriteFrameModule == null)
                return;

            m_Setting.slicingType = (SpriteEditorMenuSetting.SlicingType)EditorGUILayout.EnumPopup("Type", m_Setting.slicingType);
            if (GUILayout.Button("Slice"))
            {
                var method = (SpriteFrameModule.AutoSlicingMethod)m_Setting.autoSlicingMethod;
                switch (m_Setting.slicingType)
                {
                    case SpriteEditorMenuSetting.SlicingType.Automatic:
                        m_SpriteFrameModule.DoAutomaticSlicing(4, m_Setting.spriteAlignment, m_Setting.pivot, method);
                        break;
                    case SpriteEditorMenuSetting.SlicingType.GridByCellSize:
                        m_SpriteFrameModule.DoGridSlicing(m_Setting.gridSpriteSize, m_Setting.gridSpriteOffset, m_Setting.gridSpritePadding, m_Setting.spriteAlignment, m_Setting.pivot, method, m_Setting.keepEmptyRects);
                        break;
                    case SpriteEditorMenuSetting.SlicingType.GridByCellCount:
                        m_SpriteFrameModule.GetTextureActualWidthAndHeight(out int tw, out int th);
                        float cx = Mathf.Max(1f, m_Setting.gridCellCount.x);
                        float cy = Mathf.Max(1f, m_Setting.gridCellCount.y);
                        var cellSize = new Vector2(Mathf.Max(1f, (tw - m_Setting.gridSpriteOffset.x) / cx - m_Setting.gridSpritePadding.x),
                                                   Mathf.Max(1f, (th - m_Setting.gridSpriteOffset.y) / cy - m_Setting.gridSpritePadding.y));
                        m_SpriteFrameModule.DoGridSlicing(cellSize, m_Setting.gridSpriteOffset, m_Setting.gridSpritePadding, m_Setting.spriteAlignment, m_Setting.pivot, method, m_Setting.keepEmptyRects);
                        break;
                    case SpriteEditorMenuSetting.SlicingType.IsometricGrid:
                        m_SpriteFrameModule.DoIsometricGridSlicing(m_Setting.gridSpriteSize, m_Setting.gridSpriteOffset, m_Setting.spriteAlignment, m_Setting.pivot, method, m_Setting.keepEmptyRects, m_Setting.isAlternate);
                        break;
                }
                Close();
            }
        }
    }
}
#endif
