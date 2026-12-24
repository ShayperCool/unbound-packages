using System;
using System.Collections.Generic;
using UnityEditor.EditorTools;
using UnityEditor.Overlays;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace UnityEditor.Splines
{
    public abstract class SplineTool : EditorTool
    {
        public class SplineToolShortcutContext : IShortcutContext
        {
            public bool active => activeTool != null;
        }

        private static SplineTool s_ActiveTool;
        private static HandleOrientation s_HandleOrientation = HandleOrientation.Element;
        private static Quaternion s_HandleRotation = Quaternion.identity;
        private static Vector3 s_PivotPosition = Vector3.zero;

        protected static SplineTool activeTool => s_ActiveTool;

        public static HandleOrientation handleOrientation
        {
            get => s_HandleOrientation;
            set
            {
                if (s_HandleOrientation == value)
                    return;
                s_HandleOrientation = value;
                UpdateHandleRotation();
                s_ActiveTool?.OnHandleOrientationChanged();
            }
        }

        public static Quaternion handleRotation => s_HandleRotation;
        public static Vector3 pivotPosition => s_PivotPosition;

        public override void OnActivated()
        {
            base.OnActivated();
            s_ActiveTool = this;
            UpdatePivotPosition();
            UpdateHandleRotation();
        }

        public override void OnWillBeDeactivated()
        {
            if (ReferenceEquals(s_ActiveTool, this))
                s_ActiveTool = null;
            base.OnWillBeDeactivated();
        }

        protected virtual void OnHandleOrientationChanged()
        {
        }

        protected virtual void OnPivotModeChanged()
        {
        }

        public static void UpdateHandleRotation()
        {
            s_HandleRotation = s_HandleOrientation == HandleOrientation.Global
                ? Quaternion.identity
                : Tools.handleRotation;
        }

        public static void UpdatePivotPosition(bool useKnotPositionForTangents = false)
        {
            s_PivotPosition = Tools.handlePosition;
        }
    }

    public abstract class SplineToolSettings : Editor, ICreateToolbar
    {
        public IEnumerable<string> toolbarElements => Array.Empty<string>();
    }
}
