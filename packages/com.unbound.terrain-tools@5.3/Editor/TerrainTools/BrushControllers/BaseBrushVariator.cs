using System.Text;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    public abstract class BaseBrushVariator : IBrushController, IBrushTerrainCache
    {
        private readonly string m_ToolName;
        private readonly IBrushEventHandler m_EventHandler;
        private readonly IBrushTerrainCache m_TerrainCache;
        private Vector2 m_InitialMousePosition;
        private static GUIStyle s_CachedSceneLabelStyle;

        protected static GUIStyle s_SceneLabelStyle
        {
            get
            {
                if (s_CachedSceneLabelStyle == null)
                {
                    s_CachedSceneLabelStyle = new GUIStyle(EditorStyles.helpBox);
                }
                return s_CachedSceneLabelStyle;
            }
        }

        public virtual bool isInUse => false;
        public bool canUpdateTerrainUnderCursor => m_TerrainCache != null && m_TerrainCache.canUpdateTerrainUnderCursor;
        public bool isRaycastHitUnderCursorValid => m_TerrainCache != null && m_TerrainCache.isRaycastHitUnderCursorValid;
        public RaycastHit raycastHitUnderCursor => m_TerrainCache != null ? m_TerrainCache.raycastHitUnderCursor : default;
        public Terrain terrainUnderCursor => m_TerrainCache != null ? m_TerrainCache.terrainUnderCursor : null;

        protected BaseBrushVariator(string toolName, IBrushEventHandler eventHandler, IBrushTerrainCache terrainCache)
        {
            m_ToolName = toolName ?? string.Empty;
            m_EventHandler = eventHandler;
            m_TerrainCache = terrainCache;
        }

        public void LockTerrainUnderCursor(bool cursorVisible) => m_TerrainCache?.LockTerrainUnderCursor(cursorVisible);
        public void UnlockTerrainUnderCursor() => m_TerrainCache?.UnlockTerrainUnderCursor();

        public virtual void AppendBrushInfo(Terrain terrain, IOnSceneGUI editContext, StringBuilder builder) { }
        public virtual void OnEnterToolMode(BrushShortcutHandler<BrushShortcutType> shortcutHandler) { }
        public virtual void OnExitToolMode(BrushShortcutHandler<BrushShortcutType> shortcutHandler) { }
        public virtual void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) { }
        public virtual bool OnPaint(Terrain terrain, IOnPaint editContext) => true;

        public virtual void OnSceneGUI(Event currentEvent, int controlId, Terrain terrain, IOnSceneGUI editContext)
        {
            if (currentEvent == null)
                return;

            if (currentEvent.type == EventType.MouseMove || currentEvent.type == EventType.MouseDrag)
                OnModifierUsingMouseMove(currentEvent, terrain, editContext);
            else if (currentEvent.type == EventType.ScrollWheel)
                OnModifierUsingMouseWheel(currentEvent, terrain, editContext);
        }

        protected virtual bool OnBeginModifier()
        {
            if (Event.current != null)
                m_InitialMousePosition = Event.current.mousePosition;
            return true;
        }

        protected virtual bool OnEndModifier() => true;
        protected virtual bool OnModifierUsingMouseMove(Event mouseEvent, Terrain terrain, IOnSceneGUI editContext) => false;
        protected virtual bool OnModifierUsingMouseWheel(Event mouseEvent, Terrain terrain, IOnSceneGUI editContext) => false;

        protected void RequestRepaint() => m_EventHandler?.RequestRepaint();

        protected static Vector2 CalculateMouseDelta(Event mouseEvent, float scale = 1f)
        {
            return mouseEvent != null ? mouseEvent.delta * scale : Vector2.zero;
        }

        protected Vector2 CalculateMouseDeltaFromInitialPosition(Event mouseEvent, float scale = 1f)
        {
            return mouseEvent != null ? (mouseEvent.mousePosition - m_InitialMousePosition) * scale : Vector2.zero;
        }

        protected bool GetEditorPrefs(string name, bool defaultValue)
        {
            return EditorPrefs.GetBool($"{m_ToolName}.{name}", defaultValue);
        }

        protected float GetEditorPrefs(string name, float defaultValue)
        {
            return EditorPrefs.GetFloat($"{m_ToolName}.{name}", defaultValue);
        }

        protected void SetEditorPrefs(string name, bool currentValue)
        {
            EditorPrefs.SetBool($"{m_ToolName}.{name}", currentValue);
        }

        protected void SetEditorPrefs(string name, float currentValue)
        {
            EditorPrefs.SetFloat($"{m_ToolName}.{name}", currentValue);
        }
    }
}
