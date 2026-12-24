using UnityEditor.EditorTools;
using UnityEngine;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    [EditorTool("Spline Move Tool", typeof(ISplineContainer), typeof(SplineToolContext))]
    public sealed class SplineMoveTool : SplineTool
    {
        private static GUIContent s_Icon;

        public override bool gridSnapEnabled => true;

        public override GUIContent toolbarIcon => s_Icon ?? (s_Icon = new GUIContent("Move", "Spline Move Tool"));

        public override void OnToolGUI(EditorWindow window)
        {
            base.OnToolGUI(window);
        }
    }

    [CustomEditor(typeof(SplineMoveTool))]
    internal class SplineMoveToolSettings : SplineToolSettings
    {
    }
}
