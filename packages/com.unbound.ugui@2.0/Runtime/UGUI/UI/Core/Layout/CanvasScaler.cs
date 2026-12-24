// Clean-room Unbound UGUI CanvasScaler (MIT License)
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
    [RequireComponent(typeof(Canvas))]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public partial class CanvasScaler : UIBehaviour
    {
        public enum ScaleMode
        {
            ConstantPixelSize = 0,
            ScaleWithScreenSize = 1,
            ConstantPhysicalSize = 2
        }

        public enum ScreenMatchMode
        {
            MatchWidthOrHeight = 0,
            Expand = 1,
            Shrink = 2
        }

        public enum Unit
        {
            Centimeters = 0,
            Millimeters = 1,
            Inches = 2,
            Points = 3,
            Picas = 4
        }

        [SerializeField] private ScaleMode m_UiScaleMode = ScaleMode.ConstantPixelSize;
        [SerializeField] protected float m_ReferencePixelsPerUnit = 100f;
        [SerializeField] protected float m_ScaleFactor = 1f;
        [SerializeField] protected Vector2 m_ReferenceResolution = new Vector2(800f, 600f);
        [SerializeField] protected ScreenMatchMode m_ScreenMatchMode = ScreenMatchMode.MatchWidthOrHeight;
        [Range(0, 1)] [SerializeField] protected float m_MatchWidthOrHeight = 0f;
        [SerializeField] protected Unit m_PhysicalUnit = Unit.Points;
        [SerializeField] protected float m_FallbackScreenDPI = 96f;
        [SerializeField] protected float m_DefaultSpriteDPI = 96f;
        [SerializeField] protected float m_DynamicPixelsPerUnit = 1f;
        [SerializeField] protected bool m_PresetInfoIsWorld = false;

        private Canvas m_Canvas;
        [NonSerialized] private float m_PrevScaleFactor = 1f;
        [NonSerialized] private float m_PrevReferencePixelsPerUnit = 100f;

        private const float kLogBase = 2f;

        protected CanvasScaler() { }

        public ScaleMode uiScaleMode { get => m_UiScaleMode; set => m_UiScaleMode = value; }
        public float referencePixelsPerUnit { get => m_ReferencePixelsPerUnit; set => m_ReferencePixelsPerUnit = value; }
        public float scaleFactor { get => m_ScaleFactor; set => m_ScaleFactor = Mathf.Max(0.01f, value); }
        public Vector2 referenceResolution
        {
            get => m_ReferenceResolution;
            set
            {
                m_ReferenceResolution = value;
                const float kMinRes = 0.00001f;
                if (m_ReferenceResolution.x > -kMinRes && m_ReferenceResolution.x < kMinRes) m_ReferenceResolution.x = kMinRes * Mathf.Sign(m_ReferenceResolution.x);
                if (m_ReferenceResolution.y > -kMinRes && m_ReferenceResolution.y < kMinRes) m_ReferenceResolution.y = kMinRes * Mathf.Sign(m_ReferenceResolution.y);
            }
        }
        public ScreenMatchMode screenMatchMode { get => m_ScreenMatchMode; set => m_ScreenMatchMode = value; }
        public float matchWidthOrHeight { get => m_MatchWidthOrHeight; set => m_MatchWidthOrHeight = value; }
        public Unit physicalUnit { get => m_PhysicalUnit; set => m_PhysicalUnit = value; }
        public float fallbackScreenDPI { get => m_FallbackScreenDPI; set => m_FallbackScreenDPI = value; }
        public float defaultSpriteDPI { get => m_DefaultSpriteDPI; set => m_DefaultSpriteDPI = Mathf.Max(1f, value); }
        public float dynamicPixelsPerUnit { get => m_DynamicPixelsPerUnit; set => m_DynamicPixelsPerUnit = value; }

        protected override void OnEnable()
        {
            base.OnEnable();
            m_Canvas = GetComponent<Canvas>();
            Handle();
            Canvas.preWillRenderCanvases += Canvas_preWillRenderCanvases;
        }

        private void Canvas_preWillRenderCanvases()
        {
            Handle();
        }

        protected override void OnDisable()
        {
            SetScaleFactor(1f);
            SetReferencePixelsPerUnit(100f);
            Canvas.preWillRenderCanvases -= Canvas_preWillRenderCanvases;
            base.OnDisable();
        }

        protected virtual void Handle()
        {
            if (m_Canvas == null || !m_Canvas.isRootCanvas)
                return;

            if (m_Canvas.renderMode == RenderMode.WorldSpace)
            {
                HandleWorldCanvas();
                return;
            }

            switch (m_UiScaleMode)
            {
                case ScaleMode.ConstantPixelSize: HandleConstantPixelSize(); break;
                case ScaleMode.ScaleWithScreenSize: HandleScaleWithScreenSize(); break;
                case ScaleMode.ConstantPhysicalSize: HandleConstantPhysicalSize(); break;
            }
        }

        protected virtual void HandleWorldCanvas()
        {
            SetScaleFactor(m_DynamicPixelsPerUnit);
            SetReferencePixelsPerUnit(m_ReferencePixelsPerUnit);
        }

        protected virtual void HandleConstantPixelSize()
        {
            SetScaleFactor(m_ScaleFactor);
            SetReferencePixelsPerUnit(m_ReferencePixelsPerUnit);
        }

        protected virtual void HandleScaleWithScreenSize()
        {
            Vector2 screenSize = m_Canvas.renderingDisplaySize;
            float scaleFactorVal = 0f;

            switch (m_ScreenMatchMode)
            {
                case ScreenMatchMode.MatchWidthOrHeight:
                {
                    float logWidth = Mathf.Log(screenSize.x / m_ReferenceResolution.x, kLogBase);
                    float logHeight = Mathf.Log(screenSize.y / m_ReferenceResolution.y, kLogBase);
                    float logWeightedAverage = Mathf.Lerp(logWidth, logHeight, m_MatchWidthOrHeight);
                    scaleFactorVal = Mathf.Pow(kLogBase, logWeightedAverage);
                    break;
                }
                case ScreenMatchMode.Expand:
                    scaleFactorVal = Mathf.Min(screenSize.x / m_ReferenceResolution.x, screenSize.y / m_ReferenceResolution.y);
                    break;
                case ScreenMatchMode.Shrink:
                    scaleFactorVal = Mathf.Max(screenSize.x / m_ReferenceResolution.x, screenSize.y / m_ReferenceResolution.y);
                    break;
            }

            SetScaleFactor(scaleFactorVal);
            SetReferencePixelsPerUnit(m_ReferencePixelsPerUnit);
        }

        protected virtual void HandleConstantPhysicalSize()
        {
            float currentDpi = Screen.dpi;
            float dpi = (currentDpi == 0f ? m_FallbackScreenDPI : currentDpi);
            float targetDPI = 1f;
            switch (m_PhysicalUnit)
            {
                case Unit.Centimeters: targetDPI = 2.54f; break;
                case Unit.Millimeters: targetDPI = 25.4f; break;
                case Unit.Inches: targetDPI = 1f; break;
                case Unit.Points: targetDPI = 72f; break;
                case Unit.Picas: targetDPI = 6f; break;
            }

            SetScaleFactor(dpi / targetDPI);
            SetReferencePixelsPerUnit(m_ReferencePixelsPerUnit * targetDPI / m_DefaultSpriteDPI);
        }

        protected void SetScaleFactor(float scaleFactor)
        {
            if (scaleFactor == m_PrevScaleFactor)
                return;
            if (m_Canvas != null)
                m_Canvas.scaleFactor = scaleFactor;
            m_PrevScaleFactor = scaleFactor;
        }

        protected void SetReferencePixelsPerUnit(float referencePixelsPerUnit)
        {
            if (referencePixelsPerUnit == m_PrevReferencePixelsPerUnit)
                return;
            if (m_Canvas != null)
                m_Canvas.referencePixelsPerUnit = referencePixelsPerUnit;
            m_PrevReferencePixelsPerUnit = referencePixelsPerUnit;
        }

        protected override void OnValidate()
        {
            m_ScaleFactor = Mathf.Max(0.01f, m_ScaleFactor);
            m_DefaultSpriteDPI = Mathf.Max(1f, m_DefaultSpriteDPI);
        }
    }
}
