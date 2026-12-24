#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor.Overlays;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.U2D.Sprites
{
    internal class SpriteSelectionChangeEvent : EventBase<SpriteSelectionChangeEvent>
    {
        public SpriteSelectionChangeEvent()
        {
        }
    }

    [InitializeOnLoad]
    internal class SpriteEditorWindow : SpriteUtilityWindow, ISpriteEditor, ISupportsOverlays
    {
        [SerializeField]
        private UnityEngine.Object m_SelectedObject;

        [SerializeField]
        private string m_SelectedSpriteRectGUID;

        [SerializeField]
        private string m_LastUsedModuleTypeName;

        private ISpriteEditorDataProvider m_SpriteDataProvider;
        private List<SpriteRect> m_SpriteRects = new List<SpriteRect>();
        private SpriteRect m_SelectedSpriteRect;
        private List<SpriteEditorModuleBase> m_RegisteredModules = new List<SpriteEditorModuleBase>();
        private SpriteEditorModuleBase m_CurrentModule;
        private VisualElement m_MainVisualContainer;
        private VisualElement m_ToolbarRootElement;
        private bool m_TextureIsDirty;
        private bool m_ResetOnNextRepaint;

        private static readonly SpriteDataProviderFactories s_Factories = new SpriteDataProviderFactories();

        static SpriteEditorWindow()
        {
            UnityEditor.SpriteUtilityWindow.SetShowSpriteEditorWindowWithObject(ShowSpriteEditorWindowWithObject);
        }

        public static bool ShowSpriteEditorWindowWithObject(UnityEngine.Object obj)
        {
            SpriteEditorWindow window = GetWindow<SpriteEditorWindow>("Sprite Editor");
            if (window == null)
                return false;
            if (obj != null)
                window.SetSelectedObject(obj);
            window.Show();
            return true;
        }

        [MenuItem("Window/2D/Sprite Editor")]
        internal static void OpenSpriteEditorWindow()
        {
            ShowSpriteEditorWindowWithObject(Selection.activeObject);
        }

        private void OnEnable()
        {
            UnityEditor.SpriteUtilityWindow.SetApplySpriteEditorWindow(OnExternalApply);
            s_Factories.Init();
            EnsureVisualContainers();
            if (m_SelectedObject != null)
                RebuildForSelectedObject(m_SelectedObject);
            else if (Selection.activeObject != null)
                SetSelectedObject(Selection.activeObject);
        }

        private void OnDisable()
        {
            UnityEditor.SpriteUtilityWindow.SetApplySpriteEditorWindow(null);
            m_CurrentModule?.OnModuleDeactivate();
            m_CurrentModule = null;
        }

        private void OnExternalApply()
        {
            if (m_SelectedObject != null)
                RebuildForSelectedObject(m_SelectedObject);
        }

        private void EnsureVisualContainers()
        {
            if (m_MainVisualContainer == null)
            {
                m_MainVisualContainer = new VisualElement { name = "SpriteEditorMainContainer" };
                rootVisualElement?.Add(m_MainVisualContainer);
            }
            if (m_ToolbarRootElement == null)
            {
                m_ToolbarRootElement = new VisualElement { name = "SpriteEditorToolbar" };
            }
        }

        internal void SetSelectedObject(UnityEngine.Object obj)
        {
            m_SelectedObject = obj;
            RebuildForSelectedObject(obj);
        }

        private void RebuildForSelectedObject(UnityEngine.Object obj)
        {
            m_CurrentModule?.OnModuleDeactivate();
            m_CurrentModule = null;
            m_RegisteredModules.Clear();
            m_TextureIsDirty = false;

            m_SpriteDataProvider = s_Factories.GetSpriteEditorDataProviderFromObject(obj);
            if (m_SpriteDataProvider == null)
            {
                m_SpriteRects.Clear();
                m_SelectedSpriteRect = null;
                return;
            }

            m_SpriteDataProvider.InitSpriteEditorDataProvider();
            SpriteRect[] loadedRects = m_SpriteDataProvider.GetSpriteRects();
            m_SpriteRects = loadedRects != null ? new List<SpriteRect>(loadedRects) : new List<SpriteRect>();

            RestoreSelectedSpriteRect();
            RegisterBuiltInAndExternalModules();
            ActivateBestModule();
        }

        private void RestoreSelectedSpriteRect()
        {
            m_SelectedSpriteRect = null;
            if (!string.IsNullOrEmpty(m_SelectedSpriteRectGUID))
            {
                GUID targetGuid = new GUID(m_SelectedSpriteRectGUID);
                for (int i = 0; i < m_SpriteRects.Count; i++)
                {
                    if (m_SpriteRects[i] != null && m_SpriteRects[i].spriteID == targetGuid)
                    {
                        m_SelectedSpriteRect = m_SpriteRects[i];
                        return;
                    }
                }
            }
            if (m_SpriteRects.Count > 0)
                m_SelectedSpriteRect = m_SpriteRects[0];
        }

        private void RegisterBuiltInAndExternalModules()
        {
            var es = new EventSystem();
            var us = new UndoSystem();
            var ad = new AssetDatabaseSystem();

            TryRegisterModule(new SpriteFrameModule(this, es, us, ad));
            TryRegisterModule(new SpritePolygonModeModule(this, es, us, ad));
            TryRegisterModule(new SpriteOutlineModule(this, es, us, ad));
            TryRegisterModule(new SpritePhysicsShapeModule(this, es, us, ad));
            TryRegisterModule(new UnityEditor._2D.Sprite.Editor.SpriteSecondaryTexturesModule(this, es, us, ad));

            // Discover third-party SpriteEditorModuleBase implementations
            var discovered = TypeCache.GetTypesDerivedFrom<SpriteEditorModuleBase>();
            var modeTypes = new List<Type>();
            for (int i = 0; i < discovered.Count; i++)
            {
                Type t = discovered[i];
                if (t == null || t.IsAbstract || t.Assembly == typeof(SpriteEditorWindow).Assembly)
                    continue;
                if (typeof(SpriteEditorModeBase).IsAssignableFrom(t))
                {
                    modeTypes.Add(t);
                    var modeAttr = t.GetCustomAttribute<SpriteEditorModuleModeAttribute>(false);
                    if (modeAttr == null || !modeAttr.showAsModule)
                        continue;
                }
                if (t.GetConstructor(Type.EmptyTypes) == null)
                    continue;
                try
                {
                    if (Activator.CreateInstance(t) is SpriteEditorModuleBase extMod)
                    {
                        extMod.spriteEditor = this;
                        TryRegisterModule(extMod);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"Failed to instantiate SpriteEditorModuleBase '{t.FullName}': {ex.Message}");
                }
            }

            // Attach SpriteEditorModeBase modes to supporting modules
            for (int i = 0; i < m_RegisteredModules.Count; i++)
            {
                if (m_RegisteredModules[i] is SpriteEditorModuleModeSupportBase support)
                {
                    var matchingModes = new List<Type>();
                    Type modType = support.GetType();
                    for (int m = 0; m < modeTypes.Count; m++)
                    {
                        var attr = modeTypes[m].GetCustomAttribute<SpriteEditorModuleModeAttribute>(false);
                        if (attr != null && attr.ContainsType(modType))
                            matchingModes.Add(modeTypes[m]);
                    }
                    if (matchingModes.Count > 0)
                        support.SetModuleModes(matchingModes);
                }
            }
        }

        private void TryRegisterModule(SpriteEditorModuleBase module)
        {
            if (module == null || m_SpriteDataProvider == null)
                return;
            var req = module.GetType().GetCustomAttribute<RequireSpriteDataProviderAttribute>(false);
            if (req != null && !req.ContainsAllType(m_SpriteDataProvider))
                return;
            if (!module.CanBeActivated())
                return;
            m_RegisteredModules.Add(module);
        }

        private void ActivateBestModule()
        {
            SpriteEditorModuleBase chosen = null;
            if (!string.IsNullOrEmpty(m_LastUsedModuleTypeName))
            {
                for (int i = 0; i < m_RegisteredModules.Count; i++)
                {
                    if (m_RegisteredModules[i].GetType().FullName == m_LastUsedModuleTypeName)
                    {
                        chosen = m_RegisteredModules[i];
                        break;
                    }
                }
            }
            if (chosen == null && m_RegisteredModules.Count > 0)
                chosen = m_RegisteredModules[0];

            m_CurrentModule = chosen;
            if (m_CurrentModule != null)
            {
                m_LastUsedModuleTypeName = m_CurrentModule.GetType().FullName;
                m_CurrentModule.OnModuleActivate();
            }
        }

        private void OnGUI()
        {
            if (m_ResetOnNextRepaint)
            {
                m_ResetOnNextRepaint = false;
                ResetZoomAndScrollInternal();
            }

            Rect toolbarRect = new Rect(0f, 0f, position.width, 22f);
            m_CurrentModule?.DoToolbarGUI(toolbarRect);
            DoTextureGUI();
            m_CurrentModule?.DoMainGUI();
            m_CurrentModule?.DoPostGUI();
        }

        // ISpriteEditor implementation

        public List<SpriteRect> spriteRects
        {
            set => m_SpriteRects = value ?? new List<SpriteRect>();
        }

        public SpriteRect selectedSpriteRect
        {
            get => m_SelectedSpriteRect;
            set
            {
                if (ReferenceEquals(m_SelectedSpriteRect, value))
                    return;
                m_SelectedSpriteRect = value;
                m_SelectedSpriteRectGUID = value != null ? value.spriteID.ToString() : string.Empty;
                if (m_MainVisualContainer != null)
                {
                    using (var evt = SpriteSelectionChangeEvent.GetPooled())
                    {
                        evt.target = m_MainVisualContainer;
                        m_MainVisualContainer.SendEvent(evt);
                    }
                }
            }
        }

        public bool enableMouseMoveEvent
        {
            set => wantsMouseMove = value;
        }

        public bool editingDisabled => EditorApplication.isPlayingOrWillChangePlaymode;

        public Rect windowDimension => position;

        public float zoomLevel
        {
            get => m_Zoom;
            set => m_Zoom = value;
        }

        public Vector2 scrollPosition
        {
            get => m_ScrollPosition;
            set => m_ScrollPosition = value;
        }

        public bool showAlpha
        {
            get => m_ShowAlpha;
            set => m_ShowAlpha = value;
        }

        public float mipLevel
        {
            get => m_MipLevel;
            set => m_MipLevel = value;
        }

        public T GetDataProvider<T>() where T : class
        {
            return m_SpriteDataProvider?.GetDataProvider<T>();
        }

        public bool HandleSpriteSelection()
        {
            return false;
        }

        public void RequestRepaint()
        {
            Repaint();
        }

        public void SetDataModified()
        {
            m_TextureIsDirty = true;
        }

        public void ApplyOrRevertModification(bool apply)
        {
            bool shouldReimport = false;
            if (m_CurrentModule != null)
                shouldReimport = m_CurrentModule.ApplyRevert(apply);

            if (apply && m_SpriteDataProvider != null)
            {
                m_SpriteDataProvider.Apply();
                if (shouldReimport && m_SpriteDataProvider.targetObject is AssetImporter importer)
                    importer.SaveAndReimport();
            }

            m_TextureIsDirty = false;
        }

        public VisualElement GetMainVisualContainer()
        {
            EnsureVisualContainers();
            return m_MainVisualContainer;
        }

        public VisualElement GetToolbarRootElement()
        {
            EnsureVisualContainers();
            return m_ToolbarRootElement;
        }

        public void SetPreviewTexture(Texture2D texture, int width, int height)
        {
            m_Texture = texture;
            m_TextureRect = new Rect(0f, 0f, width, height);
        }

        public void ResetZoomAndScroll()
        {
            m_ResetOnNextRepaint = true;
            ResetZoomAndScrollInternal();
        }
    }
}
#endif
