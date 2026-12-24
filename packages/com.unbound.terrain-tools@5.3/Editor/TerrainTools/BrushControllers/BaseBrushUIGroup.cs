using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Text;
using UnityEngine;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    public abstract class BaseBrushUIGroup : IBrushUIGroup, IBrushEventHandler, IBrushTerrainCache
    {
        [DataContract]
        [Serializable]
        public class OnPaintOccurrence
        {
            [DataMember, SerializeField] public float xPos;
            [DataMember, SerializeField] public float yPos;
            [DataMember, SerializeField] public string brushTextureAssetPath;
            [DataMember, SerializeField] public float brushStrength;
            [DataMember, SerializeField] public float brushRotation;
            [DataMember, SerializeField] public float brushSize;
            [DataMember, SerializeField] public float duration;

            public OnPaintOccurrence(Texture brushTexture, float brushSize, float brushStrength, float brushRotation, float uvX, float uvY)
            {
                this.brushTextureAssetPath = brushTexture != null ? AssetDatabase.GetAssetPath(brushTexture) : string.Empty;
                this.brushSize = brushSize;
                this.brushStrength = brushStrength;
                // Measured 5.3.4 behavior: brushRotation remains at default 0f in constructor.
                this.brushRotation = 0f;
                this.xPos = uvX;
                this.yPos = uvY;
                this.duration = 0f;
            }
        }

        public static bool isRecording;
        public static event Action brushInfoAccessed;
        private static readonly StringBuilder s_BrushInfoBuilder = new StringBuilder(256);

        private readonly List<IBrushController> m_Controllers = new List<IBrushController>();
        private readonly List<Event> m_RegisteredEvents = new List<Event>();
        private readonly BrushShortcutHandler<BrushShortcutType> m_ShortcutHandler = new BrushShortcutHandler<BrushShortcutType>();

        private IBrushSizeController m_SizeController;
        private IBrushStrengthController m_StrengthController;
        private IBrushRotationController m_RotationController;
        private IBrushSpacingController m_SpacingController;
        private IBrushScatterController m_ScatterController;
        private IBrushSmoothController m_SmoothController;
        private IBrushModifierKeyController m_ModifierKeyController;

        private readonly FilterStack m_FilterStack;
        private readonly FilterStackView m_FilterStackView;
        private readonly Func<TerrainToolsAnalytics.IBrushParameter[]> m_AnalyticsCall;
        private bool m_TerrainLocked;
        private bool m_RepaintRequested;
        private string m_ValidationMessage = string.Empty;

        protected BaseBrushUIGroup(string name, Func<TerrainToolsAnalytics.IBrushParameter[]> analyticsCall = null)
        {
            brushName = name ?? string.Empty;
            m_AnalyticsCall = analyticsCall;
            m_FilterStack = ScriptableObject.CreateInstance<FilterStack>();
            if (m_FilterStack != null)
            {
                m_FilterStack.hideFlags = HideFlags.HideAndDontSave;
                m_FilterStackView = new FilterStackView(new GUIContent("Brush Mask Filters"), new SerializedObject(m_FilterStack));
            }
        }

        public string brushName { get; }
        public FilterStack brushMaskFilterStack => m_FilterStack;
        public FilterStackView brushMaskFilterStackView => m_FilterStackView;
        public bool hasEnabledFilters => m_FilterStack != null && m_FilterStack.hasEnabledFilters;

        public bool hasBrushSize => m_SizeController != null;
        public bool hasBrushStrength => m_StrengthController != null;
        public bool hasBrushRotation => m_RotationController != null;
        public bool hasBrushSpacing => m_SpacingController != null;
        public bool hasBrushScatter => m_ScatterController != null;

        public float brushSize
        {
            get => m_SizeController != null ? m_SizeController.brushSize : 0f;
            set { if (m_SizeController != null) m_SizeController.brushSize = value; }
        }
        public float brushSizeMin
        {
            get => m_SizeController != null ? m_SizeController.brushSizeMin : 0f;
            set { if (m_SizeController != null) m_SizeController.brushSizeMin = value; }
        }
        public float brushSizeMax
        {
            get => m_SizeController != null ? m_SizeController.brushSizeMax : 0f;
            set { if (m_SizeController != null) m_SizeController.brushSizeMax = value; }
        }
        public float brushSizeJitter
        {
            get => m_SizeController != null ? m_SizeController.brushSizeJitter : 0f;
            set { if (m_SizeController != null) m_SizeController.brushSizeJitter = value; }
        }
        public float brushSizeVal => m_SizeController != null ? m_SizeController.brushSizeVal : 0f;

        public float brushStrength
        {
            get => m_StrengthController != null ? m_StrengthController.brushStrength : 0f;
            set { if (m_StrengthController != null) m_StrengthController.brushStrength = value; }
        }
        public float brushStrengthMin
        {
            get => m_StrengthController != null ? m_StrengthController.brushStrengthMin : 0f;
            set { if (m_StrengthController != null) m_StrengthController.brushStrengthMin = value; }
        }
        public float brushStrengthMax
        {
            get => m_StrengthController != null ? m_StrengthController.brushStrengthMax : 0f;
            set { if (m_StrengthController != null) m_StrengthController.brushStrengthMax = value; }
        }
        public float brushStrengthJitter
        {
            get => m_StrengthController != null ? m_StrengthController.brushStrengthJitter : 0f;
            set { if (m_StrengthController != null) m_StrengthController.brushStrengthJitter = value; }
        }
        public float brushStrengthVal => m_StrengthController != null ? m_StrengthController.brushStrengthVal : 0f;

        public float brushRotation
        {
            get => m_RotationController != null ? m_RotationController.brushRotation : 0f;
            set { if (m_RotationController != null) m_RotationController.brushRotation = value; }
        }
        public float brushRotationJitter
        {
            get => m_RotationController != null ? m_RotationController.brushRotationJitter : 0f;
            set { if (m_RotationController != null) m_RotationController.brushRotationJitter = value; }
        }
        public float brushRotationVal => m_RotationController != null ? m_RotationController.brushRotationVal : 0f;

        public float brushSpacing
        {
            get => m_SpacingController != null ? m_SpacingController.brushSpacing : 0f;
            set { if (m_SpacingController != null) m_SpacingController.brushSpacing = value; }
        }

        public float brushScatter
        {
            get => m_ScatterController != null ? m_ScatterController.brushScatter : 0f;
            set { if (m_ScatterController != null) m_ScatterController.brushScatter = value; }
        }

        public bool InvertStrength => ModifierActive(BrushModifierKey.BRUSH_MOD_INVERT);
        public virtual bool allowPaint => m_SpacingController == null || m_SpacingController.allowPaint;
        public bool isSmoothing => m_SmoothController != null && m_SmoothController.active;

        public bool isInUse
        {
            get
            {
                for (int i = 0; i < m_Controllers.Count; i++)
                {
                    if (m_Controllers[i].isInUse)
                        return true;
                }
                return false;
            }
        }

        public bool canUpdateTerrainUnderCursor => !m_TerrainLocked;
        public Terrain terrainUnderCursor { get; protected set; }
        public RaycastHit raycastHitUnderCursor { get; protected set; }
        public bool isRaycastHitUnderCursorValid => terrainUnderCursor != null;

        public virtual string validationMessage
        {
            get => m_ValidationMessage;
            set => m_ValidationMessage = value ?? string.Empty;
        }

        protected TController AddController<TController>(TController newController) where TController : IBrushController
        {
            if (newController != null && !m_Controllers.Contains(newController))
                m_Controllers.Add(newController);
            return newController;
        }

        protected TController AddSizeController<TController>(TController newController) where TController : IBrushSizeController
        {
            m_SizeController = newController;
            return AddController(newController);
        }

        protected TController AddStrengthController<TController>(TController newController) where TController : IBrushStrengthController
        {
            m_StrengthController = newController;
            return AddController(newController);
        }

        protected TController AddRotationController<TController>(TController newController) where TController : IBrushRotationController
        {
            m_RotationController = newController;
            return AddController(newController);
        }

        protected TController AddSpacingController<TController>(TController newController) where TController : IBrushSpacingController
        {
            m_SpacingController = newController;
            return AddController(newController);
        }

        protected TController AddScatterController<TController>(TController newController) where TController : IBrushScatterController
        {
            m_ScatterController = newController;
            return AddController(newController);
        }

        protected TController AddSmoothingController<TController>(TController newController) where TController : IBrushSmoothController
        {
            m_SmoothController = newController;
            return newController;
        }

        protected TController AddModifierKeyController<TController>(TController newController) where TController : IBrushModifierKeyController
        {
            m_ModifierKeyController = newController;
            return newController;
        }

        public static string getBrushInfoText()
        {
            brushInfoAccessed?.Invoke();
            return s_BrushInfoBuilder.ToString();
        }

        public virtual void AppendBrushInfo(Terrain terrain, IOnSceneGUI editContext, StringBuilder builder)
        {
            if (builder == null)
                return;
            for (int i = 0; i < m_Controllers.Count; i++)
                m_Controllers[i].AppendBrushInfo(terrain, editContext, builder);
        }

        public void ConsumeEvents(Terrain terrain, IOnSceneGUI editContext)
        {
            for (int i = 0; i < m_RegisteredEvents.Count; i++)
            {
                Event ev = m_RegisteredEvents[i];
                for (int c = 0; c < m_Controllers.Count; c++)
                    m_Controllers[c].OnSceneGUI(ev, editContext != null ? editContext.controlId : 0, terrain, editContext);
            }
            m_RegisteredEvents.Clear();
            if (m_RepaintRequested && editContext != null)
            {
                editContext.Repaint(RepaintFlags.Scene | RepaintFlags.UI);
                m_RepaintRequested = false;
            }
        }

        public void RegisterEvent(Event newEvent)
        {
            if (newEvent != null)
                m_RegisteredEvents.Add(newEvent);
        }

        public void RequestRepaint()
        {
            m_RepaintRequested = true;
        }

        public void LockTerrainUnderCursor(bool cursorVisible)
        {
            m_TerrainLocked = true;
        }

        public void UnlockTerrainUnderCursor()
        {
            m_TerrainLocked = false;
        }

        public bool ModifierActive(BrushModifierKey k)
        {
            return m_ModifierKeyController != null && m_ModifierKeyController.ModifierActive(k);
        }

        public virtual void OnEnterToolMode()
        {
            m_ModifierKeyController?.OnEnterToolMode();
            m_SmoothController?.OnEnterToolMode();
            for (int i = 0; i < m_Controllers.Count; i++)
                m_Controllers[i].OnEnterToolMode(m_ShortcutHandler);
        }

        public virtual void OnExitToolMode()
        {
            for (int i = 0; i < m_Controllers.Count; i++)
                m_Controllers[i].OnExitToolMode(m_ShortcutHandler);
            m_SmoothController?.OnExitToolMode();
            m_ModifierKeyController?.OnExitToolMode();
        }

        public virtual void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext, BrushGUIEditFlags brushFlags = BrushGUIEditFlags.SelectAndInspect)
        {
            OnInspectorGUI(terrain, editContext, false, brushFlags, BrushOverlaysGUIFlags.All);
        }

        public virtual void OnInspectorGUI(
            Terrain terrain,
            IOnInspectorGUI editContext,
            bool overlays,
            BrushGUIEditFlags brushFlags = BrushGUIEditFlags.SelectAndInspect,
            BrushOverlaysGUIFlags brushOverlaysFlags = BrushOverlaysGUIFlags.All)
        {
            editContext?.ShowBrushesGUI(5, brushFlags, 0);
            for (int i = 0; i < m_Controllers.Count; i++)
                m_Controllers[i].OnInspectorGUI(terrain, editContext);

            if ((brushOverlaysFlags & BrushOverlaysGUIFlags.Filter) != 0)
                m_FilterStackView?.OnGUI();
        }

        public virtual void OnPaint(Terrain terrain, IOnPaint editContext)
        {
            for (int i = 0; i < m_Controllers.Count; i++)
                m_Controllers[i].OnPaint(terrain, editContext);
        }

        public virtual void OnSceneGUI2D(Terrain terrain, IOnSceneGUI editContext)
        {
            if (editContext != null && editContext.sceneView != null)
                m_FilterStackView?.OnSceneGUI(editContext.sceneView);
        }

        public virtual void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext)
        {
            if (!m_TerrainLocked && editContext != null && editContext.hitValidTerrain)
            {
                terrainUnderCursor = terrain;
                raycastHitUnderCursor = editContext.raycastHit;
            }
            ConsumeEvents(terrain, editContext);
        }

        public bool ScatterBrushStamp(ref Terrain terrain, ref Vector2 uv)
        {
            if (m_ScatterController == null)
                return true;
            uv = m_ScatterController.ScatterBrushStamp(uv, brushSize);
            return true;
        }

        public void GenerateBrushMask(IBrushRenderUnderCursor brushRender, RenderTexture destinationRenderTexture)
        {
            Vector3 pos = raycastHitUnderCursor.point;
            GenerateBrushMask(terrainUnderCursor, brushRender, destinationRenderTexture, pos, brushSize, brushRotation);
        }

        public void GenerateBrushMask(RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            GenerateBrushMask(terrainUnderCursor, sourceRenderTexture, destinationRenderTexture, raycastHitUnderCursor.point, brushSize, brushRotation);
        }

        public void GenerateBrushMask(Terrain terrain, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            GenerateBrushMask(terrain, sourceRenderTexture, destinationRenderTexture, raycastHitUnderCursor.point, brushSize, brushRotation);
        }

        private void PopulateSplatmapsIfNeeded(
            FilterContext fc,
            Terrain terrain,
            IBrushRenderUnderCursor brushRender,
            bool hasBrushXform,
            BrushTransform xform,
            ref List<PaintContext> splatContexts)
        {
            if (terrain == null || terrain.terrainData == null || m_FilterStack == null || m_FilterStack.filters == null)
                return;

            TerrainLayer[] layers = terrain.terrainData.terrainLayers;
            Texture2D[] alphas = terrain.terrainData.alphamapTextures;

            for (int i = 0; i < m_FilterStack.filters.Count; i++)
            {
                if (!(m_FilterStack.filters[i] is LayerFilter lf) || !lf.enabled)
                    continue;

                string kw = string.IsNullOrEmpty(lf.splatmapKeyword) ? FilterContext.Keywords.Splatmap : lf.splatmapKeyword;
                string layerKey = $"{kw}_Layer{lf.layerIndex}";
                if (fc.rtHandleCollection.ContainsRTHandle(layerKey))
                    continue;

                int sHash = Shader.PropertyToID(layerKey);
                Texture sourceSplat = null;
                bool isSingleChannel = false;

                if (brushRender != null && hasBrushXform && layers != null && lf.layerIndex >= 0 && lf.layerIndex < layers.Length && layers[lf.layerIndex] != null)
                {
                    PaintContext sc = brushRender.AcquireTexture(false, xform.GetBrushXYBounds(), layers[lf.layerIndex], 0);
                    if (sc != null)
                    {
                        if (splatContexts == null)
                            splatContexts = new List<PaintContext>(2);
                        splatContexts.Add(sc);
                        sourceSplat = sc.sourceRenderTexture;
                        isSingleChannel = true;
                    }
                }

                if (sourceSplat == null && alphas != null)
                {
                    int alphaIdx = Mathf.Max(lf.layerIndex, 0) / 4;
                    if (alphaIdx < alphas.Length)
                        sourceSplat = alphas[alphaIdx];
                }

                if (sourceSplat != null)
                {
                    fc.rtHandleCollection.AddRTHandle(sHash, layerKey, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm);
                    RTHandle splatHandle = RTUtils.GetTempHandle(
                        sourceSplat.width,
                        sourceSplat.height,
                        0,
                        UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm).WithName(layerKey);
                    fc.rtHandleCollection[sHash] = splatHandle;
                    fc.intProperties[layerKey + "_SingleChannel"] = isSingleChannel ? 1 : 0;
                    Graphics.Blit(sourceSplat, splatHandle.RT);
                }
            }
        }

        public void GenerateBrushMask(
            Terrain terrain,
            IBrushRenderUnderCursor brushRender,
            RenderTexture destinationRenderTexture,
            Vector3 position,
            float scale,
            float rotation)
        {
            if (destinationRenderTexture == null)
                return;

            if (!hasEnabledFilters)
            {
                Graphics.Blit(Texture2D.whiteTexture, destinationRenderTexture);
                return;
            }

            PaintContext heightCtx = null;
            List<PaintContext> splatContexts = null;
            using (var fc = new FilterContext(FilterUtility.defaultFormat, position, scale, rotation))
            {
                try
                {
                    if (terrain != null && terrain.terrainData != null)
                    {
                        Vector3 size = terrain.terrainData.size;
                        fc.vectorProperties[FilterContext.Keywords.TerrainScale] = new Vector4(size.x, size.y, size.z, 1f);
                        fc.diffuseTextures = terrain.terrainData.terrainLayers;
                    }

                    BrushTransform xform = default;
                    bool hasBrushXform = brushRender != null && brushRender.CalculateBrushTransform(out xform);
                    if (hasBrushXform)
                    {
                        heightCtx = brushRender.AcquireHeightmap(false, xform.GetBrushXYBounds(), 1);
                        if (heightCtx != null && heightCtx.sourceRenderTexture != null)
                        {
                            int hHash = Shader.PropertyToID(FilterContext.Keywords.Heightmap);
                            fc.rtHandleCollection.AddRTHandle(hHash, FilterContext.Keywords.Heightmap, HeightmapUnpack.unpackedFormat);
                            RTHandle unpackedHeight = RTUtils.GetTempHandle(
                                heightCtx.sourceRenderTexture.width,
                                heightCtx.sourceRenderTexture.height,
                                0,
                                HeightmapUnpack.unpackedFormat).WithName("UnpackedFilterHeightmap");
                            fc.rtHandleCollection[hHash] = unpackedHeight;
                            HeightmapUnpack.Blit(heightCtx.sourceRenderTexture, unpackedHeight.RT);
                        }
                    }

                    PopulateSplatmapsIfNeeded(fc, terrain, brushRender, hasBrushXform, hasBrushXform ? xform : default, ref splatContexts);

                    m_FilterStack.Eval(fc, null, destinationRenderTexture);
                }
                finally
                {
                    if (splatContexts != null && brushRender != null)
                    {
                        for (int i = 0; i < splatContexts.Count; i++)
                            brushRender.Release(splatContexts[i]);
                    }
                    if (heightCtx != null && brushRender != null)
                        brushRender.Release(heightCtx);
                }
            }
        }

        public void GenerateBrushMask(
            Terrain terrain,
            RenderTexture sourceRenderTexture,
            RenderTexture destinationRenderTexture,
            Vector3 position,
            float scale,
            float rotation)
        {
            if (destinationRenderTexture == null)
                return;

            if (!hasEnabledFilters)
            {
                Graphics.Blit(sourceRenderTexture != null ? (Texture)sourceRenderTexture : Texture2D.whiteTexture, destinationRenderTexture);
                return;
            }

            List<PaintContext> splatContexts = null;
            using (var fc = new FilterContext(FilterUtility.defaultFormat, position, scale, rotation))
            {
                if (terrain != null && terrain.terrainData != null)
                {
                    Vector3 size = terrain.terrainData.size;
                    fc.vectorProperties[FilterContext.Keywords.TerrainScale] = new Vector4(size.x, size.y, size.z, 1f);
                    fc.diffuseTextures = terrain.terrainData.terrainLayers;
                }

                if (sourceRenderTexture != null)
                {
                    int hHash = Shader.PropertyToID(FilterContext.Keywords.Heightmap);
                    fc.rtHandleCollection.AddRTHandle(hHash, FilterContext.Keywords.Heightmap, HeightmapUnpack.unpackedFormat);
                    RTHandle unpacked = RTUtils.GetTempHandle(
                        sourceRenderTexture.width,
                        sourceRenderTexture.height,
                        0,
                        HeightmapUnpack.unpackedFormat).WithName("UnpackedSourceHeightmap");
                    fc.rtHandleCollection[hHash] = unpacked;
                    HeightmapUnpack.Blit(sourceRenderTexture, unpacked.RT);
                }

                PopulateSplatmapsIfNeeded(fc, terrain, null, false, default, ref splatContexts);

                m_FilterStack.Eval(fc, sourceRenderTexture, destinationRenderTexture);
            }
        }
    }
}
