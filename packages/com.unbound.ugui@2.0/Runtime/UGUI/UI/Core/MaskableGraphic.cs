// Clean-room Unbound UGUI MaskableGraphic (MIT License)
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace UnityEngine.UI
{
    public abstract partial class MaskableGraphic : Graphic, IClippable, IMaskable, IMaterialModifier
    {
        [Serializable]
        public partial class CullStateChangedEvent : UnityEvent<bool> { }

        [NonSerialized] protected bool m_ShouldRecalculateStencil = true;
        [NonSerialized] protected Material m_MaskMaterial;
        [NonSerialized] private RectMask2D m_ParentMask;

        [SerializeField] private bool m_Maskable = true;
        private bool m_IsMaskingGraphic = false;

        [NonSerialized] protected bool m_IncludeForMasking = false;

        [SerializeField]
        private CullStateChangedEvent m_OnCullStateChanged = new CullStateChangedEvent();

        [NonSerialized] protected bool m_ShouldRecalculate = true;
        [NonSerialized] protected int m_StencilValue;

        private readonly Vector3[] m_Corners = new Vector3[4];

        public CullStateChangedEvent onCullStateChanged
        {
            get => m_OnCullStateChanged;
            set => m_OnCullStateChanged = value;
        }

        public bool maskable
        {
            get => m_Maskable;
            set
            {
                if (value == m_Maskable)
                    return;
                m_Maskable = value;
                m_ShouldRecalculateStencil = true;
                SetMaterialDirty();
            }
        }

        public bool isMaskingGraphic
        {
            get => m_IsMaskingGraphic;
            set
            {
                if (value == m_IsMaskingGraphic)
                    return;
                m_IsMaskingGraphic = value;
            }
        }

        public virtual Material GetModifiedMaterial(Material baseMaterial)
        {
            var toUse = baseMaterial;

            if (m_ShouldRecalculateStencil)
            {
                if (maskable)
                {
                    var rootCanvas = MaskUtilities.FindRootSortOverrideCanvas(transform);
                    m_StencilValue = MaskUtilities.GetStencilDepth(transform, rootCanvas);
                }
                else
                {
                    m_StencilValue = 0;
                }
                m_ShouldRecalculateStencil = false;
            }

            if (m_StencilValue > 0 && !isMaskingGraphic)
            {
                var maskMat = StencilMaterial.Add(toUse, (1 << m_StencilValue) - 1, StencilOp.Keep, CompareFunction.Equal, ColorWriteMask.All, (1 << m_StencilValue) - 1, 0);
                StencilMaterial.Remove(m_MaskMaterial);
                m_MaskMaterial = maskMat;
                toUse = m_MaskMaterial;
            }
            return toUse;
        }

        public virtual void Cull(Rect clipRect, bool validRect)
        {
            var cull = !validRect || !clipRect.Overlaps(rootCanvasRect, true);
            UpdateCull(cull);
        }

        private void UpdateCull(bool cull)
        {
            if (canvasRenderer == null) return;
            var cullChanged = canvasRenderer.cull != cull;
            canvasRenderer.cull = cull;

            if (cullChanged)
            {
                m_OnCullStateChanged?.Invoke(cull);
                OnCullingChanged();
            }
        }

        public virtual void SetClipRect(Rect clipRect, bool validRect)
        {
            if (canvasRenderer == null) return;
            if (validRect)
                canvasRenderer.EnableRectClipping(clipRect);
            else
                canvasRenderer.DisableRectClipping();
        }

        public virtual void SetClipSoftness(Vector2 clipSoftness)
        {
            if (canvasRenderer != null)
                canvasRenderer.clippingSoftness = clipSoftness;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            m_ShouldRecalculateStencil = true;
            UpdateClipParent();
            SetMaterialDirty();

            if (isMaskingGraphic)
                MaskUtilities.NotifyStencilStateChanged(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            m_ShouldRecalculateStencil = true;
            SetMaterialDirty();
            UpdateClipParent();
            StencilMaterial.Remove(m_MaskMaterial);
            m_MaskMaterial = null;

            if (isMaskingGraphic)
                MaskUtilities.NotifyStencilStateChanged(this);
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            if (!isActiveAndEnabled) return;
            m_ShouldRecalculateStencil = true;
            UpdateClipParent();
            SetMaterialDirty();
        }

        [Obsolete("Not used anymore.", true)]
        public virtual void ParentMaskStateChanged() { }

        protected override void OnCanvasHierarchyChanged()
        {
            base.OnCanvasHierarchyChanged();
            if (!isActiveAndEnabled) return;
            m_ShouldRecalculateStencil = true;
            UpdateClipParent();
            SetMaterialDirty();
        }

        private Rect rootCanvasRect
        {
            get
            {
                rectTransform.GetWorldCorners(m_Corners);
                if (canvas != null)
                {
                    Matrix4x4 mat = canvas.rootCanvas.transform.worldToLocalMatrix;
                    for (int i = 0; i < 4; ++i)
                        m_Corners[i] = mat.MultiplyPoint(m_Corners[i]);
                }
                Vector2 min = m_Corners[0];
                Vector2 max = m_Corners[0];
                for (int i = 1; i < 4; ++i)
                {
                    if (m_Corners[i].x < min.x) min.x = m_Corners[i].x;
                    if (m_Corners[i].y < min.y) min.y = m_Corners[i].y;
                    if (m_Corners[i].x > max.x) max.x = m_Corners[i].x;
                    if (m_Corners[i].y > max.y) max.y = m_Corners[i].y;
                }
                return new Rect(min.x, min.y, max.x - min.x, max.y - min.y);
            }
        }

        private void UpdateClipParent()
        {
            var newParent = (maskable && IsActive()) ? MaskUtilities.GetRectMaskForClippable(this) : null;
            if (m_ParentMask != null && (newParent != m_ParentMask || !newParent.IsActive()))
            {
                m_ParentMask.RemoveClippable(this);
                UpdateCull(false);
            }

            if (newParent != null && newParent.IsActive())
                newParent.AddClippable(this);

            m_ParentMask = newParent;
        }

        public virtual void RecalculateClipping()
        {
            UpdateClipParent();
        }

        public virtual void RecalculateMasking()
        {
            StencilMaterial.Remove(m_MaskMaterial);
            m_MaskMaterial = null;
            m_ShouldRecalculateStencil = true;
            SetMaterialDirty();
        }

        public override bool Raycast(Vector2 sp, Camera eventCamera)
        {
            return base.Raycast(sp, eventCamera, !m_Maskable);
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            m_ShouldRecalculateStencil = true;
            UpdateClipParent();
            SetMaterialDirty();
        }
    }
}
