using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal class Snapping : ISnapping<Vector3>
    {
        public Vector3 Snap(Vector3 position)
        {
            if (!EditorSnapSettings.gridSnapActive)
                return position;

            Vector3 grid = EditorSnapSettings.move;
            return new Vector3(
                grid.x > 0f ? Mathf.Round(position.x / grid.x) * grid.x : position.x,
                grid.y > 0f ? Mathf.Round(position.y / grid.y) * grid.y : position.y,
                grid.z > 0f ? Mathf.Round(position.z / grid.z) * grid.z : position.z);
        }
    }
}
