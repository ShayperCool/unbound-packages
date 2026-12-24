using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path.GUIFramework
{
    internal class GUISystem
    {
        private readonly IGUIState m_GUIState;
        private readonly List<Control> m_Controls = new List<Control>();
        private readonly List<GUIAction> m_Actions = new List<GUIAction>();

        public GUISystem(IGUIState guiState)
        {
            m_GUIState = guiState ?? new GUIState();
        }

        public void AddControl(Control control)
        {
            if (control != null && !m_Controls.Contains(control))
                m_Controls.Add(control);
        }

        public void RemoveControl(Control control)
        {
            m_Controls.Remove(control);
        }

        public void AddAction(GUIAction action)
        {
            if (action != null && !m_Actions.Contains(action))
                m_Actions.Add(action);
        }

        public void RemoveAction(GUIAction action)
        {
            m_Actions.Remove(action);
        }

        public void OnGUI()
        {
            for (int i = 0; i < m_Controls.Count; i++)
                m_Controls[i].GetControl(m_GUIState);

            if (m_GUIState.eventType == EventType.Layout)
            {
                for (int i = 0; i < m_Controls.Count; i++)
                {
                    m_Controls[i].BeginLayout(m_GUIState);
                    m_Controls[i].Layout(m_GUIState);
                    m_Controls[i].EndLayout(m_GUIState);
                }
            }

            for (int i = 0; i < m_Actions.Count; i++)
                m_Actions[i].OnGUI(m_GUIState);

            if (m_GUIState.eventType == EventType.Repaint)
            {
                for (int i = 0; i < m_Controls.Count; i++)
                    m_Controls[i].Repaint(m_GUIState);
            }
        }
    }
}
