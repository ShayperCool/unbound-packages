using System;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path.GUIFramework
{
    internal class CommandAction : GUIAction
    {
        private readonly string m_CommandName;
        public Action<IGUIState> onCommand;

        public CommandAction(string commandName)
        {
            m_CommandName = commandName;
        }

        protected override bool CanTrigger(IGUIState guiState)
        {
            return (guiState.eventType == EventType.ValidateCommand || guiState.eventType == EventType.ExecuteCommand)
                   && guiState.commandName == m_CommandName;
        }

        protected override bool CanFinish(IGUIState guiState) => true;

        protected override void OnTrigger(IGUIState guiState)
        {
            if (guiState.eventType == EventType.ExecuteCommand)
                onCommand?.Invoke(guiState);
            guiState.UseEvent();
        }
    }
}
