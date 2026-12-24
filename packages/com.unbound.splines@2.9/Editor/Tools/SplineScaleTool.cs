using UnityEditor.EditorTools;
using UnityEngine;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    [EditorTool("Spline Scale Tool", typeof(ISplineContainer), typeof(SplineToolContext))]
    public sealed class SplineScaleTool : SplineTool
    {
        private static GUIContent s_Icon;

        public override GUIContent toolbarIcon => s_Icon ?? (s_Icon = new GUIContent("Scale", "Spline Scale Tool"));

        public override void OnToolGUI(EditorWindow window)
        {
            base.OnToolGUI(window);
        }
    }

    [CustomEditor(typeof(SplineScaleTool))]
    internal class SplineScaleToolSettings : SplineToolSettings
    {
    }
}
