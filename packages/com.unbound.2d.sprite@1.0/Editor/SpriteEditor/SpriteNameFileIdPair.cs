#if UNITY_EDITOR
using System;
using UnityEngine;

namespace UnityEditor
{
    [Serializable]
    public class SpriteNameFileIdPair : IEquatable<SpriteNameFileIdPair>
    {
        [SerializeField]
        private string m_Name;

        [SerializeField]
        private long m_FileId;

        private GUID m_GUID;

        public SpriteNameFileIdPair()
        {
        }

        public SpriteNameFileIdPair(string name, GUID fileId)
        {
            m_Name = name;
            SetFileGUID(fileId);
        }

        public string name
        {
            get => m_Name;
            set => m_Name = value;
        }

        [Obsolete("Property obsolete. Please use GetFileGUID and SetFileGUID instead.")]
        public long fileId
        {
            get => m_FileId;
            set
            {
                m_FileId = value;
                SetFileGUID(GUID.CreateGUIDFromSInt64(m_FileId));
            }
        }

        public GUID GetFileGUID()
        {
            return m_GUID;
        }

        public void SetFileGUID(GUID value)
        {
            m_GUID = value.Empty() ? GUID.Generate() : value;
        }

        internal long InternalFileId
        {
            get => m_FileId;
            set => m_FileId = value;
        }

        internal SpriteNameFileIdPair Clone()
        {
            var copy = new SpriteNameFileIdPair
            {
                m_Name = m_Name,
                m_FileId = m_FileId,
                m_GUID = m_GUID
            };
            return copy;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as SpriteNameFileIdPair);
        }

        public bool Equals(SpriteNameFileIdPair pair)
        {
            if (pair == null)
                return false;
            return string.Equals(m_Name, pair.m_Name, StringComparison.Ordinal) && m_GUID == pair.m_GUID;
        }

        public override int GetHashCode()
        {
            return (m_Name ?? string.Empty).GetHashCode() ^ m_GUID.GetHashCode();
        }
    }
}
#endif
