using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D.Animation;

namespace UnityEditor.U2D.Animation
{
    [Serializable]
    public class SpriteLibraryLabel : ISpriteLibraryLabel
    {
        [SerializeField]
        private string m_Name;

        [SerializeField]
        private Sprite m_Sprite;

        public string name => m_Name;

        public Sprite sprite => m_Sprite;

        public SpriteLibraryLabel(string labelName, Sprite labelSprite)
        {
            m_Name = labelName;
            m_Sprite = labelSprite;
        }
    }

    [Serializable]
    public class SpriteLibraryCategory : ISpriteLibraryCategory
    {
        [SerializeField]
        private List<SpriteLibraryLabel> m_Labels;

        [SerializeField]
        private string m_Name;

        public string name => m_Name;

        public IEnumerable<ISpriteLibraryLabel> labels => m_Labels;

        public SpriteLibraryCategory(string categoryName, IEnumerable<SpriteLibraryLabel> categoryLabels)
        {
            m_Name = categoryName;
            m_Labels = categoryLabels != null
                ? new List<SpriteLibraryLabel>(categoryLabels)
                : new List<SpriteLibraryLabel>();
        }
    }
}
