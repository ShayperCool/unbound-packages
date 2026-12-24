using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal enum SkinningMode
    {
        SpriteSheet = 0,
        Character = 1
    }

    internal enum Tools
    {
        EditPose = 0,
        EditJoints = 1,
        CreateBone = 2,
        SplitBone = 3,
        ReparentBone = 4,
        EditGeometry = 5,
        CreateVertex = 6,
        CreateEdge = 7,
        SplitEdge = 8,
        GenerateGeometry = 9,
        WeightSlider = 10,
        WeightBrush = 11,
        BoneInfluence = 12,
        GenerateWeights = 13,
        CopyPaste = 14,
        Visibility = 15,
        SwitchMode = 16,
        CharacterPivotTool = 17
    }

    internal enum WeightPainterMode
    {
        Brush = 0,
        Slider = 1
    }

    [Serializable]
    internal struct Pose
    {
        public Vector3 position;
        public Quaternion rotation;
    }

    [Serializable]
    internal struct BonePose
    {
        public Pose pose;
        public float length;
    }

    [Serializable]
    internal class BoneWeightChannel
    {
        [SerializeField]
        private bool m_Enabled;

        [SerializeField]
        private int m_BoneIndex;

        [SerializeField]
        private float m_Weight;
    }

    [Serializable]
    internal class EditableBoneWeight
    {
        [SerializeField]
        private List<BoneWeightChannel> m_Channels = new List<BoneWeightChannel>();
    }

    [Serializable]
    internal class BaseSpriteMeshData
    {
        [SerializeField]
        private Vector2[] m_Vertices;

        [SerializeField]
        private EditableBoneWeight[] m_VertexWeights;

        [SerializeField]
        private int[] m_Indices;
    }

    [Serializable]
    internal class MeshCache : BaseSpriteMeshData
    {
        [SerializeField]
        private List<BoneCache> m_Bones = new List<BoneCache>();

        [SerializeField]
        private SpriteCache m_Sprite;
    }

    [Serializable]
    internal class SpriteBoneData
    {
        public int parentId;
        public Vector2 localPosition;
        public Quaternion localRotation;
        public Vector2 position;
        public Vector2 endPosition;
        public float depth;
        public float length;
    }

    [Serializable]
    internal class SpriteMeshData : BaseSpriteMeshData
    {
        [SerializeField]
        private List<SpriteBoneData> m_Bones = new List<SpriteBoneData>();

        [SerializeField]
        private Rect m_Frame;
    }

    [Serializable]
    internal class SpriteBoneCopyData
    {
        public int order;
    }

    [Serializable]
    internal class SkinningCopySpriteData
    {
        public string spriteName;
        public List<SpriteBoneCopyData> spriteBones = new List<SpriteBoneCopyData>();
        public Vector2[] vertices;
        public EditableBoneWeight[] vertexWeights;
        public int[] indices;
        public List<string> boneWeightGuids = new List<string>();
        public List<string> boneWeightNames = new List<string>();
    }

    [Serializable]
    internal class SkinningCopyData
    {
        public float pixelsPerUnit;
        public List<SkinningCopySpriteData> copyData = new List<SkinningCopySpriteData>();
        public bool isCharacterData;
    }

    [Serializable]
    internal class SerializableDictionary<TKey, TValue> : Dictionary<TKey, TValue>, ISerializationCallbackReceiver
    {
        [SerializeField]
        private List<TKey> m_Keys = new List<TKey>();

        [SerializeField]
        private List<TValue> m_Values = new List<TValue>();

        public void OnBeforeSerialize()
        {
            m_Keys.Clear();
            m_Values.Clear();
            foreach (var kv in this)
            {
                m_Keys.Add(kv.Key);
                m_Values.Add(kv.Value);
            }
        }

        public void OnAfterDeserialize()
        {
            Clear();
            int n = Math.Min(m_Keys.Count, m_Values.Count);
            for (int i = 0; i < n; i++)
                this[m_Keys[i]] = m_Values[i];
        }
    }

    [Serializable]
    internal class SerializableSelection<T> : ISerializationCallbackReceiver
    {
        [SerializeField]
        private List<T> m_Selection = new List<T>();

        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() { }
    }

    [Serializable]
    internal class BoneSelection : SerializableSelection<BoneCache>
    {
    }

    [Serializable]
    internal class IndexedSelection : SerializableSelection<int>
    {
    }

    [Serializable]
    internal class SkeletonSelection
    {
        [SerializeField]
        private BoneSelection m_BoneSelection = new BoneSelection();
    }

    [Serializable]
    internal class SkeletonController
    {
        [SerializeField]
        private Vector3 m_CreateBoneStartPosition;

        [SerializeField]
        private BoneCache m_PrevCreatedBone;
    }
}
