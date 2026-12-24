using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal class WeightPainterToolWrapper : BaseTool
    {
        [SerializeField]
        private WeightPainterMode m_PaintMode;

        [SerializeField]
        private WeightPainterTool m_WeightPainterTool;
    }
}
