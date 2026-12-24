using System;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path.GUIFramework
{
    internal class ClickAction : HoveredControlAction
    {
        private readonly int m_Button;
        private readonly bool m_UseEvent;
        public Action<IGUIState, Control> onClick;

        public ClickAction(Control control, int button, bool useEvent = true)
            : base(control)
        {
            m_Button = button;
            m_UseEvent = useEvent;
        }

        protected override bool CanTrigger(IGUIState guiState)
        {
            return base.CanTrigger(guiState) && guiState.eventType == EventType.MouseDown && guiState.mouseButton == m_Button;
        }

        protected override bool CanFinish(IGUIState guiState) => true;

        protected override void OnTrigger(IGUIState guiState)
        {
            onClick?.Invoke(guiState, hoveredControl);
            if (m_UseEvent)
                guiState.UseEvent();
        }
    }
}
