using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal class ScriptablePath : ScriptableObject, IEditablePath, IUndoObject
    {
        [SerializeField]
        private EditablePath m_EditablePath = new EditablePath();

        [SerializeField]
        private bool m_Modified = false;

        private IUndoObject m_UndoObject;

        public ShapeType shapeType
        {
            get => m_EditablePath.shapeType;
            set => m_EditablePath.shapeType = value;
        }

        public IUndoObject undoObject
        {
            get => m_UndoObject ?? this;
            set => m_UndoObject = value;
        }

        public ISelection<int> selection => m_EditablePath.selection;

        public Matrix4x4 localToWorldMatrix
        {
            get => m_EditablePath.localToWorldMatrix;
            set => m_EditablePath.localToWorldMatrix = value;
        }

        public Vector3 forward
        {
            get => m_EditablePath.forward;
            set => m_EditablePath.forward = value;
        }

        public Vector3 up
        {
            get => m_EditablePath.up;
            set => m_EditablePath.up = value;
        }

        public Vector3 right
        {
            get => m_EditablePath.right;
            set => m_EditablePath.right = value;
        }

        public bool isOpenEnded
        {
            get => m_EditablePath.isOpenEnded;
            set => m_EditablePath.isOpenEnded = value;
        }

        public int pointCount => m_EditablePath.pointCount;

        public virtual void Clear()
        {
            m_EditablePath.Clear();
        }

        public virtual ControlPoint GetPoint(int index)
        {
            return m_EditablePath.GetPoint(index);
        }

        public virtual ControlPoint GetPointLocal(int index)
        {
            return m_EditablePath.GetPointLocal(index);
        }

        public virtual void SetPoint(int index, ControlPoint controlPoint)
        {
            m_EditablePath.SetPoint(index, controlPoint);
        }

        public virtual void AddPoint(ControlPoint controlPoint)
        {
            m_EditablePath.AddPoint(controlPoint);
        }

        public virtual void InsertPoint(int index, ControlPoint controlPoint)
        {
            m_EditablePath.InsertPoint(index, controlPoint);
        }

        public virtual void RemovePoint(int index)
        {
            m_EditablePath.RemovePoint(index);
        }

        public bool Select(ISelector<Vector3> selector)
        {
            return m_EditablePath.Select(selector);
        }

        void IUndoObject.RegisterUndo(string name)
        {
            Undo.RegisterCompleteObjectUndo(this, name);
            m_Modified = true;
        }

        internal bool modified
        {
            get => m_Modified;
            set => m_Modified = value;
        }
    }
}
