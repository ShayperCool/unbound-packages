using System;
using UnityEditor.U2D.Common.Path.GUIFramework;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal class CreatePointAction : ClickAction
    {
        public Func<int, Vector3> guiToWorld;
        public Action<int, Vector3> onCreatePoint;

        public CreatePointAction(Control control)
            : base(control, 0, false)
        {
        }
    }
}
