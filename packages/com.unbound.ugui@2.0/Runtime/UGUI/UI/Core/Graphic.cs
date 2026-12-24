// Clean-room Unbound UGUI Graphic (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI.CoroutineTween;

namespace UnityEngine.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [ExecuteAlways]
    public abstract partial class Graphic : UIBehaviour, ICanvasElement
    {
        protected static Material s_DefaultUI = null;
        protected static Texture2D s_WhiteTexture = null;

        [FormerlySerializedAs("m_Mat")]
        [SerializeField]
        protected Material m_Material;

        [SerializeField]
        private Color m_Color = Color.white;

        [NonSerialized] protected bool m_SkipLayoutUpdate;
        [NonSerialized] protected bool m_SkipMaterialUpdate;

        [SerializeField]
        private bool m_RaycastTarget = true;

        private bool m_RaycastTargetCache = true;

        [SerializeField]
        private Vector4 m_RaycastPadding;

        [NonSerialized] private RectTransform m_RectTransform;
        [NonSerialized] private CanvasRenderer m_CanvasRenderer;
        [NonSerialized] private Canvas m_Canvas;

        [NonSerialized] private bool m_VertsDirty;
        [NonSerialized] private bool m_MaterialDirty;

        [NonSerialized] protected UnityAction m_OnDirtyLayoutCallback;
        [NonSerialized] protected UnityAction m_OnDirtyVertsCallback;
        [NonSerialized] protected UnityAction m_OnDirtyMaterialCallback;

        [NonSerialized] protected static Mesh s_Mesh;
        [NonSerialized] private static readonly VertexHelper s_VertexHelper = new VertexHelper();

        [NonSerialized] protected Mesh m_CachedMesh;
        [NonSerialized] protected Vector2[] m_CachedUvs;

        [NonSerialized] private readonly TweenRunner<ColorTween> m_ColorTweenRunner;
        private bool m_UseLegacyMeshGeneration = true;

        protected Graphic()
        {
            if (m_ColorTweenRunner == null)
                m_ColorTweenRunner = new TweenRunner<ColorTween>();
            m_ColorTweenRunner.Init(this);
            useLegacyMeshGeneration = true;
        }

        public static Material defaultGraphicMaterial
        {
            get
            {
                if (s_DefaultUI == null)
                    s_DefaultUI = Canvas.GetDefaultCanvasMaterial();
                return s_DefaultUI;
            }
        }

        public virtual Color color
        {
            get => m_Color;
            set
            {
                if (SetPropertyUtility.SetColor(ref m_Color, value))
                    SetVerticesDirty();
            }
        }

        internal virtual bool RegisterWithGraphicRegistry => true;

        public virtual bool raycastTarget
        {
            get => m_RaycastTarget;
            set
            {
                if (value != m_RaycastTarget)
                {
                    if (m_RaycastTarget)
                        GraphicRegistry.UnregisterRaycastGraphicForCanvas(canvas, this);
                    m_RaycastTarget = value;
                    if (m_RaycastTarget && isActiveAndEnabled && RegisterWithGraphicRegistry)
                        GraphicRegistry.RegisterRaycastGraphicForCanvas(canvas, this);
                }
                m_RaycastTargetCache = value;
            }
        }

        public Vector4 raycastPadding
        {
            get => m_RaycastPadding;
            set => m_RaycastPadding = value;
        }

        protected bool useLegacyMeshGeneration
        {
            get => m_UseLegacyMeshGeneration;
            set => m_UseLegacyMeshGeneration = value;
        }

        public virtual void SetAllDirty()
        {
            if (m_SkipLayoutUpdate) m_SkipLayoutUpdate = false;
            else SetLayoutDirty();

            if (m_SkipMaterialUpdate) m_SkipMaterialUpdate = false;
            else SetMaterialDirty();

            SetVerticesDirty();
            SetRaycastDirty();
        }

        public virtual void SetLayoutDirty()
        {
            if (!IsActive()) return;
            LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
            m_OnDirtyLayoutCallback?.Invoke();
        }

        public virtual void SetVerticesDirty()
        {
            if (!IsActive()) return;
            m_VertsDirty = true;
            CanvasUpdateRegistry.RegisterCanvasElementForGraphicRebuild(this);
            m_OnDirtyVertsCallback?.Invoke();
        }

        public virtual void SetMaterialDirty()
        {
            if (!IsActive()) return;
            m_MaterialDirty = true;
            CanvasUpdateRegistry.RegisterCanvasElementForGraphicRebuild(this);
            m_OnDirtyMaterialCallback?.Invoke();
        }

        public void SetRaycastDirty()
        {
            if (m_RaycastTargetCache != m_RaycastTarget)
            {
                if (m_RaycastTarget && isActiveAndEnabled && RegisterWithGraphicRegistry)
                    GraphicRegistry.RegisterRaycastGraphicForCanvas(canvas, this);
                else if (!m_RaycastTarget)
                    GraphicRegistry.UnregisterRaycastGraphicForCanvas(canvas, this);
            }
            m_RaycastTargetCache = m_RaycastTarget;
        }

        protected override void OnRectTransformDimensionsChange()
        {
            if (gameObject.activeInHierarchy)
            {
                if (CanvasUpdateRegistry.IsRebuildingLayout())
                    SetVerticesDirty();
                else
                {
                    SetVerticesDirty();
                    SetLayoutDirty();
                }
            }
        }

        protected override void OnBeforeTransformParentChanged()
        {
            GraphicRegistry.UnregisterGraphicForCanvas(canvas, this);
            LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            m_Canvas = null;
            if (!IsActive()) return;
            CacheCanvas();
            if (RegisterWithGraphicRegistry)
                GraphicRegistry.RegisterGraphicForCanvas(canvas, this);
            SetAllDirty();
        }

        public int depth => canvasRenderer != null ? canvasRenderer.absoluteDepth : 0;

        public RectTransform rectTransform
        {
            get
            {
                if (ReferenceEquals(m_RectTransform, null))
                    m_RectTransform = GetComponent<RectTransform>();
                return m_RectTransform;
            }
        }

        public Canvas canvas
        {
            get
            {
                if (m_Canvas == null)
                    CacheCanvas();
                return m_Canvas;
            }
        }

        private void CacheCanvas()
        {
            var list = UguiListPool<Canvas>.Get();
            gameObject.GetComponentsInParent(false, list);
            if (list.Count > 0)
            {
                for (int i = 0; i < list.Count; ++i)
                {
                    if (list[i].isActiveAndEnabled)
                    {
                        m_Canvas = list[i];
                        break;
                    }
                }
            }
            else
            {
                m_Canvas = null;
            }
            UguiListPool<Canvas>.Release(list);
        }

        public CanvasRenderer canvasRenderer
        {
            get
            {
                if (m_CanvasRenderer == null)
                    TryGetComponent(out m_CanvasRenderer);
                return m_CanvasRenderer;
            }
        }

        public virtual Material defaultMaterial => defaultGraphicMaterial;

        public virtual Material material
        {
            get => m_Material != null ? m_Material : defaultMaterial;
            set
            {
                if (m_Material == value) return;
                m_Material = value;
                SetMaterialDirty();
            }
        }

        public virtual Material materialForRendering
        {
            get
            {
                var components = UguiListPool<Component>.Get();
                GetComponents(typeof(IMaterialModifier), components);
                var currentMat = material;
                for (int i = 0; i < components.Count; i++)
                {
                    if (components[i] is IMaterialModifier mod)
                        currentMat = mod.GetModifiedMaterial(currentMat);
                }
                UguiListPool<Component>.Release(components);
                return currentMat;
            }
        }

        public virtual Texture mainTexture => s_WhiteTexture;

        protected override void OnEnable()
        {
            base.OnEnable();
            CacheCanvas();
            if (RegisterWithGraphicRegistry)
                GraphicRegistry.RegisterGraphicForCanvas(canvas, this);
            if (s_WhiteTexture == null)
                s_WhiteTexture = Texture2D.whiteTexture;
            SetAllDirty();
        }

        protected override void OnDisable()
        {
            GraphicRegistry.UnregisterGraphicForCanvas(canvas, this);
            CanvasUpdateRegistry.UnRegisterCanvasElementForRebuild(this);
            if (canvasRenderer != null)
                canvasRenderer.Clear();
            LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            if (m_CachedMesh != null)
                Misc.Destroy(m_CachedMesh);
            m_CachedMesh = null;
            base.OnDestroy();
        }

        protected override void OnCanvasHierarchyChanged()
        {
            Canvas currentCanvas = m_Canvas;
            m_Canvas = null;
            if (!IsActive())
            {
                GraphicRegistry.UnregisterGraphicForCanvas(currentCanvas, this);
                return;
            }
            CacheCanvas();
            if (currentCanvas != m_Canvas)
            {
                GraphicRegistry.UnregisterGraphicForCanvas(currentCanvas, this);
                if (IsActive() && RegisterWithGraphicRegistry)
                    GraphicRegistry.RegisterGraphicForCanvas(canvas, this);
            }
        }

        public virtual void OnCullingChanged()
        {
            if (canvasRenderer != null && !canvasRenderer.cull && (m_VertsDirty || m_MaterialDirty))
                CanvasUpdateRegistry.RegisterCanvasElementForGraphicRebuild(this);
        }

        public virtual void Rebuild(CanvasUpdate update)
        {
            if (canvasRenderer == null || canvasRenderer.cull)
                return;

            if (update == CanvasUpdate.PreRender)
            {
                if (m_VertsDirty)
                {
                    UpdateGeometry();
                    m_VertsDirty = false;
                }
                if (m_MaterialDirty)
                {
                    UpdateMaterial();
                    m_MaterialDirty = false;
                }
            }
        }

        public virtual void LayoutComplete() { }
        public virtual void GraphicUpdateComplete() { }

        protected virtual void UpdateMaterial()
        {
            if (!IsActive() || canvasRenderer == null)
                return;
            canvasRenderer.materialCount = 1;
            canvasRenderer.SetMaterial(materialForRendering, 0);
            canvasRenderer.SetTexture(mainTexture);
        }

        protected virtual void UpdateGeometry()
        {
            DoMeshGeneration();
        }

        private void DoMeshGeneration()
        {
            if (canvasRenderer == null)
                return;
            if (rectTransform != null && rectTransform.rect.width >= 0 && rectTransform.rect.height >= 0)
                OnPopulateMesh(s_VertexHelper);
            else
                s_VertexHelper.Clear();

            var components = UguiListPool<Component>.Get();
            GetComponents(typeof(IMeshModifier), components);
            for (int i = 0; i < components.Count; i++)
            {
                if (components[i] is IMeshModifier mod)
                    mod.ModifyMesh(s_VertexHelper);
            }
            UguiListPool<Component>.Release(components);

            s_VertexHelper.FillMesh(workerMesh);
            canvasRenderer.SetMesh(workerMesh);
        }

        protected static Mesh workerMesh
        {
            get
            {
                if (s_Mesh == null)
                {
                    s_Mesh = new Mesh();
                    s_Mesh.name = "Shared UI Mesh";
                    s_Mesh.hideFlags = HideFlags.HideAndDontSave;
                }
                return s_Mesh;
            }
        }

        [Obsolete("Use OnPopulateMesh instead.", true)]
        protected virtual void OnFillVBO(List<UIVertex> vbo) { }

        [Obsolete("Use OnPopulateMesh(VertexHelper vh) instead.", false)]
        protected virtual void OnPopulateMesh(Mesh m)
        {
            OnPopulateMesh(s_VertexHelper);
            s_VertexHelper.FillMesh(m);
        }

        protected virtual void OnPopulateMesh(VertexHelper vh)
        {
            var r = GetPixelAdjustedRect();
            var v = new Vector4(r.x, r.y, r.x + r.width, r.y + r.height);
            Color32 color32 = color;
            vh.Clear();
            vh.AddVert(new Vector3(v.x, v.y), color32, new Vector2(0f, 0f));
            vh.AddVert(new Vector3(v.x, v.w), color32, new Vector2(0f, 1f));
            vh.AddVert(new Vector3(v.z, v.w), color32, new Vector2(1f, 1f));
            vh.AddVert(new Vector3(v.z, v.y), color32, new Vector2(1f, 0f));
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

        protected override void OnDidApplyAnimationProperties()
        {
            SetAllDirty();
        }

        public virtual void SetNativeSize() { }

        public virtual bool Raycast(Vector2 sp, Camera eventCamera)
        {
            return Raycast(sp, eventCamera, false);
        }

        protected bool Raycast(Vector2 sp, Camera eventCamera, bool ignoreMasks)
        {
            if (!isActiveAndEnabled)
                return false;

            var t = transform;
            var components = UguiListPool<Component>.Get();
            bool ignoreParentGroups = false;
            bool continueTraversal = true;

            while (t != null)
            {
                t.GetComponents(components);
                for (int i = 0; i < components.Count; i++)
                {
                    var canvasComp = components[i] as Canvas;
                    if (canvasComp != null && canvasComp.overrideSorting)
                        continueTraversal = false;

                    var filter = components[i] as ICanvasRaycastFilter;
                    if (filter == null)
                        continue;

                    bool raycastValid = true;
                    var group = components[i] as CanvasGroup;
                    if (group != null)
                    {
                        if (ignoreParentGroups)
                            continue;
                        if (group.ignoreParentGroups)
                            ignoreParentGroups = true;
                        raycastValid = group.blocksRaycasts;
                    }
                    else if (ignoreMasks && (components[i] is Mask || components[i] is RectMask2D))
                    {
                        continue;
                    }
                    else
                    {
                        raycastValid = filter.IsRaycastLocationValid(sp, eventCamera);
                    }

                    if (!raycastValid)
                    {
                        UguiListPool<Component>.Release(components);
                        return false;
                    }
                }
                t = continueTraversal ? t.parent : null;
            }

            UguiListPool<Component>.Release(components);
            return true;
        }

        public Vector2 PixelAdjustPoint(Vector2 point)
        {
            if (canvas == null || canvas.renderMode == RenderMode.WorldSpace || canvas.scaleFactor == 0.0f || !canvas.pixelPerfect)
                return point;
            return RectTransformUtility.PixelAdjustPoint(point, transform, canvas);
        }

        public Rect GetPixelAdjustedRect()
        {
            if (canvas == null || canvas.renderMode == RenderMode.WorldSpace || canvas.scaleFactor == 0.0f || !canvas.pixelPerfect)
                return rectTransform.rect;
            return RectTransformUtility.PixelAdjustRect(rectTransform, canvas);
        }

        public virtual void CrossFadeColor(Color targetColor, float duration, bool ignoreTimeScale, bool useAlpha)
        {
            CrossFadeColor(targetColor, duration, ignoreTimeScale, useAlpha, true);
        }

        public virtual void CrossFadeColor(Color targetColor, float duration, bool ignoreTimeScale, bool useAlpha, bool useRGB)
        {
            if (canvasRenderer == null || (!useRGB && !useAlpha))
                return;

            Color currentColor = canvasRenderer.GetColor();
            if (currentColor.Equals(targetColor))
            {
                m_ColorTweenRunner.StopTween();
                return;
            }

            ColorTween.ColorTweenMode mode = (useRGB && useAlpha) ? ColorTween.ColorTweenMode.All :
                                             (useRGB ? ColorTween.ColorTweenMode.RGB : ColorTween.ColorTweenMode.Alpha);

            if (duration <= 0f || !gameObject.activeInHierarchy)
            {
                m_ColorTweenRunner.StopTween();
                if (mode == ColorTween.ColorTweenMode.Alpha)
                {
                    currentColor.a = targetColor.a;
                    canvasRenderer.SetColor(currentColor);
                }
                else if (mode == ColorTween.ColorTweenMode.RGB)
                {
                    targetColor.a = currentColor.a;
                    canvasRenderer.SetColor(targetColor);
                }
                else
                {
                    canvasRenderer.SetColor(targetColor);
                }
                return;
            }

            var colorTween = new ColorTween
            {
                duration = duration,
                startColor = canvasRenderer.GetColor(),
                targetColor = targetColor,
                tweenMode = mode,
                ignoreTimeScale = ignoreTimeScale
            };
            colorTween.AddOnChangedCallback(canvasRenderer.SetColor);
            m_ColorTweenRunner.StartTween(colorTween);
        }

        public virtual void CrossFadeAlpha(float alpha, float duration, bool ignoreTimeScale)
        {
            CrossFadeColor(new Color(1f, 1f, 1f, alpha), duration, ignoreTimeScale, true, false);
        }

        public void RegisterDirtyLayoutCallback(UnityAction action) => m_OnDirtyLayoutCallback += action;
        public void UnregisterDirtyLayoutCallback(UnityAction action) => m_OnDirtyLayoutCallback -= action;
        public void RegisterDirtyVerticesCallback(UnityAction action) => m_OnDirtyVertsCallback += action;
        public void UnregisterDirtyVerticesCallback(UnityAction action) => m_OnDirtyVertsCallback -= action;
        public void RegisterDirtyMaterialCallback(UnityAction action) => m_OnDirtyMaterialCallback += action;
        public void UnregisterDirtyMaterialCallback(UnityAction action) => m_OnDirtyMaterialCallback -= action;

        public virtual void OnRebuildRequested()
        {
            SetAllDirty();
        }

        protected override void Reset()
        {
            SetAllDirty();
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            SetAllDirty();
        }
    }
}
