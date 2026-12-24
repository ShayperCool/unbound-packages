// Clean-room Unbound TMP_Asset (MIT License)
using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.TextCore;

namespace TMPro
{
    [Serializable]
    public abstract partial class TMP_Asset : ScriptableObject
    {
        [SerializeField]
        internal string m_Version = "1.1.0";

        [SerializeField]
        internal FaceInfo m_FaceInfo;

        private int m_HashCode;

        [SerializeField]
        [FormerlySerializedAs("material")]
        internal Material m_Material;

        private int m_MaterialHashCode;
        private int m_InstanceID;

        public string version
        {
            get => m_Version;
            internal set => m_Version = value;
        }

        public FaceInfo faceInfo
        {
            get => m_FaceInfo;
            set => m_FaceInfo = value;
        }

        public int instanceID
        {
            get
            {
                if (m_InstanceID == 0)
                    m_InstanceID = GetInstanceID();
                return m_InstanceID;
            }
        }

        public int hashCode
        {
            get => m_HashCode;
            set => m_HashCode = value;
        }

        public Material material
        {
            get => m_Material;
            set => m_Material = value;
        }

        public int materialHashCode
        {
            get => m_MaterialHashCode;
            set => m_MaterialHashCode = value;
        }
    }
}
