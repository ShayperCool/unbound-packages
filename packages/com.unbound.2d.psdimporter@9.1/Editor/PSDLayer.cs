#if UNITY_EDITOR
using System;
using UnityEngine;

namespace UnityEditor.U2D.PSD
{
    [Serializable]
    internal class PSDLayer
    {
        [SerializeField]
        private string m_Name;

        [SerializeField]
        private string m_SpriteName;

        [SerializeField]
        private bool m_IsGroup;

        [SerializeField]
        private int m_ParentIndex = -1;

        [SerializeField]
        private string m_SpriteID;

        [SerializeField]
        private int m_LayerID;

        [SerializeField]
        private Vector2Int m_MosaicPosition;

        [SerializeField]
        private bool m_Flatten;

        [SerializeField]
        private bool m_IsImported;

        [SerializeField]
        private bool m_IsVisible = true;

        public string name
        {
            get => m_Name;
            set => m_Name = value;
        }

        public string spriteName
        {
            get => m_SpriteName;
            set => m_SpriteName = value;
        }

        public bool isGroup
        {
            get => m_IsGroup;
            set => m_IsGroup = value;
        }

        public int parentIndex
        {
            get => m_ParentIndex;
            set => m_ParentIndex = value;
        }

        public GUID spriteID
        {
            get => string.IsNullOrEmpty(m_SpriteID) ? default : new GUID(m_SpriteID);
            set => m_SpriteID = value.Empty() ? string.Empty : value.ToString();
        }

        public string spriteIDString
        {
            get => m_SpriteID;
            set => m_SpriteID = value;
        }

        public int layerID
        {
            get => m_LayerID;
            set => m_LayerID = value;
        }

        public Vector2Int mosaicPosition
        {
            get => m_MosaicPosition;
            set => m_MosaicPosition = value;
        }

        public bool flatten
        {
            get => m_Flatten;
            set => m_Flatten = value;
        }

        public bool isImported
        {
            get => m_IsImported;
            set => m_IsImported = value;
        }

        public bool isVisible
        {
            get => m_IsVisible;
            set => m_IsVisible = value;
        }
    }

    [Serializable]
    internal class PSDLayerImportSetting
    {
        [SerializeField]
        private string m_SpriteId;

        public string name;
        public int layerId;
        public bool flatten;
        public bool isGroup;
        public bool importLayer = true;

        public GUID spriteId
        {
            get => string.IsNullOrEmpty(m_SpriteId) ? default : new GUID(m_SpriteId);
            set => m_SpriteId = value.Empty() ? string.Empty : value.ToString();
        }
    }
}
#endif
