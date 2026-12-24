using System;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal class EditablePathController : IEditablePathController
    {
        private ISnapping<Vector3> m_Snapping = new Snapping();

        public IEditablePath editablePath { get; set; }
        public IEditablePath closestEditablePath => editablePath;
        public ISnapping<Vector3> snapping { get => m_Snapping; set => m_Snapping = value ?? new Snapping(); }
        public bool enableSnapping { get; set; }

        public void RegisterUndo(string name)
        {
            editablePath?.undoObject?.RegisterUndo(name);
        }

        public void ClearSelection()
        {
            editablePath?.selection?.Clear();
        }

        public void SelectPoint(int index, bool select)
        {
            editablePath?.selection?.Select(index, select);
        }

        public void CreatePoint(int index, Vector3 position)
        {
            if (editablePath == null) return;
            Vector3 pos = enableSnapping ? snapping.Snap(position) : position;
            editablePath.InsertPoint(index + 1, new ControlPoint { position = pos });
        }

        public void RemoveSelectedPoints()
        {
            if (editablePath == null || editablePath.selection == null) return;
            int[] selected = editablePath.selection.elements;
            Array.Sort(selected);
            for (int i = selected.Length - 1; i >= 0; i--)
            {
                if (selected[i] >= 0 && selected[i] < editablePath.pointCount)
                    editablePath.RemovePoint(selected[i]);
            }
            editablePath.selection.Clear();
        }

        public void MoveSelectedPoints(Vector3 delta)
        {
            if (editablePath == null || editablePath.selection == null) return;
            int[] selected = editablePath.selection.elements;
            for (int i = 0; i < selected.Length; i++)
            {
                int idx = selected[i];
                if (idx < 0 || idx >= editablePath.pointCount) continue;
                ControlPoint cp = editablePath.GetPoint(idx);
                Vector3 nextPos = cp.position + delta;
                cp.position = enableSnapping ? snapping.Snap(nextPos) : nextPos;
                editablePath.SetPoint(idx, cp);
            }
        }

        public void MoveEdge(int index, Vector3 delta)
        {
            if (editablePath == null || editablePath.pointCount < 2) return;
            int nextIdx = (index + 1) % editablePath.pointCount;
            ControlPoint p0 = editablePath.GetPoint(index);
            ControlPoint p1 = editablePath.GetPoint(nextIdx);
            p0.position += delta;
            p1.position += delta;
            editablePath.SetPoint(index, p0);
            editablePath.SetPoint(nextIdx, p1);
        }

        public void SetLeftTangent(int index, Vector3 position, bool setToLinear, bool mirror, Vector3 cachedRightTangent, TangentMode cachedTangentMode)
        {
            if (editablePath == null) return;
            ControlPoint cp = editablePath.GetPoint(index);
            cp.leftTangent = position;
            if (setToLinear)
                cp.localLeftTangent = Vector3.zero;
            if (mirror)
                cp.localRightTangent = -cp.localLeftTangent;
            editablePath.SetPoint(index, cp);
        }

        public void SetRightTangent(int index, Vector3 position, bool setToLinear, bool mirror, Vector3 cachedLeftTangent, TangentMode cachedTangentMode)
        {
            if (editablePath == null) return;
            ControlPoint cp = editablePath.GetPoint(index);
            cp.rightTangent = position;
            if (setToLinear)
                cp.localRightTangent = Vector3.zero;
            if (mirror)
                cp.localLeftTangent = -cp.localRightTangent;
            editablePath.SetPoint(index, cp);
        }

        public void ClearClosestPath()
        {
        }

        public void AddClosestPath(float distance)
        {
        }
    }
}
