using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    [Serializable]
    internal class EditablePath : IEditablePath
    {
        [SerializeField] private ShapeType m_ShapeType;
        [SerializeField] private IndexedSelection m_Selection = new IndexedSelection();
        [SerializeField] private List<ControlPoint> m_ControlPoints = new List<ControlPoint>();
        [SerializeField] private bool m_IsOpenEnded;

        private Matrix4x4 m_LocalToWorldMatrix = Matrix4x4.identity;
        private Matrix4x4 m_WorldToLocalMatrix = Matrix4x4.identity;
        private Vector3 m_Forward = Vector3.forward;
        private Vector3 m_Up = Vector3.up;
        private Vector3 m_Right = Vector3.right;
        private IUndoObject m_UndoObject;

        public ShapeType shapeType
        {
            get => m_ShapeType;
            set => m_ShapeType = value;
        }

        public IUndoObject undoObject
        {
            get => m_UndoObject;
            set => m_UndoObject = value;
        }

        public ISelection<int> selection => m_Selection;

        public Matrix4x4 localToWorldMatrix
        {
            get => m_LocalToWorldMatrix;
            set
            {
                m_LocalToWorldMatrix = value;
                m_WorldToLocalMatrix = value.inverse;
            }
        }

        public Matrix4x4 worldToLocalMatrix => m_WorldToLocalMatrix;

        public Vector3 forward
        {
            get => m_Forward;
            set => m_Forward = value;
        }

        public Vector3 up
        {
            get => m_Up;
            set => m_Up = value;
        }

        public Vector3 right
        {
            get => m_Right;
            set => m_Right = value;
        }

        public bool isOpenEnded
        {
            get => pointCount < 3 || m_IsOpenEnded;
            set => m_IsOpenEnded = value;
        }

        public int pointCount => m_ControlPoints.Count;

        public void Clear()
        {
            m_ControlPoints.Clear();
            m_Selection.Clear();
        }

        public ControlPoint GetPointLocal(int index)
        {
            return m_ControlPoints[index];
        }

        public ControlPoint GetPoint(int index)
        {
            return TransformControlPoint(localToWorldMatrix, m_ControlPoints[index]);
        }

        public void SetPoint(int index, ControlPoint controlPoint)
        {
            m_ControlPoints[index] = TransformControlPoint(worldToLocalMatrix, controlPoint);
        }

        public void AddPoint(ControlPoint controlPoint)
        {
            m_ControlPoints.Add(TransformControlPoint(worldToLocalMatrix, controlPoint));
        }

        public void InsertPoint(int index, ControlPoint controlPoint)
        {
            m_ControlPoints.Insert(index, TransformControlPoint(worldToLocalMatrix, controlPoint));
        }

        public void RemovePoint(int index)
        {
            m_ControlPoints.RemoveAt(index);
            if (m_Selection != null && m_Selection.Count > 0)
            {
                int[] prev = m_Selection.elements;
                m_Selection.Clear();
                for (int i = 0; i < prev.Length; i++)
                {
                    int idx = prev[i];
                    if (idx < index)
                        m_Selection.Select(idx, true);
                    else if (idx > index)
                        m_Selection.Select(idx - 1, true);
                }
            }
        }

        public bool Select(ISelector<Vector3> selector)
        {
            if (selector == null)
                return false;

            bool changed = false;
            for (int i = 0; i < pointCount; i++)
            {
                bool shouldSelect = selector.Select(GetPoint(i).position);
                changed |= m_Selection.Select(i, shouldSelect);
            }
            return changed;
        }

        private static ControlPoint TransformControlPoint(Matrix4x4 matrix, ControlPoint cp)
        {
            if (matrix == Matrix4x4.identity)
                return cp;

            ControlPoint result = cp;
            result.position = matrix.MultiplyPoint3x4(cp.position);
            result.localLeftTangent = matrix.MultiplyVector(cp.localLeftTangent);
            result.localRightTangent = matrix.MultiplyVector(cp.localRightTangent);
            result.continuousCache.leftTangent = matrix.MultiplyVector(cp.continuousCache.leftTangent);
            result.continuousCache.rightTangent = matrix.MultiplyVector(cp.continuousCache.rightTangent);
            result.brokenCache.leftTangent = matrix.MultiplyVector(cp.brokenCache.leftTangent);
            result.brokenCache.rightTangent = matrix.MultiplyVector(cp.brokenCache.rightTangent);
            return result;
        }
    }
}
