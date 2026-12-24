using System;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path.GUIFramework
{
    internal class SliderAction : HoveredControlAction
    {
        public Action<IGUIState, Control, Vector3> onSliderBegin;
        public Action<IGUIState, Control, Vector3> onSliderChanged;
        public Action<IGUIState, Control, Vector3> onSliderEnd;

        public SliderAction(Control control) : base(control) { }

        protected override bool CanTrigger(IGUIState guiState)
        {
            return base.CanTrigger(guiState) && guiState.eventType == EventType.MouseDown && guiState.mouseButton == 0;
        }

        protected override bool CanFinish(IGUIState guiState)
        {
            return guiState.eventType == EventType.MouseUp && guiState.hotControl == ID;
        }
    }
}
