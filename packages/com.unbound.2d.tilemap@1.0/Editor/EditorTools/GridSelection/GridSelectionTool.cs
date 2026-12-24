#if UNITY_EDITOR
using UnityEditor.EditorTools;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace UnityEditor.Tilemaps
{
    public abstract class GridSelectionTool : EditorTool
    {
        public abstract void HandleTool(ref Vector3 position, ref Quaternion rotation, ref Vector3 scale);

        public override void OnToolGUI(EditorWindow window)
        {
            if (!GridSelection.active || GridSelection.target == null)
                return;

            Tilemap tilemap = GridSelection.target.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            BoundsInt bounds = GridSelection.position;
            Vector3Int pos = bounds.min;
            Matrix4x4 mat = tilemap.GetTransformMatrix(pos);
            Vector3 p = mat.GetColumn(3);
            Quaternion r = mat.rotation;
            Vector3 s = mat.lossyScale;

            EditorGUI.BeginChangeCheck();
            HandleTool(ref p, ref r, ref s);
            if (EditorGUI.EndChangeCheck())
            {
                Matrix4x4 next = Matrix4x4.TRS(p, r, s);
                Undo.RegisterCompleteObjectUndo(tilemap, "Transform Tile Selection");
                foreach (Vector3Int cell in bounds.allPositionsWithin)
                    tilemap.SetTransformMatrix(cell, next);
            }
        }
    }
}
#endif
