// Clean-room Unbound UGUI LayoutElement (MIT License)
using UnityEngine;
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
    [RequireComponent(typeof(RectTransform))]
    [ExecuteAlways]
    public partial class LayoutElement : UIBehaviour, ILayoutElement, ILayoutIgnorer
    {
        [SerializeField] private bool m_IgnoreLayout = false;
        [SerializeField] private float m_MinWidth = -1;
        [SerializeField] private float m_MinHeight = -1;
        [SerializeField] private float m_PreferredWidth = -1;
        [SerializeField] private float m_PreferredHeight = -1;
        [SerializeField] private float m_FlexibleWidth = -1;
        [SerializeField] private float m_FlexibleHeight = -1;
        [SerializeField] private int m_LayoutPriority = 1;

        protected LayoutElement() { }

        public virtual bool ignoreLayout
        {
            get => m_IgnoreLayout;
            set { if (SetPropertyUtility.SetStruct(ref m_IgnoreLayout, value)) SetDirty(); }
        }

        public virtual void CalculateLayoutInputHorizontal() { }
        public virtual void CalculateLayoutInputVertical() { }

        public virtual float minWidth { get => m_MinWidth; set { if (SetPropertyUtility.SetStruct(ref m_MinWidth, value)) SetDirty(); } }
        public virtual float minHeight { get => m_MinHeight; set { if (SetPropertyUtility.SetStruct(ref m_MinHeight, value)) SetDirty(); } }
        public virtual float preferredWidth { get => m_PreferredWidth; set { if (SetPropertyUtility.SetStruct(ref m_PreferredWidth, value)) SetDirty(); } }
        public virtual float preferredHeight { get => m_PreferredHeight; set { if (SetPropertyUtility.SetStruct(ref m_PreferredHeight, value)) SetDirty(); } }
        public virtual float flexibleWidth { get => m_FlexibleWidth; set { if (SetPropertyUtility.SetStruct(ref m_FlexibleWidth, value)) SetDirty(); } }
        public virtual float flexibleHeight { get => m_FlexibleHeight; set { if (SetPropertyUtility.SetStruct(ref m_FlexibleHeight, value)) SetDirty(); } }
        public virtual int layoutPriority { get => m_LayoutPriority; set { if (SetPropertyUtility.SetStruct(ref m_LayoutPriority, value)) SetDirty(); } }

        protected override void OnEnable() { base.OnEnable(); SetDirty(); }
        protected override void OnTransformParentChanged() { SetDirty(); }
        protected override void OnDisable() { LayoutRebuilder.MarkLayoutForRebuild(transform as RectTransform); base.OnDisable(); }
        protected override void OnDidApplyAnimationProperties() { SetDirty(); }
        protected override void OnBeforeTransformParentChanged() { SetDirty(); }
        protected override void OnValidate() { SetDirty(); }

        protected void SetDirty()
        {
            if (!IsActive()) return;
            LayoutRebuilder.MarkLayoutForRebuild(transform as RectTransform);
        }
    }
}
