using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UnityEngine.ProBuilder.AssetIdRemapUtility
{
    [Serializable]
    internal class AssetId
    {
        [SerializeField] private string m_Guid;
        [SerializeField] private string m_FileId;
        [SerializeField] private string m_LocalPath;
        [SerializeField] private string m_Name;
        [SerializeField] private string m_Type;

        public string guid { get => m_Guid; set => m_Guid = value; }
        public string fileId { get => m_FileId; set => m_FileId = value; }
        public string localPath { get => m_LocalPath; set => m_LocalPath = value; }
        public string name { get => m_Name; set => m_Name = value; }
        public string type { get => m_Type; set => m_Type = value; }
    }

    [Serializable]
    internal class AssetIdentifierTuple
    {
        public AssetId source;
        public AssetId destination;
    }

    [Serializable]
    internal class StringTuple
    {
        public string key;
        public string value;
    }

    [Serializable]
    internal class AssetIdRemapObject : ScriptableObject
    {
        public List<string> sourceDirectory = new List<string>();
        public string destinationDirectory;
        public List<AssetIdentifierTuple> map = new List<AssetIdentifierTuple>();
    }

    internal class AssetIdRemapEditor : EditorWindow
    {
        internal enum ConversionReadyState
        {
            NotReady = 0,
            Ready = 1,
            Complete = 2
        }

        [SerializeField] private string m_DeprecatedProBuilderDirectory;
        [SerializeField] private bool m_DeprecatedProBuilderFound;
        [SerializeField] private ConversionReadyState m_ConversionReadyState;

        private void OnGUI()
        {
            GUILayout.Label("ProBuilder Asset ID Remap Utility", EditorStyles.boldLabel);
            GUILayout.Label($"Status: {m_ConversionReadyState}");
        }
    }
}
