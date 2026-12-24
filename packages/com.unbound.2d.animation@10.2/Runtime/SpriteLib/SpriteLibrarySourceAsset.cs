using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.U2D.Animation
{
    internal class SpriteLibrarySourceAsset : ScriptableObject
    {
        public const string defaultName = "New Sprite Library Asset";
        public const string extension = ".spriteLib";

        [SerializeField]
        private List<SpriteLibCategoryOverride> m_Library = new List<SpriteLibCategoryOverride>();

        [SerializeField]
        private string m_PrimaryLibraryGUID;

        [SerializeField]
        private long m_ModificationHash;

        [SerializeField]
        private int m_Version = 1;

        public IReadOnlyList<SpriteLibCategoryOverride> library => m_Library;

        public string primaryLibraryGUID => m_PrimaryLibraryGUID;

        public long modificationHash => m_ModificationHash;

        public int version => m_Version;

        public void InitializeWithAsset(SpriteLibrarySourceAsset source)
        {
            if (source == null)
                return;

            m_Library = new List<SpriteLibCategoryOverride>(source.m_Library);
            m_PrimaryLibraryGUID = source.m_PrimaryLibraryGUID;
            m_ModificationHash = source.m_ModificationHash;
            m_Version = source.m_Version;
        }

        public void SetLibrary(IList<SpriteLibCategoryOverride> newLibrary)
        {
            m_Library = newLibrary != null
                ? new List<SpriteLibCategoryOverride>(newLibrary)
                : new List<SpriteLibCategoryOverride>();
            m_ModificationHash++;
        }

        public void SetPrimaryLibraryGUID(string newPrimaryLibraryGUID)
        {
            m_PrimaryLibraryGUID = newPrimaryLibraryGUID;
            m_ModificationHash++;
        }
    }
}
