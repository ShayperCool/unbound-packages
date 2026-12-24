// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_UGUI
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineStoryboard.html")]
    public class CinemachineStoryboard : CinemachineExtension
    {
        public enum FillStrategy
        {
            BestFit = 0,
            CropImageToFit = 1,
            StretchToFit = 2
        }

        public enum StoryboardRenderMode
        {
            ScreenSpaceOverlay = 0,
            ScreenSpaceCamera = 1
        }

        [Tooltip("If checked, all storyboards are globally muted")]
        public static bool s_StoryboardGlobalMute;

        [Tooltip("If checked, the specified image will be displayed as an overlay over the virtual camera's output")]
        public bool m_ShowImage = true;

        [Tooltip("The image to display")]
        public Texture m_Image;

        [Tooltip("How to handle differences between image aspect and screen aspect")]
        public FillStrategy m_Aspect = FillStrategy.BestFit;

        [Tooltip("The opacity of the image. 0 is transparent, 1 is opaque")]
        [Range(0f, 1f)]
        public float m_Alpha = 1f;

        [Tooltip("The screen-space position at which to display the image. Zero is center")]
        public Vector2 m_Center = Vector2.zero;

        [Tooltip("The screen-space rotation to apply to the image")]
        public Vector3 m_Rotation = Vector3.zero;

        [Tooltip("The screen-space scaling to apply to the image")]
        public Vector2 m_Scale = Vector3.one;

        [Tooltip("If checked, X and Y scale are synchronized")]
        public bool m_SyncScale = true;

        [Tooltip("If checked, Camera transform will not be controlled by this virtual camera")]
        public bool m_MuteCamera;

        [Range(-1f, 1f)]
        [Tooltip("Wipe the image on and off horizontally")]
        public float m_SplitView = 0f;

        [Tooltip("The render mode of the canvas on which the storyboard is drawn.")]
        public StoryboardRenderMode m_RenderMode = StoryboardRenderMode.ScreenSpaceOverlay;

        [Tooltip("Allows ordering canvases to render on top or below other canvases.")]
        public int m_SortingOrder;

        [Tooltip("How far away from the camera is the Canvas generated.")]
        public float m_PlaneDistance = 100f;

        private class CanvasInfo
        {
            public GameObject mCanvas;
            public Canvas mCanvasComponent;
            public CinemachineBrain mCanvasParent;
            public RectTransform mViewport;
            public RawImage mRawImage;
        }

        private readonly List<CanvasInfo> mCanvasInfo = new List<CanvasInfo>();

        private string CanvasName => "_CM_canvas_" + gameObject.GetInstanceID();

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (vcam != VirtualCamera || stage != CinemachineCore.Stage.Finalize)
                return;

            UpdateRenderCanvas();
            if (m_ShowImage)
                state.AddCustomBlendable(new CameraState.CustomBlendable(this, 1f));
            if (m_MuteCamera)
                state.BlendHint |= CameraState.BlendHintValue.NoTransform;
        }

        private void UpdateRenderCanvas()
        {
            for (int i = 0; i < mCanvasInfo.Count; ++i)
            {
                if (mCanvasInfo[i] == null || mCanvasInfo[i].mCanvasComponent == null)
                {
                    mCanvasInfo.RemoveAt(i--);
                    continue;
                }
                mCanvasInfo[i].mCanvasComponent.renderMode = (RenderMode)m_RenderMode;
                mCanvasInfo[i].mCanvasComponent.planeDistance = m_PlaneDistance;
                mCanvasInfo[i].mCanvasComponent.sortingOrder = m_SortingOrder;
            }
        }

        protected override void ConnectToVcam(bool connect)
        {
            base.ConnectToVcam(connect);
            CinemachineCore.CameraUpdatedEvent.RemoveListener(CameraUpdatedCallback);
            if (connect)
                CinemachineCore.CameraUpdatedEvent.AddListener(CameraUpdatedCallback);
            else
                DestroyCanvas();
        }

        private void CameraUpdatedCallback(CinemachineBrain brain)
        {
            bool show = enabled && m_ShowImage && !s_StoryboardGlobalMute;
            int mask = 1 << gameObject.layer;
            if (brain.OutputCamera == null || (brain.OutputCamera.cullingMask & mask) == 0)
                show = false;

            if (m_RenderMode == StoryboardRenderMode.ScreenSpaceOverlay && !brain.IsLive(VirtualCamera))
                show = false;

            CanvasInfo ci = LocateMyCanvas(brain, show);
            if (ci != null && ci.mCanvas != null)
            {
                ci.mCanvas.SetActive(show);
                if (show)
                    PlaceImage(ci, GetAlpha(brain));
            }
        }

        private float GetAlpha(CinemachineBrain brain)
        {
            CameraState state = brain.CurrentCameraState;
            for (int i = 0; i < state.NumCustomBlendables; ++i)
            {
                var cb = state.GetCustomBlendable(i);
                if (cb.m_Custom == this)
                    return m_Alpha * cb.m_Weight;
            }
            return 0f;
        }

        private CanvasInfo LocateMyCanvas(CinemachineBrain parent, bool createIfNotFound)
        {
            CanvasInfo ci = null;
            for (int i = 0; i < mCanvasInfo.Count; ++i)
            {
                if (mCanvasInfo[i].mCanvasParent == parent)
                {
                    ci = mCanvasInfo[i];
                    break;
                }
            }
            if (createIfNotFound)
            {
                if (ci == null)
                {
                    ci = new CanvasInfo { mCanvasParent = parent };
                    mCanvasInfo.Add(ci);
                }
                if (ci.mCanvas == null)
                    CreateCanvas(ci);
            }
            return ci;
        }

        private void CreateCanvas(CanvasInfo ci)
        {
            ci.mCanvas = new GameObject(CanvasName);
            ci.mCanvas.layer = gameObject.layer;
            ci.mCanvas.hideFlags = HideFlags.HideAndDontSave;
            ci.mCanvas.transform.SetParent(ci.mCanvasParent.transform);

            ci.mCanvasComponent = ci.mCanvas.AddComponent<Canvas>();
            ci.mCanvasComponent.renderMode = (RenderMode)m_RenderMode;
            ci.mCanvasComponent.sortingOrder = m_SortingOrder;
            ci.mCanvasComponent.planeDistance = m_PlaneDistance;
            ci.mCanvasComponent.worldCamera = ci.mCanvasParent.OutputCamera;

            GameObject go = new GameObject("Viewport");
            go.transform.SetParent(ci.mCanvas.transform);
            ci.mViewport = go.AddComponent<RectTransform>();
            go.AddComponent<RectMask2D>();

            GameObject imgGo = new GameObject("RawImage");
            imgGo.transform.SetParent(go.transform);
            ci.mRawImage = imgGo.AddComponent<RawImage>();
        }

        private void DestroyCanvas()
        {
            for (int i = 0; i < mCanvasInfo.Count; ++i)
            {
                if (mCanvasInfo[i] != null && mCanvasInfo[i].mCanvas != null)
                    RuntimeUtility.DestroyObject(mCanvasInfo[i].mCanvas);
            }
            mCanvasInfo.Clear();
        }

        private void PlaceImage(CanvasInfo ci, float alpha)
        {
            if (ci.mRawImage == null || ci.mViewport == null)
                return;

            Rect screen = new Rect(0f, 0f, Screen.width, Screen.height);
            if (ci.mCanvasParent.OutputCamera != null)
                screen = ci.mCanvasParent.OutputCamera.pixelRect;
            screen.x -= Screen.width / 2f;
            screen.y -= Screen.height / 2f;

            float split = -Mathf.Clamp(m_SplitView, -1f, 1f) * screen.width;
            Vector3 pos = screen.center;
            pos.x -= split / 2f;
            ci.mViewport.localPosition = pos;
            ci.mViewport.localRotation = Quaternion.identity;
            ci.mViewport.localScale = Vector3.one;
            ci.mViewport.ForceUpdateRectTransforms();
            ci.mViewport.sizeDelta = new Vector2(screen.width - Mathf.Abs(split), screen.height);

            Vector2 scale = Vector2.one;
            if (m_Image != null && m_Image.width > 0 && m_Image.height > 0 && screen.width > 0f && screen.height > 0f)
            {
                Vector2 f = new Vector2(screen.width / m_Image.width, screen.height / m_Image.height);
                switch (m_Aspect)
                {
                    case FillStrategy.BestFit:
                        if (f.x >= f.y)
                            scale.x = m_Image.width * f.y / screen.width;
                        else
                            scale.y = m_Image.height * f.x / screen.height;
                        break;
                    case FillStrategy.CropImageToFit:
                        if (f.x >= f.y)
                            scale.y = m_Image.height * f.x / screen.height;
                        else
                            scale.x = m_Image.width * f.y / screen.width;
                        break;
                    case FillStrategy.StretchToFit:
                        break;
                }
            }
            scale.x *= m_Scale.x;
            scale.y *= m_SyncScale ? m_Scale.x : m_Scale.y;

            ci.mRawImage.texture = m_Image;
            Color tintColor = Color.white;
            tintColor.a = alpha;
            ci.mRawImage.color = tintColor;

            pos = new Vector2(screen.width * m_Center.x, -screen.height * m_Center.y);
            pos.x += split / 2f;
            ci.mRawImage.rectTransform.localPosition = pos;
            ci.mRawImage.rectTransform.localRotation = Quaternion.Euler(m_Rotation);
            ci.mRawImage.rectTransform.localScale = scale;
            ci.mRawImage.rectTransform.ForceUpdateRectTransforms();
            ci.mRawImage.rectTransform.sizeDelta = screen.size;
        }
    }
}
#endif
