#if UNITY_EDITOR
using UnityEditor.EditorTools;
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public abstract class RotateTool : TilemapEditorTool
    {
        protected void Rotate(GridBrushBase.RotationDirection direction)
        {
            GridBrushBase brush = GridPaintingState.gridBrush;
            if (brush == null)
                return;

            GridLayout.CellLayout layout = GridLayout.CellLayout.Rectangle;
            GameObject target = GridPaintingState.scenePaintTarget;
            if (target != null)
            {
                GridLayout gl = target.GetComponentInParent<GridLayout>();
                if (gl != null)
                    layout = gl.cellLayout;
            }
            brush.Rotate(direction, layout);
        }

        public override void OnToolGUI(EditorWindow window)
        {
            ToolManager.RestorePreviousPersistentTool();
        }
    }

    public sealed class RotateClockwiseTool : RotateTool
    {
        protected override string tooltipStringFormat => "Rotates the contents of the brush clockwise ({0})";
        protected override string shortcutId => "Grid Painting/Rotate Clockwise";

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_IconContent == null)
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unity.2d.tilemap/Editor/Icons/Grid.RotateCW.png");
                    m_IconContent = new GUIContent(tex, GetTooltipText(tooltipStringFormat, shortcutId));
                }
                return m_IconContent;
            }
        }

        public RotateClockwiseTool()
        {
        }

        public override void OnActivated()
        {
            base.OnActivated();
            Rotate(GridBrushBase.RotationDirection.Clockwise);
            ToolManager.RestorePreviousPersistentTool();
        }
    }

    public sealed class RotateCounterClockwiseTool : RotateTool
    {
        protected override string tooltipStringFormat => "Rotates the contents of the brush counter-clockwise ({0})";
        protected override string shortcutId => "Grid Painting/Rotate Anti-Clockwise";

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_IconContent == null)
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unity.2d.tilemap/Editor/Icons/Grid.RotateACW.png");
                    m_IconContent = new GUIContent(tex, GetTooltipText(tooltipStringFormat, shortcutId));
                }
                return m_IconContent;
            }
        }

        public RotateCounterClockwiseTool()
        {
        }

        public override void OnActivated()
        {
            base.OnActivated();
            Rotate(GridBrushBase.RotationDirection.CounterClockwise);
            ToolManager.RestorePreviousPersistentTool();
        }
    }
}
#endif
