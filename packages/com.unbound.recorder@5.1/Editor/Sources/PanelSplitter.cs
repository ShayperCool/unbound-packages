// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.Recorder
{
    internal class PanelSplitter : VisualElement
    {
        private readonly VisualElement m_LeftPane;
        private readonly float m_MinWidth;
        private readonly float m_MaxWidth;
        private bool m_Dragging;
        private float m_StartMouseX;
        private float m_StartWidth;

        public PanelSplitter(VisualElement leftPane, float minWidth = 150.0f, float maxWidth = 450.0f)
        {
            m_LeftPane = leftPane;
            m_MinWidth = minWidth;
            m_MaxWidth = maxWidth;
            style.width = 4.0f;

            RegisterCallback<MouseDownEvent>(OnMouseDown);
            RegisterCallback<MouseMoveEvent>(OnMouseMove);
            RegisterCallback<MouseUpEvent>(OnMouseUp);
        }

        private void OnMouseDown(MouseDownEvent evt)
        {
            if (evt.button != 0 || m_LeftPane == null)
                return;
            m_Dragging = true;
            m_StartMouseX = evt.mousePosition.x;
            m_StartWidth = m_LeftPane.resolvedStyle.width;
            this.CaptureMouse();
            evt.StopPropagation();
        }

        private void OnMouseMove(MouseMoveEvent evt)
        {
            if (!m_Dragging || m_LeftPane == null)
                return;
            float delta = evt.mousePosition.x - m_StartMouseX;
            m_LeftPane.style.width = Mathf.Clamp(m_StartWidth + delta, m_MinWidth, m_MaxWidth);
            evt.StopPropagation();
        }

        private void OnMouseUp(MouseUpEvent evt)
        {
            if (!m_Dragging)
                return;
            m_Dragging = false;
            this.ReleaseMouse();
            evt.StopPropagation();
        }
    }
}
