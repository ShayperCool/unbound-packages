#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.U2D.Sprites
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public class RequireSpriteDataProviderAttribute : Attribute
    {
        private readonly Type[] m_Types;

        public RequireSpriteDataProviderAttribute(params Type[] types)
        {
            m_Types = types ?? Array.Empty<Type>();
        }

        internal bool ContainsAllType(ISpriteEditorDataProvider provider)
        {
            if (provider == null)
                return false;
            for (int i = 0; i < m_Types.Length; i++)
            {
                if (!provider.HasDataProvider(m_Types[i]))
                    return false;
            }
            return true;
        }

        internal Type[] requiredTypes => m_Types;
    }

    public interface ISpriteEditor
    {
        List<SpriteRect> spriteRects { set; }
        SpriteRect selectedSpriteRect { get; set; }
        bool enableMouseMoveEvent { set; }
        bool editingDisabled { get; }
        Rect windowDimension { get; }
        float zoomLevel { get; set; }
        Vector2 scrollPosition { get; set; }
        bool showAlpha { get; set; }
        float mipLevel { get; set; }

        T GetDataProvider<T>() where T : class;
        bool HandleSpriteSelection();
        void RequestRepaint();
        void SetDataModified();
        void ApplyOrRevertModification(bool apply);
        VisualElement GetMainVisualContainer();

        VisualElement GetToolbarRootElement()
        {
            return null;
        }

        void SetPreviewTexture(Texture2D texture, int width, int height);
        void ResetZoomAndScroll();
    }

    public abstract class SpriteEditorModuleBase
    {
        public ISpriteEditor spriteEditor { get; internal set; }
        public abstract string moduleName { get; }
        public abstract bool CanBeActivated();
        public abstract void DoMainGUI();
        public abstract void DoToolbarGUI(Rect drawArea);
        public abstract void OnModuleActivate();
        public abstract void OnModuleDeactivate();
        public abstract void DoPostGUI();
        public abstract bool ApplyRevert(bool apply);
    }

    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    internal class SpriteEditorModuleModeAttribute : Attribute
    {
        private readonly bool m_ShowAsModule;
        private readonly Type[] m_Types;

        public SpriteEditorModuleModeAttribute(bool showAsModule = false, params Type[] types)
        {
            m_ShowAsModule = showAsModule;
            m_Types = types ?? Array.Empty<Type>();
        }

        internal bool showAsModule => m_ShowAsModule;
        internal Type[] types => m_Types;

        internal bool ContainsType(Type type)
        {
            if (type == null || m_Types == null)
                return false;
            for (int i = 0; i < m_Types.Length; i++)
            {
                if (m_Types[i] == type)
                    return true;
            }
            return false;
        }
    }

    internal abstract class SpriteEditorModuleModeSupportBase : SpriteEditorModuleBase
    {
        private readonly List<SpriteEditorModeBase> m_Modes = new List<SpriteEditorModeBase>();
        private Action m_OnModuleActivate;

        public List<SpriteEditorModeBase> modes => m_Modes;

        public virtual ISpriteEditor modeSpriteEditor => spriteEditor;

        public virtual void SetModuleModes(IEnumerable<Type> modes)
        {
            for (int i = 0; i < m_Modes.Count; i++)
            {
                m_Modes[i]?.OnRemoveFromModule(this);
            }
            m_Modes.Clear();

            if (modes == null)
                return;

            foreach (Type modeType in modes)
            {
                if (modeType == null || modeType.IsAbstract || !typeof(SpriteEditorModeBase).IsAssignableFrom(modeType))
                    continue;
                try
                {
                    if (Activator.CreateInstance(modeType) is SpriteEditorModeBase mode)
                    {
                        mode.spriteEditor = modeSpriteEditor;
                        m_Modes.Add(mode);
                        mode.OnAddToModule(this);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"Failed to instantiate SpriteEditorModeBase '{modeType.FullName}': {ex.Message}");
                }
            }
        }

        public void RegisterModuleActivate(Action onActivate)
        {
            m_OnModuleActivate += onActivate;
        }

        public void UnregisterModuleActivate(Action onActivate)
        {
            m_OnModuleActivate -= onActivate;
        }

        public void SignalModuleActivate()
        {
            m_OnModuleActivate?.Invoke();
        }
    }

    internal abstract class SpriteEditorModeBase : SpriteEditorModuleBase
    {
        public abstract bool ActivateMode();
        public abstract void DeactivateMode();
        public abstract void OnAddToModule(SpriteEditorModuleModeSupportBase module);
        public abstract void OnRemoveFromModule(SpriteEditorModuleModeSupportBase module);
        public abstract void RegisterOnModeRequestActivate(Action<SpriteEditorModeBase> onActivate);
        public abstract void UnregisterOnModeRequestActivate(Action<SpriteEditorModeBase> onActivate);
        public abstract bool ApplyModeData(bool apply, HashSet<Type> dataProviderTypes);
    }
}
#endif
