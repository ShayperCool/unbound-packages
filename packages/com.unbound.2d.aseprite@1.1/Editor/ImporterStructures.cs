#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    public enum FileImportModes
    {
        SpriteSheet = 0,
        AnimatedSprite = 1
    }

    public enum LayerImportModes
    {
        IndividualLayers = 0,
        MergeFrame = 1
    }

    public enum PivotSpaces
    {
        Canvas = 0,
        Local = 1
    }

    [Serializable]
    internal struct UUID : IEquatable<UUID>
    {
        [SerializeField] private uint m_Value0;
        [SerializeField] private uint m_Value1;
        [SerializeField] private uint m_Value2;
        [SerializeField] private uint m_Value3;

        public uint value0 => m_Value0;
        public uint value1 => m_Value1;
        public uint value2 => m_Value2;
        public uint value3 => m_Value3;

        public UUID(uint v0, uint v1, uint v2, uint v3)
        {
            m_Value0 = v0;
            m_Value1 = v1;
            m_Value2 = v2;
            m_Value3 = v3;
        }

        public bool isEmpty => m_Value0 == 0 && m_Value1 == 0 && m_Value2 == 0 && m_Value3 == 0;

        public bool Equals(UUID other)
        {
            return m_Value0 == other.m_Value0 &&
                   m_Value1 == other.m_Value1 &&
                   m_Value2 == other.m_Value2 &&
                   m_Value3 == other.m_Value3;
        }

        public override bool Equals(object obj) => obj is UUID other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)m_Value0;
                hash = (hash * 397) ^ (int)m_Value1;
                hash = (hash * 397) ^ (int)m_Value2;
                hash = (hash * 397) ^ (int)m_Value3;
                return hash;
            }
        }

        public static bool operator ==(UUID a, UUID b) => a.Equals(b);
        public static bool operator !=(UUID a, UUID b) => !a.Equals(b);
    }

    [Serializable]
    internal class Cell : IDisposable
    {
        [SerializeField] private string m_Name;
        [SerializeField] private int m_FrameIndex;
        [SerializeField] private int m_AdditiveSortOrder;
        [SerializeField] private RectInt m_CellRect;
        [SerializeField] private string m_SpriteId;

        [NonSerialized] public bool updatedCellRect;
        [NonSerialized] public float opacity = 1f;
        [NonSerialized] public BlendModes blendMode = BlendModes.Normal;
        [NonSerialized] public NativeArray<Color32> image;

        // Track whether this Cell owns the NativeArray allocation
        [NonSerialized] internal bool ownsImage;
        [NonSerialized] internal RectInt originalCellRect;

        public string name { get => m_Name; set => m_Name = value; }
        public int frameIndex { get => m_FrameIndex; set => m_FrameIndex = value; }
        public int additiveSortOrder { get => m_AdditiveSortOrder; set => m_AdditiveSortOrder = value; }
        public RectInt cellRect { get => m_CellRect; set => m_CellRect = value; }
        public string spriteId { get => m_SpriteId; set => m_SpriteId = value; }

        public void Dispose()
        {
            if (ownsImage && image.IsCreated)
            {
                image.Dispose();
                ownsImage = false;
            }
            image = default;
        }
    }

    [Serializable]
    internal class LinkedCell
    {
        [SerializeField] private int m_FrameIndex;
        [SerializeField] private int m_LinkedToFrame;

        public int frameIndex { get => m_FrameIndex; set => m_FrameIndex = value; }
        public int linkedToFrame { get => m_LinkedToFrame; set => m_LinkedToFrame = value; }
    }

    [Serializable]
    internal class Layer : IDisposable
    {
        [SerializeField] private int m_LayerIndex;
        [SerializeField] private UUID m_Uuid;
        [SerializeField] private int m_Guid;
        [SerializeField] private string m_Name;
        [SerializeField] private LayerFlags m_LayerFlags;
        [SerializeField] private LayerTypes m_LayerType;
        [SerializeField] private BlendModes m_BlendMode;
        [SerializeField] private List<Cell> m_Cells = new List<Cell>();
        [SerializeField] private List<LinkedCell> m_LinkedCells = new List<LinkedCell>();
        [SerializeField] private int m_ParentIndex = -1;

        [NonSerialized] public float opacity = 1f;

        public int index { get => m_LayerIndex; set => m_LayerIndex = value; }
        public UUID uuid { get => m_Uuid; set => m_Uuid = value; }
        public int guid { get => m_Guid; set => m_Guid = value; }
        public string name { get => m_Name; set => m_Name = value; }
        public LayerFlags layerFlags { get => m_LayerFlags; set => m_LayerFlags = value; }
        public LayerTypes layerType { get => m_LayerType; set => m_LayerType = value; }
        public BlendModes blendMode { get => m_BlendMode; set => m_BlendMode = value; }
        public List<Cell> cells { get => m_Cells; set => m_Cells = value ?? new List<Cell>(); }
        public List<LinkedCell> linkedCells { get => m_LinkedCells; set => m_LinkedCells = value ?? new List<LinkedCell>(); }
        public int parentIndex { get => m_ParentIndex; set => m_ParentIndex = value; }

        public void Dispose()
        {
            if (m_Cells != null)
            {
                for (int i = 0; i < m_Cells.Count; i++)
                    m_Cells[i]?.Dispose();
            }
        }
    }

    internal struct FrameInfo
    {
        public int durationMs;
        public List<string> eventNames;
    }

    internal struct TagInfo
    {
        public string name;
        public int fromFrame;
        public int toFrameExclusive;
        public int noOfRepeats;
        public bool isRepeating => noOfRepeats == 0;
    }
}
#endif
