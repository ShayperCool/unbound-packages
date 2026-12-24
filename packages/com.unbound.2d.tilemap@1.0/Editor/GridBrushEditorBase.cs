#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace UnityEditor.Tilemaps
{
    [CustomEditor(typeof(GridBrushBase))]
    [MovedFrom(true, "UnityEditor", "UnityEditor")]
    public class GridBrushEditorBase : Editor
    {
        public virtual GameObject[] validTargets => null;

        public virtual bool canChangeZPosition
        {
            get => true;
            set { }
        }

        public virtual bool shouldSaveBrushForSelection => true;

        public virtual string tooltip => null;

        public virtual Texture2D icon => null;

        public GridBrushEditorBase()
        {
        }

        public virtual void OnPaintSceneGUI(
            GridLayout gridLayout,
            GameObject brushTarget,
            BoundsInt position,
            GridBrushBase.Tool tool,
            bool executing)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint || gridLayout == null)
                return;

            Color marqueeColor = Color.white;
            if (tool == GridBrushBase.Tool.Pick && executing)
                marqueeColor = Color.cyan;
            else if (tool == GridBrushBase.Tool.Paint && executing)
                marqueeColor = Color.yellow;
            else if (tool == GridBrushBase.Tool.Select || tool == GridBrushBase.Tool.Move)
                marqueeColor = new Color(1f, 0.65f, 0f, 1f);

            if (position.zMin != 0)
            {
                BoundsInt zeroBounds = new BoundsInt(position.xMin, position.yMin, 0, position.size.x, position.size.y, 1);
                GridEditorUtility.DrawGridMarquee(gridLayout, zeroBounds, marqueeColor);
                GridEditorUtility.DrawGridMarquee(gridLayout, position, Color.blue);
            }
            else
            {
                GridEditorUtility.DrawGridMarquee(gridLayout, position, marqueeColor);
            }
        }

        public virtual void OnPaintInspectorGUI()
        {
            OnInspectorGUI();
        }

        public virtual void OnSelectionInspectorGUI()
        {
        }

        public virtual void OnSelectionSceneGUI(GridLayout gridLayout, GameObject brushTarget)
        {
        }

        public virtual void OnSceneGUI(GridLayout gridLayout, GameObject brushTarget)
        {
        }

        public virtual void OnMouseEnter()
        {
        }

        public virtual void OnMouseLeave()
        {
        }

        public virtual void OnToolActivated(GridBrushBase.Tool tool)
        {
        }

        public virtual void OnToolDeactivated(GridBrushBase.Tool tool)
        {
        }

        public virtual void RegisterUndo(GameObject brushTarget, GridBrushBase.Tool tool)
        {
        }
    }
}
#endif
