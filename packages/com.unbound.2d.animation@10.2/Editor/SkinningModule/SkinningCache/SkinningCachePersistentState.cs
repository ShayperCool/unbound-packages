using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal class SkinningCachePersistentState : ScriptableSingleton<SkinningCachePersistentState>
    {
        [SerializeField]
        private Tools m_LastUsedTool;

        [SerializeField]
        private SkinningMode m_LastMode;

        [SerializeField]
        private string m_LastSpriteId;

        [SerializeField]
        private List<int> m_LastBoneSelectionIds = new List<int>();

        [SerializeField]
        private Texture2D m_LastTexture;

        [SerializeField]
        private SerializableDictionary<int, BonePose> m_SkeletonPreviewPose = new SerializableDictionary<int, BonePose>();

        [SerializeField]
        private SerializableDictionary<int, bool> m_BoneVisibility = new SerializableDictionary<int, bool>();

        [SerializeField]
        private SerializableDictionary<int, bool> m_BoneExpansion = new SerializableDictionary<int, bool>();

        [SerializeField]
        private SerializableDictionary<string, bool> m_SpriteVisibility = new SerializableDictionary<string, bool>();

        [SerializeField]
        private SerializableDictionary<int, bool> m_GroupVisibility = new SerializableDictionary<int, bool>();

        [SerializeField]
        private IndexedSelection m_VertexSelection = new IndexedSelection();

        [SerializeField]
        private bool m_VisibilityToolActive;

        [SerializeField]
        private int m_VisibilityToolIndex;

        [SerializeField]
        private float m_LastBrushSize = 25f;

        [SerializeField]
        private float m_LastBrushHardness = 1f;

        [SerializeField]
        private float m_LastBrushStep = 20f;
    }
}
