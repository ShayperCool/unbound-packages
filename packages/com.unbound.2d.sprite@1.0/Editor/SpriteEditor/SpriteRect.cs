#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor
{
    [Serializable]
    public class SpriteRect
    {
        [SerializeField]
        private string m_Name;

        [SerializeField]
        private string m_OriginalName;

        [SerializeField]
        private Vector2 m_Pivot;

        [SerializeField]
        private SpriteAlignment m_Alignment;

        [SerializeField]
        private Vector4 m_Border;

        [SerializeField]
        private string m_CustomData;

        [SerializeField]
        private Rect m_Rect;

        [SerializeField]
        private string m_SpriteID;

        private GUID m_SpriteIDGUID;

        public SpriteRect()
        {
        }

        public string name
        {
            get => m_Name;
            set => m_Name = value;
        }

        internal string originalName
        {
            get => m_OriginalName ?? m_Name;
            set => m_OriginalName = value;
        }

        public Vector2 pivot
        {
            get => m_Pivot;
            set => m_Pivot = value;
        }

        public SpriteAlignment alignment
        {
            get => m_Alignment;
            set => m_Alignment = value;
        }

        public Vector4 border
        {
            get => m_Border;
            set => m_Border = value;
        }

        public string customData
        {
            get => m_CustomData;
            set => m_CustomData = value;
        }

        public Rect rect
        {
            get => m_Rect;
            set => m_Rect = value;
        }

        public GUID spriteID
        {
            get
            {
                if (m_SpriteIDGUID.Empty())
                {
                    if (!string.IsNullOrEmpty(m_SpriteID))
                        m_SpriteIDGUID = new GUID(m_SpriteID);
                    if (m_SpriteIDGUID.Empty())
                    {
                        m_SpriteIDGUID = GUID.Generate();
                        m_SpriteID = m_SpriteIDGUID.ToString();
                    }
                }
                return m_SpriteIDGUID;
            }
            set
            {
                m_SpriteIDGUID = value.Empty() ? GUID.Generate() : value;
                m_SpriteID = m_SpriteIDGUID.ToString();
            }
        }

        internal void SetSpriteIDFromString(string idString)
        {
            if (!string.IsNullOrEmpty(idString))
            {
                GUID parsed = new GUID(idString);
                if (!parsed.Empty())
                {
                    m_SpriteIDGUID = parsed;
                    m_SpriteID = idString;
                    return;
                }
            }
            m_SpriteIDGUID = GUID.Generate();
            m_SpriteID = m_SpriteIDGUID.ToString();
        }

        internal void CopySpriteIDFrom(SpriteRect other)
        {
            GUID id = other.spriteID;
            m_SpriteIDGUID = id;
            m_SpriteID = other.m_SpriteID;
        }

        internal string GetSpriteIDString()
        {
            _ = spriteID;
            return m_SpriteID;
        }

        public static GUID GetSpriteIDFromSerializedProperty(SerializedProperty sp)
        {
            if (sp == null)
                return default(GUID);
            SerializedProperty idProp = sp.FindPropertyRelative("m_SpriteID");
            if (idProp == null || string.IsNullOrEmpty(idProp.stringValue))
                return default(GUID);
            return new GUID(idProp.stringValue);
        }
    }

    internal class SpriteRectCache : ScriptableObject
    {
        [SerializeField]
        private List<SpriteRect> m_Rects = new List<SpriteRect>();

        public List<SpriteRect> Rects => m_Rects;

        public int Count => m_Rects != null ? m_Rects.Count : 0;

        public SpriteRect RectAt(int index)
        {
            if (m_Rects == null || index < 0 || index >= m_Rects.Count)
                return null;
            return m_Rects[index];
        }

        public void AddRect(SpriteRect rect)
        {
            if (m_Rects == null)
                m_Rects = new List<SpriteRect>();
            if (rect != null)
                m_Rects.Add(rect);
        }

        public void RemoveRect(SpriteRect rect)
        {
            m_Rects?.Remove(rect);
        }

        public void ClearAll()
        {
            m_Rects?.Clear();
        }

        public int GetIndex(SpriteRect rect)
        {
            return m_Rects != null ? m_Rects.IndexOf(rect) : -1;
        }

        public bool Contains(SpriteRect rect)
        {
            return m_Rects != null && m_Rects.Contains(rect);
        }
    }
}
#endif
