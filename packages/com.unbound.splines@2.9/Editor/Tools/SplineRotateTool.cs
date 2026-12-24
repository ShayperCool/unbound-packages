using UnityEditor.EditorTools;
using UnityEngine;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    [EditorTool("Spline Rotate", typeof(ISplineContainer), typeof(SplineToolContext))]
    public sealed class SplineRotateTool : SplineTool
    {
        private static GUIContent s_Icon;

        public override GUIContent toolbarIcon => s_Icon ?? (s_Icon = new GUIContent("Rotate", "Spline Rotate Tool"));

        public override void OnToolGUI(EditorWindow window)
        {
            base.OnToolGUI(window);
        }
    }

    [CustomEditor(typeof(SplineRotateTool))]
    internal class SplineRotateToolSettings : SplineToolSettings
    {
    }
}
