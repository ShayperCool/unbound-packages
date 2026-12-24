// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class Splitter
    {
        internal enum Orientation
        {
            Horizontal = 0,
            Vertical = 1
        }

        private readonly Orientation m_Orientation;
        private readonly float m_MinValue;
        private readonly float m_MaxValue;
        private readonly int m_ControlIdHint;

        private bool m_Dragging;
        private float m_DragStartMouse;
        private float m_DragStartValue;

        internal bool IsDragging => m_Dragging;

        internal Splitter(Orientation orientation, float minValue, float maxValue)
        {
            m_Orientation = orientation;
            m_MinValue = minValue;
            m_MaxValue = maxValue;
            m_ControlIdHint = "AndroidLogcatSplitter".GetHashCode();
        }

        internal bool OnGUI(Rect splitterRect, ref float currentValue, bool invertDelta = false)
        {
            int controlId = GUIUtility.GetControlID(m_ControlIdHint, FocusType.Passive, splitterRect);
            var evt = Event.current;

            EditorGUIUtility.AddCursorRect(
                splitterRect,
                m_Orientation == Orientation.Vertical ? MouseCursor.ResizeHorizontal : MouseCursor.ResizeVertical);

            if (evt.type == EventType.Repaint)
            {
                var lineColor = EditorGUIUtility.isProSkin
                    ? new Color(0.12f, 0.12f, 0.12f, 1f)
                    : new Color(0.55f, 0.55f, 0.55f, 1f);
                EditorGUI.DrawRect(splitterRect, lineColor);
            }

            bool changed = false;
            switch (evt.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (evt.button == 0 && splitterRect.Contains(evt.mousePosition))
                    {
                        GUIUtility.hotControl = controlId;
                        m_Dragging = true;
                        m_DragStartMouse = m_Orientation == Orientation.Vertical ? evt.mousePosition.x : evt.mousePosition.y;
                        m_DragStartValue = currentValue;
                        evt.Use();
                    }
                    break;

                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == controlId && m_Dragging)
                    {
                        float currentMouse = m_Orientation == Orientation.Vertical ? evt.mousePosition.x : evt.mousePosition.y;
                        float delta = currentMouse - m_DragStartMouse;
                        if (invertDelta)
                            delta = -delta;

                        float next = Mathf.Clamp(m_DragStartValue + delta, m_MinValue, m_MaxValue);
                        if (!Mathf.Approximately(next, currentValue))
                        {
                            currentValue = next;
                            changed = true;
                        }
                        evt.Use();
                    }
                    break;

                case EventType.MouseUp:
                    if (GUIUtility.hotControl == controlId)
                    {
                        GUIUtility.hotControl = 0;
                        m_Dragging = false;
                        evt.Use();
                    }
                    break;
            }

            return changed;
        }
    }
}
