// Clean-room Unbound UGUI Mask (MIT License)
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

namespace UnityEngine.UI
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public partial class Mask : UIBehaviour, ICanvasRaycastFilter, IMaterialModifier
    {
        [NonSerialized] private RectTransform m_RectTransform;
        [SerializeField] private bool m_ShowMaskGraphic = true;
        [NonSerialized] private Graphic m_Graphic;
        [NonSerialized] private Material m_MaskMaterial;
        [NonSerialized] private Material m_UnmaskMaterial;

        protected Mask() { }

        public RectTransform rectTransform => m_RectTransform ?? (m_RectTransform = GetComponent<RectTransform>());

        public bool showMaskGraphic
        {
            get => m_ShowMaskGraphic;
            set
            {
                if (m_ShowMaskGraphic == value) return;
                m_ShowMaskGraphic = value;
                if (graphic != null)
                    graphic.SetMaterialDirty();
            }
        }

        public Graphic graphic => m_Graphic ?? (m_Graphic = GetComponent<Graphic>());

        public virtual bool MaskEnabled() => IsActive() && graphic != null;

        [Obsolete("Not used anymore.")]
        public virtual void OnSiblingGraphicEnabledDisabled() { }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (graphic != null)
            {
                var cr = graphic.canvasRenderer;
                if (cr != null)
                    cr.hasPopInstruction = true;
                graphic.SetMaterialDirty();
                if (graphic is MaskableGraphic mg)
                    mg.isMaskingGraphic = true;
            }
            MaskUtilities.NotifyStencilStateChanged(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (graphic != null)
            {
                graphic.SetMaterialDirty();
                var cr = graphic.canvasRenderer;
                if (cr != null)
                {
                    cr.hasPopInstruction = false;
                    cr.popMaterialCount = 0;
                }
                if (graphic is MaskableGraphic mg)
                    mg.isMaskingGraphic = false;
            }
            StencilMaterial.Remove(m_MaskMaterial);
            m_MaskMaterial = null;
            StencilMaterial.Remove(m_UnmaskMaterial);
            m_UnmaskMaterial = null;
            MaskUtilities.NotifyStencilStateChanged(this);
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            if (!IsActive()) return;
            if (graphic != null)
                graphic.SetMaterialDirty();
            MaskUtilities.NotifyStencilStateChanged(this);
        }

        public virtual bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
        {
            if (!isActiveAndEnabled) return true;
            return RectTransformUtility.RectangleContainsScreenPoint(rectTransform, sp, eventCamera);
        }

        public virtual Material GetModifiedMaterial(Material baseMaterial)
        {
            if (!MaskEnabled())
                return baseMaterial;

            var rootSortCanvas = MaskUtilities.FindRootSortOverrideCanvas(transform);
            var stencilDepth = MaskUtilities.GetStencilDepth(transform, rootSortCanvas);
            if (stencilDepth >= 8)
            {
                Debug.LogWarning("Attempting to use a stencil mask with depth > 8", gameObject);
                return baseMaterial;
            }

            int desiredStencilBit = 1 << stencilDepth;

            if (desiredStencilBit == 1)
            {
                var maskMaterial = StencilMaterial.Add(baseMaterial, 1, StencilOp.Replace, CompareFunction.Always, m_ShowMaskGraphic ? ColorWriteMask.All : 0);
                StencilMaterial.Remove(m_MaskMaterial);
                m_MaskMaterial = maskMaterial;

                var unmaskMaterial = StencilMaterial.Add(baseMaterial, 1, StencilOp.Zero, CompareFunction.Always, 0);
                StencilMaterial.Remove(m_UnmaskMaterial);
                m_UnmaskMaterial = unmaskMaterial;
                var cr1 = graphic != null ? graphic.canvasRenderer : null;
                if (cr1 != null)
                {
                    cr1.popMaterialCount = 1;
                    cr1.SetPopMaterial(m_UnmaskMaterial, 0);
                }
                return m_MaskMaterial;
            }

            var maskMaterial2 = StencilMaterial.Add(baseMaterial, desiredStencilBit | (desiredStencilBit - 1), StencilOp.Replace, CompareFunction.Equal, m_ShowMaskGraphic ? ColorWriteMask.All : 0, desiredStencilBit - 1, desiredStencilBit | (desiredStencilBit - 1));
            StencilMaterial.Remove(m_MaskMaterial);
            m_MaskMaterial = maskMaterial2;

            var cr2 = graphic != null ? graphic.canvasRenderer : null;
            if (cr2 != null)
                cr2.hasPopInstruction = true;
            var unmaskMaterial2 = StencilMaterial.Add(baseMaterial, desiredStencilBit - 1, StencilOp.Replace, CompareFunction.Equal, 0, desiredStencilBit - 1, desiredStencilBit | (desiredStencilBit - 1));
            StencilMaterial.Remove(m_UnmaskMaterial);
            m_UnmaskMaterial = unmaskMaterial2;
            if (cr2 != null)
            {
                cr2.popMaterialCount = 1;
                cr2.SetPopMaterial(m_UnmaskMaterial, 0);
            }

            return m_MaskMaterial;
        }
    }
}
