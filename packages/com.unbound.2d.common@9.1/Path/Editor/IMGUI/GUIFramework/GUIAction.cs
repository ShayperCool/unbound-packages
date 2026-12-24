using System;

namespace UnityEditor.U2D.Common.Path.GUIFramework
{
    internal abstract class GUIAction
    {
        public Func<IGUIState, GUIAction, bool> enable;
        public Func<IGUIState, GUIAction, bool> enableRepaint;
        public Action<IGUIState, GUIAction> repaintOnMouseMove;

        public int ID { get; private set; }

        public void OnGUI(IGUIState guiState)
        {
            if (enable != null && !enable(guiState, this))
                return;

            ID = GetActionID(guiState);
            if (CanTrigger(guiState))
                OnTrigger(guiState);
            else if (CanFinish(guiState))
                OnFinish(guiState);
            else
                OnPerform(guiState);
        }

        public bool IsEnabled(IGUIState guiState) => enable == null || enable(guiState, this);
        public bool IsRepaintEnabled(IGUIState guiState) => enableRepaint == null || enableRepaint(guiState, this);

        protected virtual int GetActionID(IGUIState guiState) => 0;
        protected abstract bool CanTrigger(IGUIState guiState);
        protected abstract bool CanFinish(IGUIState guiState);
        protected virtual void OnTrigger(IGUIState guiState) { }
        protected virtual void OnPerform(IGUIState guiState) { }
        protected virtual void OnFinish(IGUIState guiState) { }
    }
}
