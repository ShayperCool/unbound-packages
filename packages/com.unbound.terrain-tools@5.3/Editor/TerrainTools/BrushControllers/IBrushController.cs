using System.Text;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    public delegate void ResetBrush();

    public interface IBrushController
    {
        bool isInUse { get; }
        void AppendBrushInfo(Terrain terrain, IOnSceneGUI editContext, StringBuilder builder);
        void OnEnterToolMode(BrushShortcutHandler<BrushShortcutType> shortcutHandler);
        void OnExitToolMode(BrushShortcutHandler<BrushShortcutType> shortcutHandler);
        void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext);
        bool OnPaint(Terrain terrain, IOnPaint editContext);
        void OnSceneGUI(Event currentEvent, int controlId, Terrain terrain, IOnSceneGUI editContext);
    }
}
