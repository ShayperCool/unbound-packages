using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal class PathEditor
    {
        public IEditablePathController controller { get; set; }
        public IDrawer drawer { get; set; } = new Drawer();
        public bool linearTangentIsZero { get; set; }

        public void OnGUI()
        {
        }
    }
}
