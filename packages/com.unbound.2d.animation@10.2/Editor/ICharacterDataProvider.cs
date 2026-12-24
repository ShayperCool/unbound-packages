using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.U2D;

namespace UnityEditor.U2D.Animation
{
    internal interface ICharacterOrder
    {
        int order { get; set; }
    }

    [Serializable]
    [MovedFrom("UnityEditor.U2D.Experimental.Animation")]
    public struct CharacterGroup : ICharacterOrder
    {
        public string name;
        public int parentGroup;

        [SerializeField]
        private int m_Order;

        public int order
        {
            get => m_Order;
            set => m_Order = value;
        }
    }

    [Serializable]
    [MovedFrom("UnityEditor.U2D.Experimental.Animation")]
    public struct CharacterPart : ICharacterOrder
    {
        public RectInt spritePosition;
        public string spriteId;
        public int[] bones;
        public int parentGroup;

        [SerializeField]
        private int m_Order;

        public int order
        {
            get => m_Order;
            set => m_Order = value;
        }
    }

    [Serializable]
    [MovedFrom("UnityEditor.U2D.Experimental.Animation")]
    public struct CharacterData
    {
        public SpriteBone[] bones;
        public CharacterPart[] parts;
        public Vector2Int dimension;
        public CharacterGroup[] characterGroups;
        public Vector2 pivot;

        [Obsolete("boneReadOnly is no longer part of CharacterData. To check if character has Main Skeleton assigned to it, please use IMainSkeletonDataProvider instead.")]
        public bool boneReadOnly;
    }

    public struct MainSkeletonData
    {
        public SpriteBone[] bones;
    }

    [MovedFrom("UnityEditor.U2D.Experimental.Animation")]
    public interface ICharacterDataProvider
    {
        CharacterData GetCharacterData();
        void SetCharacterData(CharacterData characterData);
    }

    public interface IMainSkeletonDataProvider
    {
        MainSkeletonData GetMainSkeletonData();
    }
}
