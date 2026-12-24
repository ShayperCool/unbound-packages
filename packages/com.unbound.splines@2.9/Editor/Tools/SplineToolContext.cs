using System;
using UnityEditor.EditorTools;
using UnityEngine;
using UnityEngine.Splines;
using UnityEngine.UIElements;

namespace UnityEditor.Splines
{
    [EditorToolContext("Spline", typeof(ISplineContainer))]
    [Icon("Packages/com.unity.splines/Editor/Editor Resources/Icons/SplineContext.png")]
    public sealed class SplineToolContext : EditorToolContext
    {
        private static bool s_UseCustomSplineHandles;

        public static bool useCustomSplineHandles
        {
            internal get => s_UseCustomSplineHandles;
            set => s_UseCustomSplineHandles = value;
        }

        public override void OnActivated()
        {
            base.OnActivated();
        }

        public override void OnWillBeDeactivated()
        {
            base.OnWillBeDeactivated();
        }

        public override void OnToolGUI(EditorWindow window)
        {
            base.OnToolGUI(window);
        }

        protected override Type GetEditorToolType(Tool tool)
        {
            switch (tool)
            {
                case Tool.Move: return typeof(SplineMoveTool);
                case Tool.Rotate: return typeof(SplineRotateTool);
                case Tool.Scale: return typeof(SplineScaleTool);
                default: return null;
            }
        }

        public void FrameSelected()
        {
        }

        public override void PopulateMenu(DropdownMenu menu)
        {
            base.PopulateMenu(menu);
        }
    }

    [CustomEditor(typeof(SplineToolContext))]
    internal class SplineToolContextSettings : Editor
    {
    }
}
