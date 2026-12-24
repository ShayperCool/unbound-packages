#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.EditorTools;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public abstract class TilemapEditorTool : EditorTool
    {
        public class ShortcutContext : IShortcutContext
        {
            public bool active { get; set; }

            public ShortcutContext()
            {
            }
        }

        private static readonly Dictionary<Type, TilemapEditorTool> s_ToolCache = new Dictionary<Type, TilemapEditorTool>();

        protected GUIContent m_IconContent;

        protected abstract string tooltipStringFormat { get; }
        protected abstract string shortcutId { get; }

        public static EditorTool[] tilemapEditorTools => GridPaintingState.activeBrushTools;

        [Obsolete]
        public static float tilemapEditorToolsToolbarSize
        {
            get
            {
                EditorTool[] tools = tilemapEditorTools;
                return (tools != null ? tools.Length : 0) * 32f;
            }
        }

        public override bool IsAvailable()
        {
            return GridPaintingState.isEditing && GridPaintingState.gridBrush != null;
        }

        public override void OnActivated()
        {
            UpdateTooltip();
        }

        public virtual bool HandleTool(
            bool isHotControl,
            GridLayout gridLayout,
            GameObject brushTarget,
            Vector3Int gridMousePosition)
        {
            return false;
        }

        protected void UpdateTooltip()
        {
            if (m_IconContent != null)
                m_IconContent.tooltip = GetTooltipText(tooltipStringFormat, shortcutId);
        }

        protected static string GetTooltipText(string tooltipStringFormat, string shortcutId)
        {
            string keys = GetKeysFromToolName(shortcutId);
            if (string.IsNullOrEmpty(tooltipStringFormat))
                return keys ?? string.Empty;
            try
            {
                return string.Format(tooltipStringFormat, keys ?? string.Empty);
            }
            catch (FormatException)
            {
                return tooltipStringFormat;
            }
        }

        protected static string GetKeysFromToolName(string id)
        {
            if (string.IsNullOrEmpty(id))
                return string.Empty;
            try
            {
                if (ShortcutManager.instance != null)
                {
                    ShortcutBinding binding = ShortcutManager.instance.GetShortcutBinding(id);
                    return binding.ToString();
                }
            }
            catch
            {
                // Shortcut id may not be registered in headless test environments.
            }
            return string.Empty;
        }

        public static void SetActiveEditorTool(Type type)
        {
            if (type == null || !type.IsSubclassOf(typeof(TilemapEditorTool)))
                throw new ArgumentException("Type must be a subclass of TilemapEditorTool.", nameof(type));

            EditorTool tool = FindToolInActiveSet(type) ?? GetOrCreateToolInstance(type);
            if (tool != null)
                ToolManager.SetActiveTool(tool);
        }

        public static void ToggleActiveEditorTool(Type type)
        {
            if (type == null || !type.IsSubclassOf(typeof(TilemapEditorTool)))
                throw new ArgumentException("Type must be a subclass of TilemapEditorTool.", nameof(type));

            if (ToolManager.activeToolType == type)
                ToolManager.RestorePreviousPersistentTool();
            else
                SetActiveEditorTool(type);
        }

        internal static EditorTool FindToolInActiveSet(Type type)
        {
            EditorTool[] tools = tilemapEditorTools;
            if (tools != null)
            {
                for (int i = 0; i < tools.Length; i++)
                {
                    if (tools[i] != null && tools[i].GetType() == type)
                        return tools[i];
                }
            }
            return null;
        }

        internal static TilemapEditorTool GetOrCreateToolInstance(Type type)
        {
            if (type == null || type.IsAbstract || !type.IsSubclassOf(typeof(TilemapEditorTool)))
                return null;

            if (s_ToolCache.TryGetValue(type, out TilemapEditorTool existing) && existing != null)
                return existing;

            var inst = ScriptableObject.CreateInstance(type) as TilemapEditorTool;
            if (inst != null)
            {
                inst.hideFlags = HideFlags.HideAndDontSave;
                s_ToolCache[type] = inst;
            }
            return inst;
        }
    }
}
#endif
