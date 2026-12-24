#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Object = UnityEngine.Object;

namespace UnityEditor.Tilemaps
{
    [Serializable]
    [HelpURL("tilemaps/tile-palettes/tools/select-tool/grid-selection-properties-reference")]
    [MovedFrom(true, "UnityEditor", "UnityEditor")]
    public class GridSelection : ScriptableObject
    {
        public static event Action gridSelectionChanged;

        [SerializeField]
        private BoundsInt m_Position;

        [SerializeField]
        private GameObject m_Target;

        [SerializeField]
        private Object m_PreviousSelection;

        [SerializeField]
        private GameObject m_OriginalPalette;

        public GridSelection()
        {
        }

        public static bool active
        {
            get
            {
                GridSelection sel = Selection.activeObject as GridSelection;
                return sel != null && sel.m_Target != null;
            }
        }

        public static GameObject target
        {
            get
            {
                GridSelection sel = Selection.activeObject as GridSelection;
                return sel != null ? sel.m_Target : null;
            }
        }

        public static Grid grid
        {
            get
            {
                GameObject t = target;
                return t != null ? t.GetComponentInParent<Grid>() : null;
            }
        }

        public static BoundsInt position
        {
            get
            {
                GridSelection sel = Selection.activeObject as GridSelection;
                return sel != null ? sel.m_Position : default(BoundsInt);
            }
            set
            {
                GridSelection sel = Selection.activeObject as GridSelection;
                if (sel == null)
                    return;

                if (sel.m_Position != value)
                {
                    Undo.RecordObject(sel, "Modify Grid Selection");
                    sel.m_Position = value;
                    gridSelectionChanged?.Invoke();
                }
            }
        }

        public static void Select(Object target, BoundsInt bounds)
        {
            GridSelection existing = Selection.activeObject as GridSelection;
            Object previousSelection = existing != null ? existing.m_PreviousSelection : Selection.activeObject;

            GridSelection sel = ScriptableObject.CreateInstance<GridSelection>();
            sel.hideFlags = HideFlags.HideAndDontSave;
            sel.m_PreviousSelection = previousSelection;
            sel.m_Target = target as GameObject;
            sel.m_Position = bounds;
            sel.m_OriginalPalette = GridPaintingState.palette;
            Undo.RegisterCreatedObjectUndo(sel, "Select Grid");

            if (existing != null)
            {
                existing.m_Target = null;
                existing.m_PreviousSelection = null;
                existing.m_OriginalPalette = null;
            }

            Selection.activeObject = sel;

            if (existing != null && !EditorUtility.IsPersistent(existing))
                Object.DestroyImmediate(existing);

            gridSelectionChanged?.Invoke();
        }

        public static void Clear()
        {
            GridSelection sel = Selection.activeObject as GridSelection;
            if (sel == null || sel.m_Target == null)
                return;

            Undo.RecordObject(sel, "Clear Grid Selection");
            Object prevSelection = sel.m_PreviousSelection;
            sel.m_Position = default(BoundsInt);
            sel.m_Target = null;
            sel.m_OriginalPalette = null;
            Selection.activeObject = prevSelection;
            if (!EditorUtility.IsPersistent(sel))
                Object.DestroyImmediate(sel);
            gridSelectionChanged?.Invoke();
        }

        private void OnDisable()
        {
            if (ReferenceEquals(Selection.activeObject, this) && m_Target != null)
                Clear();
        }
    }
}
#endif
