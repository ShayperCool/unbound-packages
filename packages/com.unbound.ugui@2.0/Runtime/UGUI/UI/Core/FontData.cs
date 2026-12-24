// Clean-room Unbound UGUI FontData (MIT License)
using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEngine.UI
{
    [Serializable]
    public partial class FontData : ISerializationCallbackReceiver
    {
        [SerializeField] [FormerlySerializedAs("font")] private Font m_Font;
        [SerializeField] [FormerlySerializedAs("fontSize")] private int m_FontSize = 14;
        [SerializeField] [FormerlySerializedAs("fontStyle")] private FontStyle m_FontStyle = FontStyle.Normal;
        [SerializeField] private bool m_BestFit;
        [SerializeField] private int m_MinSize = 10;
        [SerializeField] private int m_MaxSize = 40;
        [SerializeField] [FormerlySerializedAs("alignment")] private TextAnchor m_Alignment = TextAnchor.UpperLeft;
        [SerializeField] private bool m_AlignByGeometry;
        [SerializeField] [FormerlySerializedAs("richText")] private bool m_RichText = true;
        [SerializeField] private HorizontalWrapMode m_HorizontalOverflow = HorizontalWrapMode.Wrap;
        [SerializeField] private VerticalWrapMode m_VerticalOverflow = VerticalWrapMode.Truncate;
        [SerializeField] private float m_LineSpacing = 1f;

        public static FontData defaultFontData => new FontData
        {
            m_FontSize = 14,
            m_LineSpacing = 1f,
            m_FontStyle = FontStyle.Normal,
            m_BestFit = false,
            m_MinSize = 10,
            m_MaxSize = 40,
            m_Alignment = TextAnchor.UpperLeft,
            m_HorizontalOverflow = HorizontalWrapMode.Wrap,
            m_VerticalOverflow = VerticalWrapMode.Truncate,
            m_RichText = true,
            m_AlignByGeometry = false
        };

        public Font font { get => m_Font; set => m_Font = value; }
        public int fontSize { get => m_FontSize; set => m_FontSize = value; }
        public FontStyle fontStyle { get => m_FontStyle; set => m_FontStyle = value; }
        public bool bestFit { get => m_BestFit; set => m_BestFit = value; }
        public int minSize { get => m_MinSize; set => m_MinSize = value; }
        public int maxSize { get => m_MaxSize; set => m_MaxSize = value; }
        public TextAnchor alignment { get => m_Alignment; set => m_Alignment = value; }
        public bool alignByGeometry { get => m_AlignByGeometry; set => m_AlignByGeometry = value; }
        public bool richText { get => m_RichText; set => m_RichText = value; }
        public HorizontalWrapMode horizontalOverflow { get => m_HorizontalOverflow; set => m_HorizontalOverflow = value; }
        public VerticalWrapMode verticalOverflow { get => m_VerticalOverflow; set => m_VerticalOverflow = value; }
        public float lineSpacing { get => m_LineSpacing; set => m_LineSpacing = value; }

        void UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() { }

        void UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            m_FontSize = Mathf.Clamp(m_FontSize, 0, 300);
            m_MinSize = Mathf.Clamp(m_MinSize, 0, m_FontSize);
            m_MaxSize = Mathf.Clamp(m_MaxSize, m_FontSize, 300);
        }
    }
}
