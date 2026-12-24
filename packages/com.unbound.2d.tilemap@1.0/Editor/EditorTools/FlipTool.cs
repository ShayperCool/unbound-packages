#if UNITY_EDITOR
using UnityEditor.EditorTools;
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public abstract class FlipTool : TilemapEditorTool
    {
        protected void Flip(GridBrushBase.FlipAxis axis)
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
            brush.Flip(axis, layout);
        }

        public override void OnToolGUI(EditorWindow window)
        {
            ToolManager.RestorePreviousPersistentTool();
        }
    }

    public sealed class FlipXTool : FlipTool
    {
        protected override string tooltipStringFormat => "Flips the contents of the brush in the X Axis ({0})";
        protected override string shortcutId => "Grid Painting/Flip X";

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_IconContent == null)
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unity.2d.tilemap/Editor/Icons/Grid.FlipX.png");
                    m_IconContent = new GUIContent(tex, GetTooltipText(tooltipStringFormat, shortcutId));
                }
                return m_IconContent;
            }
        }

        public FlipXTool()
        {
        }

        public override void OnActivated()
        {
            base.OnActivated();
            Flip(GridBrushBase.FlipAxis.X);
            ToolManager.RestorePreviousPersistentTool();
        }
    }

    public sealed class FlipYTool : FlipTool
    {
        protected override string tooltipStringFormat => "Flips the contents of the brush in the Y Axis ({0})";
        protected override string shortcutId => "Grid Painting/Flip Y";

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_IconContent == null)
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unity.2d.tilemap/Editor/Icons/Grid.FlipY.png");
                    m_IconContent = new GUIContent(tex, GetTooltipText(tooltipStringFormat, shortcutId));
                }
                return m_IconContent;
            }
        }

        public FlipYTool()
        {
        }

        public override void OnActivated()
        {
            base.OnActivated();
            Flip(GridBrushBase.FlipAxis.Y);
            ToolManager.RestorePreviousPersistentTool();
        }
    }
}
#endif
