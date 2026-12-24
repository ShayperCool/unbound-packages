using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEditor.U2D.Animation
{
    [Serializable]
    public struct SpriteCategoryLabel
    {
        [SerializeField]
        private string m_Name;

        [SerializeField]
        private string m_SpriteId;

        public string name
        {
            get => m_Name;
            set => m_Name = value;
        }

        public string spriteId
        {
            get => m_SpriteId;
            set => m_SpriteId = value;
        }
    }

    [Serializable]
    public struct SpriteCategory
    {
        [FormerlySerializedAs("name")]
        [SerializeField]
        private string m_Name;

        [SerializeField]
        private List<SpriteCategoryLabel> m_Labels;

        public string name
        {
            get => m_Name;
            set => m_Name = value;
        }

        public List<SpriteCategoryLabel> labels
        {
            get => m_Labels;
            set => m_Labels = value;
        }
    }

    [Serializable]
    public struct SpriteCategoryList
    {
        [FormerlySerializedAs("categories")]
        [SerializeField]
        private List<SpriteCategory> m_Categories;

        public List<SpriteCategory> categories
        {
            get => m_Categories;
            set => m_Categories = value;
        }
    }

    [Obsolete("The interface is no longer used")]
    public interface ISpriteLibDataProvider
    {
        SpriteCategoryList GetSpriteCategoryList();
        void SetSpriteCategoryList(SpriteCategoryList spriteCategoryList);
    }
}
