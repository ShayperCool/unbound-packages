// Clean-room Unbound UGUI AspectRatioFitter (MIT License)
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public partial class AspectRatioFitter : UIBehaviour, ILayoutSelfController
    {
        public enum AspectMode
        {
            None = 0,
            WidthControlsHeight = 1,
            HeightControlsWidth = 2,
            FitInParent = 3,
            EnvelopeParent = 4
        }

        [SerializeField] private AspectMode m_AspectMode = AspectMode.None;
        [SerializeField] private float m_AspectRatio = 1f;

        [NonSerialized] private RectTransform m_Rect;
        private bool m_DelayedSetDirty = false;
        private DrivenRectTransformTracker m_Tracker;

        protected AspectRatioFitter() { }

        public AspectMode aspectMode
        {
            get => m_AspectMode;
            set { if (SetPropertyUtility.SetStruct(ref m_AspectMode, value)) SetDirty(); }
        }

        public float aspectRatio
        {
            get => m_AspectRatio;
            set { if (SetPropertyUtility.SetStruct(ref m_AspectRatio, value)) SetDirty(); }
        }

        private RectTransform rectTransform
        {
            get
            {
                if (m_Rect == null)
                    m_Rect = GetComponent<RectTransform>();
                return m_Rect;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            SetDirty();
        }

        protected override void Start()
        {
            base.Start();
            if (!IsComponentValidOnObject())
                enabled = false;
        }

        protected override void OnDisable()
        {
            m_Tracker.Clear();
            LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
            base.OnDisable();
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            SetDirty();
        }

        protected virtual void Update()
        {
            if (m_DelayedSetDirty)
            {
                m_DelayedSetDirty = false;
                SetDirty();
            }
        }

        protected override void OnRectTransformDimensionsChange() => UpdateRect();

        private void UpdateRect()
        {
            if (!IsActive() || !IsComponentValidOnObject())
                return;

            m_Tracker.Clear();
            switch (m_AspectMode)
            {
                case AspectMode.None:
                    break;
                case AspectMode.HeightControlsWidth:
                    m_Tracker.Add(this, rectTransform, DrivenTransformProperties.SizeDeltaX);
                    rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rectTransform.rect.height * m_AspectRatio);
                    break;
                case AspectMode.WidthControlsHeight:
                    m_Tracker.Add(this, rectTransform, DrivenTransformProperties.SizeDeltaY);
                    rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rectTransform.rect.width / m_AspectRatio);
                    break;
                case AspectMode.FitInParent:
                case AspectMode.EnvelopeParent:
                {
                    m_Tracker.Add(this, rectTransform,
                        DrivenTransformProperties.Anchors |
                        DrivenTransformProperties.AnchoredPosition |
                        DrivenTransformProperties.SizeDeltaX |
                        DrivenTransformProperties.SizeDeltaY);

                    rectTransform.anchorMin = Vector2.zero;
                    rectTransform.anchorMax = Vector2.one;
                    rectTransform.anchoredPosition = Vector2.zero;

                    Vector2 sizeDelta = Vector2.zero;
                    Vector2 parentSize = GetParentSize();
                    if ((parentSize.y * m_AspectRatio < parentSize.x) ^ (m_AspectMode == AspectMode.FitInParent))
                        sizeDelta.y = GetSizeDeltaToProduceSize(parentSize.x / m_AspectRatio, 1);
                    else
                        sizeDelta.x = GetSizeDeltaToProduceSize(parentSize.y * m_AspectRatio, 0);
                    rectTransform.sizeDelta = sizeDelta;
                    break;
                }
            }
        }

        private float GetSizeDeltaToProduceSize(float size, int axis)
        {
            return size - GetParentSize()[axis] * (rectTransform.anchorMax[axis] - rectTransform.anchorMin[axis]);
        }

        private Vector2 GetParentSize()
        {
            RectTransform parent = rectTransform.parent as RectTransform;
            return parent != null ? parent.rect.size : Vector2.zero;
        }

        public virtual void SetLayoutHorizontal() { UpdateRect(); }
        public virtual void SetLayoutVertical() { UpdateRect(); }

        protected void SetDirty() => UpdateRect();

        public bool IsComponentValidOnObject()
        {
            Canvas canvas = gameObject.GetComponent<Canvas>();
            return canvas == null || !canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace;
        }

        public bool IsAspectModeValid()
        {
            return m_AspectMode != AspectMode.None;
        }

        protected override void OnValidate()
        {
            m_AspectRatio = Mathf.Clamp(m_AspectRatio, 0.001f, 1000f);
            m_DelayedSetDirty = true;
        }
    }
}
