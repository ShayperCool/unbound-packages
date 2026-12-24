using System;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path.GUIFramework
{
    internal class GenericControl : Control
    {
        public Func<int> count;
        public Func<int, Vector3> position;
        public Func<int, Vector3> forward;
        public Func<int, Vector3> up;
        public Func<int, Vector3> right;
        public Func<IGUIState, int, float> distance;
        public Action<IGUIState, Control, int> onRepaint;

        public GenericControl(string name) : base(name) { }

        protected override int GetCount() => count != null ? count() : base.GetCount();
        protected override Vector3 GetPosition(IGUIState guiState, int index) => position != null ? position(index) : base.GetPosition(guiState, index);
        protected override Vector3 GetForward(IGUIState guiState, int index) => forward != null ? forward(index) : base.GetForward(guiState, index);
        protected override Vector3 GetUp(IGUIState guiState, int index) => up != null ? up(index) : base.GetUp(guiState, index);
        protected override Vector3 GetRight(IGUIState guiState, int index) => right != null ? right(index) : base.GetRight(guiState, index);

        protected override LayoutData OnBeginLayout(LayoutData data, IGUIState guiState)
        {
            if (distance != null)
                data.distance = distance(guiState, data.index);
            return data;
        }

        protected override void OnRepaint(IGUIState guiState, int index)
        {
            onRepaint?.Invoke(guiState, this, index);
        }
    }
}
