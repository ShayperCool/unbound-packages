// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections;
using System.Collections.Generic;
using Cinemachine.Utility;
using UnityEngine;
using UnityEngine.Events;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [AddComponentMenu("Cinemachine/CinemachineBrain")]
    [SaveDuringPlay]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineBrainProperties.html")]
    public class CinemachineBrain : MonoBehaviour, ICameraOverrideStack
    {
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public enum UpdateMethod
        {
            FixedUpdate = 0,
            LateUpdate = 1,
            SmartUpdate = 2,
            ManualUpdate = 3
        }

        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public enum BrainUpdateMethod
        {
            FixedUpdate = 0,
            LateUpdate = 1
        }

        [Serializable]
        public class BrainEvent : UnityEvent<CinemachineBrain>
        {
        }

        [Serializable]
        public class VcamActivatedEvent : UnityEvent<ICinemachineCamera, ICinemachineCamera>
        {
        }

        private class BrainFrame
        {
            public int id;
            public CinemachineBlend blend = new CinemachineBlend(null, null, null, 0f, 0f);
            public bool Active => blend.IsValid;
            public CinemachineBlend workingBlend = new CinemachineBlend(null, null, null, 0f, 0f);
            public BlendSourceVirtualCamera workingBlendSource = new BlendSourceVirtualCamera(null);
            public float deltaTimeOverride;
            public float timeOfOverride;
        }

        [Tooltip("When enabled, the current camera and blend will be indicated in the game window, for debugging")]
        public bool m_ShowDebugText = false;

        [Tooltip("When enabled, the camera's frustum will be shown at all times in the scene view")]
        public bool m_ShowCameraFrustum = true;

        [Tooltip("When enabled, the cameras will always respond in real-time to user input and damping, even if the game is running in slow motion")]
        public bool m_IgnoreTimeScale = false;

        [Tooltip("If set, this object's Y axis will define the worldspace Up vector for all the virtual cameras. This is useful for instance in top-down game environments. If not set, Up is worldspace Y. Setting this appropriately is important, because Virtual Cameras don't like looking straight up or straight down.")]
        public Transform m_WorldUpOverride;

        [Tooltip("The update time for the Virtual Cameras. Use FixedUpdate if all your targets are animated during FixedUpdate (e.g. RigidBodies), LateUpdate if all your targets are animated during the normal Update loop, and SmartUpdate if you want Cinemachine to do the appropriate thing on a per-target basis. SmartUpdate is the recommended setting")]
        public UpdateMethod m_UpdateMethod = UpdateMethod.SmartUpdate;

        [Tooltip("The update time for the Brain, i.e. when the blends are evaluated and the brain's transform is updated")]
        public BrainUpdateMethod m_BlendUpdateMethod = BrainUpdateMethod.LateUpdate;

        [CinemachineBlendDefinitionProperty]
        [Tooltip("The blend that is used in cases where you haven't explicitly defined a blend between two Virtual Cameras")]
        public CinemachineBlendDefinition m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut, 2f);

        [Tooltip("This is the asset that contains custom settings for blends between specific virtual cameras in your scene")]
        public CinemachineBlenderSettings m_CustomBlends;

        [Tooltip("This event will fire whenever a virtual camera goes live and there is no blend")]
        public BrainEvent m_CameraCutEvent = new BrainEvent();

        [Tooltip("This event will fire whenever a virtual camera goes live. If a blend is involved, then the event will fire on the first frame of the blend.")]
        public VcamActivatedEvent m_CameraActivatedEvent = new VcamActivatedEvent();

        private Camera m_OutputCamera;
        private GameObject m_TargetOverride;
        private readonly List<BrainFrame> mFrameStack = new List<BrainFrame>(4);
        private int mNextFrameId = 1;
        private CinemachineBlend mCurrentLiveCameras = new CinemachineBlend(null, null, null, 0f, 0f);
        private ICinemachineCamera mActiveCameraPreviousFrame;
        private GameObject mActiveCameraPreviousFrameGameObject;
        private int mLastFrameUpdated = -1;
        private Coroutine mPhysicsCoroutine;
        private readonly WaitForFixedUpdate mWaitForFixedUpdate = new WaitForFixedUpdate();
        private static readonly AnimationCurve s_LinearCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        public static ICinemachineCamera SoloCamera { get; set; }

        public static Color GetSoloGUIColor()
        {
            return Color.Lerp(Color.red, Color.yellow, 0.8f);
        }

        public Camera OutputCamera
        {
            get
            {
                if (ReferenceEquals(m_OutputCamera, null) || !m_OutputCamera)
                    TryGetComponent(out m_OutputCamera);
                return m_OutputCamera;
            }
        }

        public GameObject ControlledObject
        {
            get => m_TargetOverride == null ? gameObject : m_TargetOverride;
            set
            {
                if (!ReferenceEquals(m_TargetOverride, value))
                {
                    m_TargetOverride = value;
                    m_OutputCamera = null;
                    if (m_TargetOverride != null)
                        m_TargetOverride.TryGetComponent(out m_OutputCamera);
                    else
                        TryGetComponent(out m_OutputCamera);
                }
            }
        }

        public Vector3 DefaultWorldUp => m_WorldUpOverride == null ? Vector3.up : m_WorldUpOverride.transform.up;

        public CameraState CurrentCameraState { get; private set; }

        public ICinemachineCamera ActiveVirtualCamera
        {
            get
            {
                if (SoloCamera != null && SoloCamera.IsValid)
                    return SoloCamera;
                return DeepCamBFromBlend(mCurrentLiveCameras);
            }
        }

        public bool IsBlending => ActiveBlend != null;

        public CinemachineBlend ActiveBlend
        {
            get
            {
                if (SoloCamera != null && SoloCamera.IsValid)
                    return null;
                if (mCurrentLiveCameras.CamA == null || mCurrentLiveCameras.CamB == null
                    || mCurrentLiveCameras.TimeInBlend == 0f || mCurrentLiveCameras.IsComplete)
                    return null;
                return mCurrentLiveCameras;
            }
            set
            {
                if (value == null)
                {
                    if (mFrameStack.Count > 0)
                        mFrameStack[0].blend.Duration = 0f;
                }
                else
                {
                    if (mFrameStack.Count == 0)
                        mFrameStack.Add(new BrainFrame());
                    mFrameStack[0].blend = value;
                }
            }
        }

        private static ICinemachineCamera DeepCamBFromBlend(CinemachineBlend blend)
        {
            if (blend == null)
                return null;
            ICinemachineCamera vcam = blend.CamB ?? blend.CamA;
            while (vcam is BlendSourceVirtualCamera b)
                vcam = b.Blend != null ? (b.Blend.CamB ?? b.Blend.CamA) : null;
            return vcam;
        }

        private void OnEnable()
        {
            if (mFrameStack.Count == 0)
                mFrameStack.Add(new BrainFrame());
            if (m_CameraCutEvent == null)
                m_CameraCutEvent = new BrainEvent();
            if (m_CameraActivatedEvent == null)
                m_CameraActivatedEvent = new VcamActivatedEvent();

            TryGetComponent(out m_OutputCamera);
            CinemachineCore.Instance.AddActiveBrain(this);
            CinemachineDebug.OnGUIHandlers -= OnGuiHandler;
            CinemachineDebug.OnGUIHandlers += OnGuiHandler;
            mPhysicsCoroutine = StartCoroutine(AfterPhysics());
        }

        private void OnDisable()
        {
            CinemachineDebug.OnGUIHandlers -= OnGuiHandler;
            CinemachineCore.Instance.RemoveActiveBrain(this);
            mFrameStack.Clear();
            mCurrentLiveCameras.CamA = null;
            mCurrentLiveCameras.CamB = null;
            mActiveCameraPreviousFrame = null;
            mActiveCameraPreviousFrameGameObject = null;
            if (mPhysicsCoroutine != null)
            {
                StopCoroutine(mPhysicsCoroutine);
                mPhysicsCoroutine = null;
            }
        }

        private void OnDestroy()
        {
            CinemachineCore.Instance.RemoveActiveBrain(this);
        }

        private void OnGuiHandler()
        {
#if CINEMACHINE_UNITY_IMGUI
            if (!m_ShowDebugText)
            {
                CinemachineDebug.ReleaseScreenPos(this);
                return;
            }
            var sb = CinemachineDebug.SBFromPool();
            sb.Append(name);
            sb.Append(": ");
            if (SoloCamera != null)
            {
                sb.Append("SOLO ");
                sb.Append(SoloCamera.Name);
            }
            else if (IsBlending)
            {
                sb.Append(ActiveBlend.Description);
            }
            else if (ActiveVirtualCamera != null)
            {
                sb.Append("[");
                sb.Append(ActiveVirtualCamera.Name);
                sb.Append("]");
            }
            else
            {
                sb.Append("(none)");
            }
            string text = sb.ToString();
            CinemachineDebug.ReturnToPool(sb);
            Rect r = CinemachineDebug.GetScreenPos(this, text, GUI.skin.box);
            GUI.Label(r, text, GUI.skin.box);
#endif
        }

        private IEnumerator AfterPhysics()
        {
            while (true)
            {
                yield return mWaitForFixedUpdate;
                if (m_UpdateMethod == UpdateMethod.FixedUpdate || m_UpdateMethod == UpdateMethod.SmartUpdate)
                {
                    CinemachineCore.UpdateFilter filter = CinemachineCore.UpdateFilter.Fixed;
                    if (m_UpdateMethod == UpdateMethod.SmartUpdate)
                    {
                        UpdateTracker.OnUpdate(UpdateTracker.UpdateClock.Fixed);
                        filter = CinemachineCore.UpdateFilter.SmartFixed;
                    }
                    UpdateVirtualCameras(filter, GetEffectiveDeltaTime(true));
                }
                if (m_BlendUpdateMethod == BrainUpdateMethod.FixedUpdate && m_UpdateMethod != UpdateMethod.ManualUpdate)
                {
                    UpdateFrame0(GetEffectiveDeltaTime(true));
                    ProcessActiveCamera(GetEffectiveDeltaTime(true));
                }
            }
        }

        private void LateUpdate()
        {
            if (m_UpdateMethod != UpdateMethod.ManualUpdate)
                DoNonFixedUpdate(Time.frameCount);
        }

        public void ManualUpdate()
        {
            mLastFrameUpdated = Time.frameCount;
            float deltaTime = GetEffectiveDeltaTime(false);
            if (m_BlendUpdateMethod == BrainUpdateMethod.FixedUpdate && m_UpdateMethod == UpdateMethod.FixedUpdate)
                deltaTime = GetEffectiveDeltaTime(true);

            UpdateVirtualCameras(CinemachineCore.UpdateFilter.Late, deltaTime);
            UpdateFrame0(deltaTime);
            ProcessActiveCamera(deltaTime);
        }

        private void DoNonFixedUpdate(int updateFrame)
        {
            mLastFrameUpdated = updateFrame;
            float deltaTime = GetEffectiveDeltaTime(false);

            if (!Application.isPlaying || m_UpdateMethod == UpdateMethod.LateUpdate || m_UpdateMethod == UpdateMethod.SmartUpdate)
            {
                CinemachineCore.UpdateFilter filter = CinemachineCore.UpdateFilter.Late;
                if (Application.isPlaying && m_UpdateMethod == UpdateMethod.SmartUpdate)
                {
                    UpdateTracker.OnUpdate(UpdateTracker.UpdateClock.Late);
                    filter = CinemachineCore.UpdateFilter.SmartLate;
                }
                UpdateVirtualCameras(filter, deltaTime);
            }

            if (!Application.isPlaying || m_BlendUpdateMethod != BrainUpdateMethod.FixedUpdate)
            {
                UpdateFrame0(deltaTime);
                ProcessActiveCamera(deltaTime);
            }
        }

        private float GetEffectiveDeltaTime(bool fixedDelta)
        {
            if (CinemachineCore.UniformDeltaTimeOverride >= 0f)
                return CinemachineCore.UniformDeltaTimeOverride;

            if (SoloCamera != null)
                return Time.unscaledDeltaTime;

            if (!Application.isPlaying)
                return -1f;

            if (m_IgnoreTimeScale)
                return fixedDelta ? Time.fixedDeltaTime : Time.unscaledDeltaTime;

            return fixedDelta ? Time.fixedDeltaTime : Time.deltaTime;
        }

        private void UpdateVirtualCameras(CinemachineCore.UpdateFilter updateFilter, float deltaTime)
        {
            CinemachineCore.Instance.CurrentUpdateFilter = updateFilter;

            Camera camera = OutputCamera;
            int layerMask = camera == null ? -1 : camera.cullingMask;
            CinemachineCore.Instance.UpdateAllActiveVirtualCameras(layerMask, DefaultWorldUp, deltaTime);

            if (SoloCamera != null && SoloCamera.IsValid)
                SoloCamera.UpdateCameraState(DefaultWorldUp, deltaTime);

            // Also ensure override cameras are updated
            for (int i = 1; i < mFrameStack.Count; ++i)
            {
                var frame = mFrameStack[i];
                if (frame.Active)
                {
                    float dt = frame.deltaTimeOverride >= 0f ? frame.deltaTimeOverride : deltaTime;
                    frame.blend.UpdateCameraState(DefaultWorldUp, dt);
                }
            }
        }

        protected virtual ICinemachineCamera TopCameraFromPriorityQueue()
        {
            CinemachineCore core = CinemachineCore.Instance;
            Camera outputCamera = m_OutputCamera != null ? m_OutputCamera : OutputCamera;
            int mask = outputCamera == null ? ~0 : outputCamera.cullingMask;
            int numCameras = core.VirtualCameraCount;
            if (mask == ~0)
            {
                for (int i = 0; i < numCameras; ++i)
                {
                    CinemachineVirtualCameraBase cam = core.GetVirtualCamera(i);
                    if (!ReferenceEquals(cam, null))
                        return cam;
                }
                return null;
            }
            for (int i = 0; i < numCameras; ++i)
            {
                CinemachineVirtualCameraBase cam = core.GetVirtualCamera(i);
                GameObject go = cam != null ? cam.gameObject : null;
                if (go != null && (mask & (1 << go.layer)) != 0)
                    return cam;
            }
            return null;
        }

        private CinemachineBlendDefinition LookupBlend(ICinemachineCamera fromKey, ICinemachineCamera toKey)
        {
            CinemachineBlendDefinition blend = m_DefaultBlend;
            if (m_CustomBlends != null)
            {
                string fromCameraName = (fromKey != null) ? fromKey.Name : string.Empty;
                string toCameraName = (toKey != null) ? toKey.Name : string.Empty;
                blend = m_CustomBlends.GetBlendForVirtualCameras(fromCameraName, toCameraName, blend);
            }
            if (CinemachineCore.GetBlendOverride != null)
                blend = CinemachineCore.GetBlendOverride(fromKey, toKey, blend, this);
            return blend;
        }

        private void UpdateFrame0(float deltaTime)
        {
            if (mFrameStack.Count == 0)
                mFrameStack.Add(new BrainFrame());

            BrainFrame frame = mFrameStack[0];
            ICinemachineCamera activeCamera = TopCameraFromPriorityQueue();
            ICinemachineCamera outGoingCamera = frame.blend.CamB;

            if (activeCamera != outGoingCamera)
            {
                if (activeCamera != null && outGoingCamera != null && deltaTime >= 0f)
                {
                    CinemachineBlendDefinition blendDef = LookupBlend(outGoingCamera, activeCamera);
                    float blendDuration = blendDef.BlendTime;
                    float startTime = 0f;

                    if (blendDuration > 0f && blendDef.BlendCurve != null)
                    {
                        if (frame.blend.IsValid && !frame.blend.IsComplete)
                        {
                            // Reversing blend back to previous outgoing camera
                            if (frame.blend.CamA == activeCamera && frame.blend.CamB == outGoingCamera)
                            {
                                float progress = Mathf.Clamp01(frame.blend.TimeInBlend / Mathf.Max(frame.blend.Duration, 0.0001f));
                                blendDuration = blendDef.BlendTime * progress;
                                startTime = 0f;
                                var snapshot = new CinemachineBlend(frame.blend.CamA, frame.blend.CamB, frame.blend.BlendCurve, frame.blend.Duration, frame.blend.TimeInBlend);
                                outGoingCamera = new BlendSourceVirtualCamera(snapshot);
                            }
                            else
                            {
                                // Interrupted blend: wrap in-progress blend as outgoing source
                                var snapshot = new CinemachineBlend(frame.blend.CamA, frame.blend.CamB, frame.blend.BlendCurve, frame.blend.Duration, frame.blend.TimeInBlend);
                                outGoingCamera = new BlendSourceVirtualCamera(snapshot);
                            }
                        }

                        frame.blend.CamA = outGoingCamera;
                        frame.blend.CamB = activeCamera;
                        frame.blend.BlendCurve = blendDef.BlendCurve;
                        frame.blend.Duration = blendDuration;
                        frame.blend.TimeInBlend = startTime;
                    }
                    else
                    {
                        frame.blend.CamA = null;
                        frame.blend.CamB = activeCamera;
                        frame.blend.BlendCurve = null;
                        frame.blend.Duration = 0f;
                        frame.blend.TimeInBlend = 0f;
                    }
                }
                else
                {
                    frame.blend.CamA = null;
                    frame.blend.CamB = activeCamera;
                    frame.blend.BlendCurve = null;
                    frame.blend.Duration = 0f;
                    frame.blend.TimeInBlend = 0f;
                }
            }

            if (frame.blend.CamA != null)
            {
                frame.blend.TimeInBlend += (deltaTime >= 0f) ? deltaTime : frame.blend.Duration;
                if (frame.blend.IsComplete)
                {
                    frame.blend.CamA = null;
                    frame.blend.BlendCurve = null;
                    frame.blend.Duration = 0f;
                    frame.blend.TimeInBlend = 0f;
                }
            }
        }

        public void ComputeCurrentBlend(ref CinemachineBlend outputBlend, int numTopLayersToExclude)
        {
            if (mFrameStack.Count == 0)
            {
                outputBlend.CamA = null;
                outputBlend.CamB = null;
                outputBlend.BlendCurve = null;
                outputBlend.Duration = 0f;
                outputBlend.TimeInBlend = 0f;
                return;
            }

            int lastActive = 0;
            int numFrames = Mathf.Max(1, mFrameStack.Count - numTopLayersToExclude);
            for (int i = 0; i < numFrames; ++i)
            {
                BrainFrame frame = mFrameStack[i];
                if (i == 0 || frame.Active)
                {
                    frame.workingBlend.CamA = frame.blend.CamA;
                    frame.workingBlend.CamB = frame.blend.CamB;
                    frame.workingBlend.BlendCurve = frame.blend.BlendCurve;
                    frame.workingBlend.Duration = frame.blend.Duration;
                    frame.workingBlend.TimeInBlend = frame.blend.TimeInBlend;

                    if (i > 0)
                    {
                        if (frame.blend.CamA == null)
                        {
                            if (mFrameStack[lastActive].workingBlend.CamA == null)
                            {
                                frame.workingBlend.CamA = mFrameStack[lastActive].workingBlend.CamB;
                            }
                            else
                            {
                                frame.workingBlendSource.SetBlend(mFrameStack[lastActive].workingBlend);
                                frame.workingBlend.CamA = frame.workingBlendSource;
                            }
                        }
                        else if (frame.blend.CamB == null)
                        {
                            if (mFrameStack[lastActive].workingBlend.CamA == null)
                            {
                                frame.workingBlend.CamB = mFrameStack[lastActive].workingBlend.CamB;
                            }
                            else
                            {
                                frame.workingBlendSource.SetBlend(mFrameStack[lastActive].workingBlend);
                                frame.workingBlend.CamB = frame.workingBlendSource;
                            }
                        }
                    }
                    lastActive = i;
                }
            }

            BrainFrame top = mFrameStack[lastActive];
            outputBlend.CamA = top.workingBlend.CamA;
            outputBlend.CamB = top.workingBlend.CamB;
            outputBlend.BlendCurve = top.workingBlend.BlendCurve;
            outputBlend.Duration = top.workingBlend.Duration;
            outputBlend.TimeInBlend = top.workingBlend.TimeInBlend;
        }

        private void ProcessActiveCamera(float deltaTime)
        {
            if (!isActiveAndEnabled)
            {
                mActiveCameraPreviousFrame = null;
                mActiveCameraPreviousFrameGameObject = null;
                return;
            }

            ComputeCurrentBlend(ref mCurrentLiveCameras, 0);

            ICinemachineCamera activeCamera = ActiveVirtualCamera;
            if (activeCamera != null)
            {
                if (activeCamera != mActiveCameraPreviousFrame)
                {
                    // Guard against destroyed previous camera reference
                    if (mActiveCameraPreviousFrameGameObject == null)
                        mActiveCameraPreviousFrame = null;

                    activeCamera.OnTransitionFromCamera(mActiveCameraPreviousFrame, DefaultWorldUp, deltaTime);
                    if (m_CameraActivatedEvent != null)
                        m_CameraActivatedEvent.Invoke(activeCamera, mActiveCameraPreviousFrame);

                    if (!IsBlending || (mActiveCameraPreviousFrame != null && !ActiveBlend.Uses(mActiveCameraPreviousFrame)))
                    {
                        if (m_CameraCutEvent != null)
                            m_CameraCutEvent.Invoke(this);
                        if (CinemachineCore.CameraCutEvent != null)
                            CinemachineCore.CameraCutEvent.Invoke(this);
                    }

                    activeCamera.UpdateCameraState(DefaultWorldUp, deltaTime);
                }

                CameraState state;
                if (SoloCamera != null && SoloCamera.IsValid)
                {
                    SoloCamera.UpdateCameraState(DefaultWorldUp, deltaTime);
                    state = SoloCamera.State;
                }
                else if (mCurrentLiveCameras.IsValid)
                {
                    // Ensure nested blend sources are fresh
                    if (mCurrentLiveCameras.CamA is BlendSourceVirtualCamera bsrcA)
                        bsrcA.UpdateCameraState(DefaultWorldUp, deltaTime);
                    if (mCurrentLiveCameras.CamB is BlendSourceVirtualCamera bsrcB)
                        bsrcB.UpdateCameraState(DefaultWorldUp, deltaTime);
                    state = mCurrentLiveCameras.State;
                }
                else
                {
                    state = CameraState.Default;
                }

                PushStateToUnityCamera(ref state);
                mActiveCameraPreviousFrame = activeCamera;
                mActiveCameraPreviousFrameGameObject = activeCamera.VirtualCameraGameObject;
            }
            else
            {
                mActiveCameraPreviousFrame = null;
                mActiveCameraPreviousFrameGameObject = null;
            }
        }

        private void PushStateToUnityCamera(ref CameraState state)
        {
            CurrentCameraState = state;

            Transform t = m_TargetOverride == null ? transform : m_TargetOverride.transform;
            CameraState.BlendHintValue hint = state.BlendHint;
            Vector3 pos = (hint & CameraState.BlendHintValue.NoPosition) == 0 ? state.FinalPosition : t.position;
            Quaternion rot = (hint & CameraState.BlendHintValue.NoOrientation) == 0 ? state.FinalOrientation : t.rotation;

            t.SetPositionAndRotation(pos, rot);

            Camera cam = OutputCamera;
            if (cam != null && (state.BlendHint & CameraState.BlendHintValue.NoLens) == 0)
            {
                cam.nearClipPlane = state.Lens.NearClipPlane;
                cam.farClipPlane = state.Lens.FarClipPlane;

                switch (state.Lens.ModeOverride)
                {
                    case LensSettings.OverrideModes.Orthographic:
                        cam.orthographic = true;
                        cam.usePhysicalProperties = false;
                        break;
                    case LensSettings.OverrideModes.Perspective:
                        cam.orthographic = false;
                        cam.usePhysicalProperties = false;
                        break;
                    case LensSettings.OverrideModes.Physical:
                        cam.orthographic = false;
                        cam.usePhysicalProperties = true;
                        break;
                }

                if (cam.orthographic)
                    cam.orthographicSize = state.Lens.OrthographicSize;
                else
                    cam.fieldOfView = state.Lens.FieldOfView;

                if (cam.usePhysicalProperties)
                {
                    cam.sensorSize = state.Lens.SensorSize;
                    cam.gateFit = state.Lens.GateFit;
                    cam.lensShift = state.Lens.LensShift;
                    cam.focusDistance = state.Lens.FocusDistance;
                    cam.focalLength = Camera.FieldOfViewToFocalLength(state.Lens.FieldOfView, state.Lens.SensorSize.y);
                }
            }

            if (CinemachineCore.CameraUpdatedEvent != null)
                CinemachineCore.CameraUpdatedEvent.Invoke(this);
        }

        public bool IsLive(ICinemachineCamera vcam, bool dominantChildOnly = false)
        {
            if (vcam == null)
                return false;
            if (ReferenceEquals(SoloCamera, vcam))
                return true;
            ICinemachineCamera camB = mCurrentLiveCameras.CamB;
            if (ReferenceEquals(camB, vcam))
                return true;
            ICinemachineCamera camA = mCurrentLiveCameras.CamA;
            if (!dominantChildOnly && ReferenceEquals(camA, vcam))
                return true;
            if (!dominantChildOnly && (camA is BlendSourceVirtualCamera || camB is BlendSourceVirtualCamera) && mCurrentLiveCameras.Uses(vcam))
                return true;
            if (vcam.ParentCamera != null)
            {
                if (camB != null && camB.IsLiveChild(vcam, dominantChildOnly))
                    return true;
                if (!dominantChildOnly && camA != null && camA.IsLiveChild(vcam, dominantChildOnly))
                    return true;
            }
            return false;
        }

        public bool IsLiveInBlend(ICinemachineCamera vcam)
        {
            if (vcam == null)
                return false;
            CinemachineBlend blend = ActiveBlend;
            if (blend == null)
                return false;
            if (blend.CamA == vcam)
                return true;
            if (blend.CamA is BlendSourceVirtualCamera bsrc && bsrc.Blend.Uses(vcam))
                return true;
            if (blend.CamA != null && blend.CamA.IsLiveChild(vcam, false))
                return true;
            return false;
        }

        private int GetBrainFrame(int withId)
        {
            for (int i = 1; i < mFrameStack.Count; ++i)
                if (mFrameStack[i].id == withId)
                    return i;
            return -1;
        }

        public int SetCameraOverride(int overrideId, ICinemachineCamera camA, ICinemachineCamera camB, float weightB, float deltaTime)
        {
            if (mFrameStack.Count == 0)
                mFrameStack.Add(new BrainFrame());

            if (overrideId < 0)
                overrideId = mNextFrameId++;

            int idx = GetBrainFrame(overrideId);
            BrainFrame frame;
            if (idx < 0)
            {
                frame = new BrainFrame { id = overrideId };
                mFrameStack.Add(frame);
            }
            else
            {
                frame = mFrameStack[idx];
            }

            frame.deltaTimeOverride = deltaTime;
            frame.timeOfOverride = CinemachineCore.CurrentTime;
            frame.blend.CamA = camA;
            frame.blend.CamB = camB;
            frame.blend.BlendCurve = s_LinearCurve;
            frame.blend.Duration = 1f;
            frame.blend.TimeInBlend = Mathf.Clamp01(weightB);
            return overrideId;
        }

        public void ReleaseCameraOverride(int overrideId)
        {
            int idx = GetBrainFrame(overrideId);
            if (idx > 0)
                mFrameStack.RemoveAt(idx);
        }
    }
}
