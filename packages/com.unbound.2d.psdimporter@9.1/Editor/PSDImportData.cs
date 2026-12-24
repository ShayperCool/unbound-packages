#if UNITY_EDITOR
using System;
using UnityEngine;

namespace UnityEditor.U2D.PSD
{
    [Serializable]
    internal class PSDLayerData
    {
        [SerializeField]
        private string m_Name;

        [SerializeField]
        private int m_ParentIndex;

        [SerializeField]
        private int m_LayerID;

        [SerializeField]
        private bool m_IsVisible;

        [SerializeField]
        private bool m_IsGroup;

        [SerializeField]
        private bool m_IsImported;

        [SerializeField]
        private Vector2Int m_LayerSizeOnFile;

        public string name
        {
            get => m_Name;
            set => m_Name = value;
        }

        public int parentIndex
        {
            get => m_ParentIndex;
            set => m_ParentIndex = value;
        }

        public int layerID
        {
            get => m_LayerID;
            set => m_LayerID = value;
        }

        public bool isVisible
        {
            get => m_IsVisible;
            set => m_IsVisible = value;
        }

        public bool isGroup
        {
            get => m_IsGroup;
            set => m_IsGroup = value;
        }

        public bool isImported
        {
            get => m_IsImported;
            set => m_IsImported = value;
        }

        public Vector2Int layerSizeOnFile
        {
            get => m_LayerSizeOnFile;
            set => m_LayerSizeOnFile = value;
        }
    }

    internal class PSDImportData : ScriptableObject
    {
        [SerializeField]
        private int m_ImportedTextureWidth;

        [SerializeField]
        private int m_ImportedTextureHeight;

        [SerializeField]
        private Vector2Int m_DocumentSize;

        [SerializeField]
        private int m_TextureActualHeight;

        [SerializeField]
        private int m_TextureActualWidth;

        [SerializeField]
        private PSDLayerData[] m_PsdLayerData;

        public int importedTextureWidth
        {
            get => m_ImportedTextureWidth;
            set => m_ImportedTextureWidth = value;
        }

        public int importedTextureHeight
        {
            get => m_ImportedTextureHeight;
            set => m_ImportedTextureHeight = value;
        }

        public Vector2Int documentSize
        {
            get => m_DocumentSize;
            set => m_DocumentSize = value;
        }

        public int textureActualHeight
        {
            get => m_TextureActualHeight;
            set => m_TextureActualHeight = value;
        }

        public int textureActualWidth
        {
            get => m_TextureActualWidth;
            set => m_TextureActualWidth = value;
        }

        public PSDLayerData[] psdLayerData
        {
            get => m_PsdLayerData;
            set => m_PsdLayerData = value;
        }
    }
}
#endif
