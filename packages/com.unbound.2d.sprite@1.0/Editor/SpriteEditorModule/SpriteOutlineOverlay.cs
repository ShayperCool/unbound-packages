#if UNITY_EDITOR
using System;
using UnityEngine.UIElements;

namespace UnityEditor.U2D.Sprites.SpriteEditorTool
{
    internal class SpriteOutlineToolOverlayPanel : VisualElement
    {
        public event Action onGenerateOutline;
        public float outlineDetail { get; set; } = 0.25f;
        public byte alphaTolerance { get; set; } = 200;
        public bool snap { get; set; } = true;

        public SpriteOutlineToolOverlayPanel()
        {
            name = "SpriteOutlineToolOverlayPanel";
        }

        public void TriggerGenerate()
        {
            onGenerateOutline?.Invoke();
        }
    }
}
#endif
