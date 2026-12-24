using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal class SkinningObject : CacheObject
    {
    }

    internal class SkinningCache : Cache
    {
        [Serializable]
        internal class SpriteMap : SerializableDictionary<string, SpriteCache> { }

        [Serializable]
        internal class MeshMap : SerializableDictionary<SpriteCache, MeshCache> { }

        [Serializable]
        internal class MeshPreviewMap : SerializableDictionary<SpriteCache, MeshPreviewCache> { }

        [Serializable]
        internal class SkeletonMap : SerializableDictionary<SpriteCache, SkeletonCache> { }

        [Serializable]
        internal class CharacterPartMap : SerializableDictionary<SpriteCache, CharacterPartCache> { }

        [Serializable]
        internal class ToolMap : SerializableDictionary<Tools, BaseTool> { }

        [SerializeField]
        private List<BaseTool> m_Tools = new List<BaseTool>();

        [SerializeField]
        private SpriteMap m_SpriteMap = new SpriteMap();

        [SerializeField]
        private MeshMap m_MeshMap = new MeshMap();

        [SerializeField]
        private MeshPreviewMap m_MeshPreviewMap = new MeshPreviewMap();

        [SerializeField]
        private SkeletonMap m_SkeletonMap = new SkeletonMap();

        [SerializeField]
        private CharacterPartMap m_CharacterPartMap = new CharacterPartMap();

        [SerializeField]
        private ToolMap m_ToolMap = new ToolMap();

        [SerializeField]
        private SelectionTool m_SelectionTool;

        [SerializeField]
        private CharacterCache m_Character;

        [SerializeField]
        private bool m_BonesReadOnly;

        [SerializeField]
        private SkinningMode m_Mode;

        [SerializeField]
        private BaseTool m_SelectedTool;

        [SerializeField]
        private SpriteCache m_SelectedSprite;

        [SerializeField]
        private SkeletonSelection m_SkeletonSelection = new SkeletonSelection();
    }
}
