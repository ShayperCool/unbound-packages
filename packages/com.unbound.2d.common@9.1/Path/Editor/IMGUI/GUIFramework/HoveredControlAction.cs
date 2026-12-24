using System;

namespace UnityEditor.U2D.Common.Path.GUIFramework
{
    internal abstract class HoveredControlAction : GUIAction
    {
        public Control hoveredControl { get; }

        protected HoveredControlAction(Control control)
        {
            hoveredControl = control;
        }

        protected override int GetActionID(IGUIState guiState) => hoveredControl != null ? hoveredControl.actionID : 0;

        protected override bool CanTrigger(IGUIState guiState)
        {
            return hoveredControl != null && guiState.nearestControl == hoveredControl.ID;
        }
    }
}
