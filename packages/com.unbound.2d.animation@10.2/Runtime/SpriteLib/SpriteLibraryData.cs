using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.U2D.Animation
{
    [Serializable]
    internal class SpriteCategoryEntry
    {
        [SerializeField]
        private string m_Name;

        [SerializeField]
        private int m_Hash;

        [SerializeField]
        private Sprite m_Sprite;

        public string name
        {
            get => m_Name;
            set
            {
                m_Name = value;
                m_Hash = SpriteLibraryUtility.GetStringHash(value);
            }
        }

        public int hash
        {
            get
            {
                if (m_Hash == 0 && !string.IsNullOrEmpty(m_Name))
                    m_Hash = SpriteLibraryUtility.GetStringHash(m_Name);
                return m_Hash;
            }
        }

        public Sprite sprite
        {
            get => m_Sprite;
            set => m_Sprite = value;
        }

        public void UpdateHash()
        {
            m_Hash = SpriteLibraryUtility.GetStringHash(m_Name);
        }
    }

    [Serializable]
    internal class SpriteCategoryEntryOverride : SpriteCategoryEntry
    {
        [SerializeField]
        private bool m_FromMain;

        [SerializeField]
        private Sprite m_SpriteOverride;

        public bool fromMain
        {
            get => m_FromMain;
            set => m_FromMain = value;
        }

        public Sprite spriteOverride
        {
            get => m_SpriteOverride;
            set => m_SpriteOverride = value;
        }
    }

    [Serializable]
    internal class SpriteLibCategory
    {
        [SerializeField]
        private string m_Name;

        [SerializeField]
        private int m_Hash;

        [SerializeField]
        private List<SpriteCategoryEntry> m_CategoryList = new List<SpriteCategoryEntry>();

        public string name
        {
            get => m_Name;
            set
            {
                m_Name = value;
                m_Hash = SpriteLibraryUtility.GetStringHash(value);
            }
        }

        public int hash
        {
            get
            {
                if (m_Hash == 0 && !string.IsNullOrEmpty(m_Name))
                    m_Hash = SpriteLibraryUtility.GetStringHash(m_Name);
                return m_Hash;
            }
        }

        public List<SpriteCategoryEntry> categoryList
        {
            get => m_CategoryList;
            set => m_CategoryList = value ?? new List<SpriteCategoryEntry>();
        }

        public void UpdateHash()
        {
            m_Hash = SpriteLibraryUtility.GetStringHash(m_Name);
            if (m_CategoryList != null)
            {
                for (int i = 0; i < m_CategoryList.Count; i++)
                    m_CategoryList[i]?.UpdateHash();
            }
        }
    }

    [Serializable]
    internal class SpriteLibCategoryOverride : SpriteLibCategory
    {
        [SerializeField]
        private List<SpriteCategoryEntryOverride> m_OverrideEntries = new List<SpriteCategoryEntryOverride>();

        [SerializeField]
        private bool m_FromMain;

        [SerializeField]
        private int m_EntryOverrideCount;

        public List<SpriteCategoryEntryOverride> overrideEntries
        {
            get => m_OverrideEntries;
            set => m_OverrideEntries = value ?? new List<SpriteCategoryEntryOverride>();
        }

        public bool fromMain
        {
            get => m_FromMain;
            set => m_FromMain = value;
        }

        public int entryOverrideCount
        {
            get => m_EntryOverrideCount;
            set => m_EntryOverrideCount = value;
        }
    }
}
