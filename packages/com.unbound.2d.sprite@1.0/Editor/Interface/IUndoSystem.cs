#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal interface IUndoSystem
    {
        void RegisterCompleteObjectUndo(UnityEngine.Object obj, string name);
        void ClearUndo(UnityEngine.Object obj);
        void RegisterUndoCallback(Undo.UndoRedoCallback callback);
        void UnregisterUndoCallback(Undo.UndoRedoCallback callback);
    }

    internal class UndoSystem : IUndoSystem
    {
        public void RegisterCompleteObjectUndo(UnityEngine.Object obj, string name)
        {
            if (obj != null)
                Undo.RegisterCompleteObjectUndo(obj, name);
        }

        public void ClearUndo(UnityEngine.Object obj)
        {
            if (obj != null)
                Undo.ClearUndo(obj);
        }

        public void RegisterUndoCallback(Undo.UndoRedoCallback callback)
        {
            Undo.undoRedoPerformed += callback;
        }

        public void UnregisterUndoCallback(Undo.UndoRedoCallback callback)
        {
            Undo.undoRedoPerformed -= callback;
        }
    }
}
#endif
