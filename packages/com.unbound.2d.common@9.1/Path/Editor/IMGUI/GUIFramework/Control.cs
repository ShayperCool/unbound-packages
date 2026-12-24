using UnityEngine;

namespace UnityEditor.U2D.Common.Path.GUIFramework
{
    internal abstract class Control
    {
        public string name { get; }
        public int nameHashCode { get; }
        public int ID { get; private set; }
        public int actionID { get; private set; }
        public LayoutData layoutData { get; set; }
        public LayoutData hotLayoutData { get; set; }

        protected Control(string name)
        {
            this.name = name ?? string.Empty;
            nameHashCode = this.name.GetHashCode();
        }

        public void GetControl(IGUIState guiState)
        {
            ID = guiState.GetControlID(nameHashCode, FocusType.Passive);
            actionID = guiState.GetControlID(nameHashCode, FocusType.Passive);
        }

        public void BeginLayout(IGUIState guiState)
        {
            layoutData = LayoutData.zero;
            OnBeginLayout(guiState);
        }

        public void Layout(IGUIState guiState)
        {
            int count = GetCount();
            for (int i = 0; i < count; i++)
            {
                LayoutData data = new LayoutData
                {
                    index = i,
                    distance = float.MaxValue,
                    position = GetPosition(guiState, i),
                    forward = GetForward(guiState, i),
                    up = GetUp(guiState, i),
                    right = GetRight(guiState, i),
                    userData = GetUserData(guiState, i),
                };
                layoutData = LayoutData.Nearest(layoutData, OnBeginLayout(data, guiState));
            }
            guiState.AddControl(ID, layoutData.distance);
        }

        public void EndLayout(IGUIState guiState)
        {
            OnEndLayout(guiState);
        }

        public void Repaint(IGUIState guiState)
        {
            int count = GetCount();
            for (int i = 0; i < count; i++)
                OnRepaint(guiState, i);
        }

        protected virtual int GetCount() => 1;
        protected virtual Vector3 GetPosition(IGUIState guiState, int index) => Vector3.zero;
        protected virtual Vector3 GetForward(IGUIState guiState, int index) => Vector3.forward;
        protected virtual Vector3 GetUp(IGUIState guiState, int index) => Vector3.up;
        protected virtual Vector3 GetRight(IGUIState guiState, int index) => Vector3.right;
        protected virtual object GetUserData(IGUIState guiState, int index) => null;
        protected virtual void OnBeginLayout(IGUIState guiState) { }
        protected virtual LayoutData OnBeginLayout(LayoutData data, IGUIState guiState) => data;
        protected virtual void OnEndLayout(IGUIState guiState) { }
        protected virtual void OnRepaint(IGUIState guiState, int index) { }
    }
}
