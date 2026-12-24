using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
#if CINEMACHINE_URP
using UnityEngine.Rendering.Universal;
#endif

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineBrain : MonoBehaviour, ICameraOverrideStack, ICinemachineMixer
    {
        [FormerlySerializedAs("m_ShowDebugText")]
        public bool ShowDebugText = false;

        [FormerlySerializedAs("m_ShowCameraFrustum")]
        public bool ShowCameraFrustum = true;

        [FormerlySerializedAs("m_IgnoreTimeScale")]
        public bool IgnoreTimeScale = false;

        [FormerlySerializedAs("m_WorldUpOverride")]
        public Transform WorldUpOverride;

        public OutputChannels ChannelMask = (OutputChannels)(-1);

        [FormerlySerializedAs("m_UpdateMethod")]
        public UpdateMethods UpdateMethod = UpdateMethods.SmartUpdate;

        [FormerlySerializedAs("m_BlendUpdateMethod")]
        public BrainUpdateMethods BlendUpdateMethod = BrainUpdateMethods.LateUpdate;

        public LensModeOverrideSettings LensModeOverride = new LensModeOverrideSettings
        {
            Enabled = false,
            DefaultMode = LensSettings.OverrideModes.Perspective,
        };

        [FormerlySerializedAs("m_DefaultBlend")]
        public CinemachineBlendDefinition DefaultBlend = new CinemachineBlendDefinition(
            CinemachineBlendDefinition.Styles.EaseInOut, 2.0f);

        [FormerlySerializedAs("m_CustomBlends")]
        public CinemachineBlenderSettings CustomBlends;

        public enum UpdateMethods
        {
            FixedUpdate = 0,
            LateUpdate = 1,
            SmartUpdate = 2,
            ManualUpdate = 3,
        }

        public enum BrainUpdateMethods
        {
            FixedUpdate = 0,
            LateUpdate = 1,
        }

        [Serializable]
        public partial struct LensModeOverrideSettings
        {
            public bool Enabled;
            public LensSettings.OverrideModes DefaultMode;
        }

        private struct OverrideEntry
        {
            public int Id;
            public int Priority;
            public ICinemachineCamera CamA;
            public ICinemachineCamera CamB;
            public float WeightB;
            public float DeltaTime;
        }

        private static readonly List<CinemachineBrain> s_ActiveBrains = new List<CinemachineBrain>(4);

        private Camera m_OutputCamera;
        private Transform m_OutputTransform;
        private LensSettings m_LastPushedLens;
        private bool m_HasPushedLens;
        private GameObject m_ControlledObject;
        private ICinemachineCamera m_ActiveCamera;
        private readonly CinemachineBlend m_ActiveBlend = new CinemachineBlend();
        private bool m_IsBlending;
        private CameraState m_CurrentState = CameraState.Default;

        private readonly List<OverrideEntry> m_Overrides = new List<OverrideEntry>(4);
        private int m_NextOverrideId = 1;
        private bool m_HasActiveOverride;
        private ICinemachineCamera m_OverrideCamA;
        private ICinemachineCamera m_OverrideCamB;

        private readonly Stack<CinemachineBlend> m_BlendPool = new Stack<CinemachineBlend>(4);
        private readonly Stack<NestedBlendSource> m_NestedPool = new Stack<NestedBlendSource>(4);
        private readonly WaitForFixedUpdate m_WaitForFixedUpdate = new WaitForFixedUpdate();
        private Coroutine m_PhysicsCoroutine;
        private int m_FixedStepCounter;
        private int m_FixedRoundRobinIndex;
        private int m_LateRoundRobinIndex;

        public CinemachineBrain() { }

        public static int ActiveBrainCount => s_ActiveBrains.Count;

        public static CinemachineBrain GetActiveBrain(int index)
        {
            return index >= 0 && index < s_ActiveBrains.Count ? s_ActiveBrains[index] : null;
        }

        internal static void ClearActiveBrainsInternal()
        {
            s_ActiveBrains.Clear();
        }

        public Camera OutputCamera
        {
            get
            {
                if (m_OutputCamera == null && this != null)
                {
                    var go = m_ControlledObject != null ? m_ControlledObject : gameObject;
                    m_OutputCamera = go.GetComponent<Camera>();
                }
                return m_OutputCamera;
            }
        }

        public GameObject ControlledObject
        {
            get => m_ControlledObject != null ? m_ControlledObject : gameObject;
            set
            {
                m_ControlledObject = value;
                m_OutputCamera = null;
                m_OutputTransform = null;
                m_HasPushedLens = false;
            }
        }

        public Vector3 DefaultWorldUp => !ReferenceEquals(WorldUpOverride, null) && WorldUpOverride != null ? WorldUpOverride.up : Vector3.up;
        public string Name => this != null ? name : "(deleted)";
        public string Description => ActiveVirtualCamera != null ? ActiveVirtualCamera.Name : "(none)";
        public bool IsValid => this != null && isActiveAndEnabled;
        public ICinemachineMixer ParentCamera => null;
        public CameraState State => m_CurrentState;

        public ICinemachineCamera ActiveVirtualCamera
        {
            get
            {
                if (m_HasActiveOverride)
                    return m_OverrideCamB ?? m_OverrideCamA;
                return m_ActiveCamera;
            }
        }

        public CinemachineBlend ActiveBlend
        {
            get => m_IsBlending ? m_ActiveBlend : null;
            set
            {
                if (value == null)
                {
                    ReleaseNestedSources(m_ActiveBlend);
                    m_ActiveBlend.ClearBlend();
                    m_IsBlending = false;
                }
                else
                {
                    m_ActiveBlend.CopyFrom(value);
                    m_IsBlending = m_ActiveBlend.IsValid && !m_ActiveBlend.IsComplete;
                }
            }
        }

        public bool IsBlending => m_IsBlending && !m_ActiveBlend.IsComplete;

        private void OnEnable()
        {
            m_OutputCamera = null;
            bool registered = false;
            for (int i = 0; i < s_ActiveBrains.Count; i++)
            {
                if (ReferenceEquals(s_ActiveBrains[i], this))
                {
                    registered = true;
                    break;
                }
            }
            if (!registered)
                s_ActiveBrains.Add(this);

            if (Application.isPlaying && m_PhysicsCoroutine == null)
                m_PhysicsCoroutine = StartCoroutine(AfterPhysics());
        }

        private void Start()
        {
            if (!Application.isPlaying || UpdateMethod == UpdateMethods.ManualUpdate || m_ActiveCamera != null)
                return;

            // Seed damping before targets move. Only the blend clock may activate a
            // shot, write the output camera and tell renderers about a cut.
            UpdateVirtualCamerasForClock(false, 0, -1f);
        }

        private void OnDisable()
        {
            if (m_PhysicsCoroutine != null)
            {
                StopCoroutine(m_PhysicsCoroutine);
                m_PhysicsCoroutine = null;
            }
            RemoveFromActiveBrains();
        }

        private void OnDestroy()
        {
            RemoveFromActiveBrains();
            ResetState();
            m_OutputCamera = null;
            m_BlendPool.Clear();
            m_NestedPool.Clear();
        }

        private void RemoveFromActiveBrains()
        {
            for (int i = s_ActiveBrains.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(s_ActiveBrains[i], this) || s_ActiveBrains[i] == null)
                    s_ActiveBrains.RemoveAt(i);
            }
        }

        public void ResetState()
        {
            ReleaseNestedSources(m_ActiveBlend);
            m_ActiveBlend.ClearBlend();
            m_IsBlending = false;
            m_ActiveCamera = null;
            m_Overrides.Clear();
            m_HasActiveOverride = false;
            m_OverrideCamA = null;
            m_OverrideCamB = null;
            m_CurrentState = CameraState.Default;
            m_OutputTransform = null;
            m_HasPushedLens = false;
        }

        private static bool TargetNeedsFixedUpdate(Transform target)
        {
            return UpdateTracker.GetPreferredUpdate(target) == UpdateTracker.UpdateClock.Fixed;
        }

        private bool UsesFixedClock(CinemachineVirtualCameraBase vcam)
        {
            return UpdateMethod == UpdateMethods.FixedUpdate
                || (UpdateMethod == UpdateMethods.SmartUpdate && vcam != null
                    && (TargetNeedsFixedUpdate(vcam.Follow) || TargetNeedsFixedUpdate(vcam.LookAt)));
        }

        private void UpdateVirtualCamerasForClock(bool isFixedUpdate, int frameId, float deltaTime)
        {
            Vector3 up = DefaultWorldUp;
            var prevBrain = CinemachineCore.s_CurrentUpdatingBrain;
            CinemachineCore.s_CurrentUpdatingBrain = this;
            CinemachineCore.BeginManualUpdate(frameId, deltaTime, IgnoreTimeScale,
                out bool prevHasFrame, out int prevFrame, out float prevDelta, out bool prevIgnore);
            try
            {
                // Solo cameras bypass channels and may be outside the virtual camera registry.
                var solo = m_Overrides.Count == 0 ? GetSoloCamera() : null;
                if (solo != null && (deltaTime < 0f || UsesFixedClock(solo as CinemachineVirtualCameraBase) == isFixedUpdate))
                    solo.UpdateCameraState(up, deltaTime);

                int count = CinemachineCore.VirtualCameraCount;
                if (count > 0)
                {
                    // The first shot is not live yet. It must still sample its target on
                    // the configured clock even if its standby mode is Never.
                    var pending = m_ActiveCamera == null && m_Overrides.Count == 0 && solo == null
                        ? TopCameraFromPriorityQueue() : null;
                    bool didRoundRobin = false;
                    ref int cursor = ref (isFixedUpdate ? ref m_FixedRoundRobinIndex : ref m_LateRoundRobinIndex);
                    int start = cursor % count;
                    for (int offset = 0; offset < count; offset++)
                    {
                        int idx = (start + offset) % count;
                        var vcam = CinemachineCore.GetVirtualCamera(idx);
                        if (vcam == null || !vcam.m_IsActiveAndEnabled)
                            continue;
                        if (ReferenceEquals(vcam, solo) || !IsValidChannel(vcam))
                            continue;
                        if (deltaTime >= 0f && UsesFixedClock(vcam) != isFixedUpdate)
                            continue;

                        if (ReferenceEquals(vcam, pending) || IsLiveChild(vcam)
                            || vcam.StandbyUpdate == CinemachineVirtualCameraBase.StandbyUpdateMode.Always)
                        {
                            vcam.UpdateCameraState(up, deltaTime);
                        }
                        else if (!didRoundRobin && vcam.StandbyUpdate == CinemachineVirtualCameraBase.StandbyUpdateMode.RoundRobin)
                        {
                            vcam.UpdateCameraState(up, deltaTime);
                            cursor = (idx + 1) % count;
                            didRoundRobin = true;
                        }
                    }
                }
            }
            finally
            {
                CinemachineCore.EndManualUpdate(prevHasFrame, prevFrame, prevDelta, prevIgnore);
                CinemachineCore.s_CurrentUpdatingBrain = prevBrain;
            }
        }

        private System.Collections.IEnumerator AfterPhysics()
        {
            while (true)
            {
                yield return m_WaitForFixedUpdate;
                DoFixedUpdate();
            }
        }

        private void DoFixedUpdate()
        {
            if (UpdateMethod == UpdateMethods.ManualUpdate)
                return;

            if (UpdateMethod == UpdateMethods.SmartUpdate)
                UpdateTracker.OnUpdate(UpdateTracker.UpdateClock.Fixed);

            float dt = IgnoreTimeScale ? Time.fixedUnscaledDeltaTime : Time.fixedDeltaTime;
            int fixedFrameId = -(++m_FixedStepCounter);

            if (UpdateMethod == UpdateMethods.FixedUpdate || UpdateMethod == UpdateMethods.SmartUpdate)
                UpdateVirtualCamerasForClock(true, fixedFrameId, dt);

            if (BlendUpdateMethod == BrainUpdateMethods.FixedUpdate)
                DoUpdate(fixedFrameId, dt, DefaultWorldUp, updateAllCameras: false);
        }

        private void LateUpdate()
        {
            if (UpdateMethod == UpdateMethods.ManualUpdate)
                return;

            if (UpdateMethod == UpdateMethods.SmartUpdate)
                UpdateTracker.OnUpdate(UpdateTracker.UpdateClock.Late);

            float dt = IgnoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
            int frameId = Time.frameCount;

            if (UpdateMethod == UpdateMethods.LateUpdate || UpdateMethod == UpdateMethods.SmartUpdate)
                UpdateVirtualCamerasForClock(false, frameId, dt);

            if (BlendUpdateMethod == BrainUpdateMethods.LateUpdate)
                DoUpdate(frameId, dt, DefaultWorldUp, updateAllCameras: false);
        }

        public void ManualUpdate()
        {
            float dt = CinemachineCore.UniformDeltaTimeOverride >= 0f
                ? CinemachineCore.UniformDeltaTimeOverride
                : (IgnoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime);
            DoUpdate(Time.frameCount, dt);
        }

        public void ManualUpdate(int currentFrame, float deltaTime)
        {
            DoUpdate(currentFrame, deltaTime);
        }

        public void UpdateCameraState(Vector3 up, float deltaTime)
        {
            DoUpdate(CinemachineCore.CurrentUpdateFrame, deltaTime, up);
        }

        public void OnCameraActivated(ICinemachineCamera.ActivationEventParams evt) { }

        public bool IsValidChannel(CinemachineVirtualCameraBase vcam)
        {
            return vcam != null && (((int)ChannelMask & (int)vcam.OutputChannel) != 0);
        }

        public bool IsLiveChild(ICinemachineCamera cam, bool dominantChildOnly = false)
        {
            if (cam == null)
                return false;
            if (m_HasActiveOverride)
            {
                if (ReferenceEquals(cam, m_OverrideCamB)) return true;
                if (!dominantChildOnly && ReferenceEquals(cam, m_OverrideCamA)) return true;
                return false;
            }
            if (ReferenceEquals(cam, m_ActiveCamera))
                return true;
            if (!dominantChildOnly && m_IsBlending && m_ActiveBlend.Uses(cam))
                return true;
            return false;
        }

        public bool IsLiveInBlend(ICinemachineCamera cam)
        {
            if (cam == null || !m_IsBlending)
                return false;
            if (ReferenceEquals(m_ActiveBlend.CamA, cam))
                return true;
            if (m_ActiveBlend.CamA is NestedBlendSource nbs && nbs.Blend != null && nbs.Blend.Uses(cam))
                return true;
            return false;
        }

        public int SetCameraOverride(
            int overrideId, int priority,
            ICinemachineCamera camA, ICinemachineCamera camB,
            float weightB, float deltaTime)
        {
            if (overrideId < 0)
                overrideId = m_NextOverrideId++;

            for (int i = 0; i < m_Overrides.Count; i++)
            {
                if (m_Overrides[i].Id == overrideId)
                {
                    m_Overrides[i] = new OverrideEntry
                    {
                        Id = overrideId,
                        Priority = priority,
                        CamA = camA,
                        CamB = camB,
                        WeightB = Mathf.Clamp01(weightB),
                        DeltaTime = deltaTime,
                    };
                    return overrideId;
                }
            }

            m_Overrides.Add(new OverrideEntry
            {
                Id = overrideId,
                Priority = priority,
                CamA = camA,
                CamB = camB,
                WeightB = Mathf.Clamp01(weightB),
                DeltaTime = deltaTime,
            });
            return overrideId;
        }

        public void ReleaseCameraOverride(int overrideId)
        {
            for (int i = m_Overrides.Count - 1; i >= 0; i--)
            {
                if (m_Overrides[i].Id == overrideId)
                {
                    m_Overrides.RemoveAt(i);
                    break;
                }
            }
            if (m_Overrides.Count == 0)
            {
                m_HasActiveOverride = false;
                m_OverrideCamA = null;
                m_OverrideCamB = null;
            }
        }

        protected virtual ICinemachineCamera TopCameraFromPriorityQueue()
        {
            int count = CinemachineCore.VirtualCameraCount;
            CinemachineVirtualCameraBase best = null;
            int bestPriority = int.MinValue;
            long bestSeq = long.MinValue;
            int channelMask = (int)ChannelMask;

            for (int i = 0; i < count; i++)
            {
                var vcam = CinemachineCore.GetVirtualCamera(i);
                if (ReferenceEquals(vcam, null))
                    continue;

                // Pure-managed fast reject before any native/Unity checks
                int prio = vcam.Priority.Value;
                if (best != null && (prio < bestPriority || (prio == bestPriority && vcam.m_ActivationSequence <= bestSeq)))
                    continue;
                if ((channelMask & (int)vcam.OutputChannel) == 0)
                    continue;
                if (vcam.ParentCamera != null)
                    continue;
                if (!vcam.m_IsActiveAndEnabled)
                    continue;

                best = vcam;
                bestPriority = prio;
                bestSeq = vcam.m_ActivationSequence;
            }
            return best;
        }

        private ICinemachineCamera GetSoloCamera()
        {
            var solo = CinemachineCore.SoloCamera;
            return solo != null && !ReferenceEquals(solo, this) && solo.IsValid ? solo : null;
        }

        private void DoUpdate(int currentFrame, float deltaTime)
        {
            DoUpdate(currentFrame, deltaTime, DefaultWorldUp, updateAllCameras: true);
        }

        private void DoUpdate(int currentFrame, float deltaTime, Vector3 worldUp, bool updateAllCameras = true)
        {
            var prevBrain = CinemachineCore.s_CurrentUpdatingBrain;
            CinemachineCore.s_CurrentUpdatingBrain = this;
            CinemachineCore.BeginManualUpdate(currentFrame, deltaTime, IgnoreTimeScale,
                out bool prevHasFrame, out int prevFrame, out float prevDelta, out bool prevIgnore);
            try
            {
                // 1. Check override stack first (highest priority wins)
                if (m_Overrides.Count > 0)
                {
                    int bestIdx = 0;
                    for (int i = 1; i < m_Overrides.Count; i++)
                    {
                        if (m_Overrides[i].Priority >= m_Overrides[bestIdx].Priority)
                            bestIdx = i;
                    }
                    OverrideEntry ov = m_Overrides[bestIdx];
                    m_HasActiveOverride = true;
                    m_OverrideCamA = ov.CamA;
                    m_OverrideCamB = ov.CamB;

                    float ovDt = ov.DeltaTime >= 0f ? ov.DeltaTime : deltaTime;
                    bool validA = ov.CamA != null && ov.CamA.IsValid;
                    bool validB = ov.CamB != null && ov.CamB.IsValid;
                    if (validA) ov.CamA.UpdateCameraState(worldUp, ovDt);
                    if (validB) ov.CamB.UpdateCameraState(worldUp, ovDt);

                    if (validA && validB)
                    {
                        CameraState sA = ov.CamA.State;
                        CameraState sB = ov.CamB.State;
                        m_CurrentState = CameraState.Lerp(in sA, in sB, ov.WeightB);
                    }
                    else if (validB)
                    {
                        m_CurrentState = ov.CamB.State;
                    }
                    else if (validA)
                    {
                        m_CurrentState = ov.CamA.State;
                    }
                    PushStateToUnityCamera(in m_CurrentState);
                    CinemachineCore.CameraUpdatedEvent?.Invoke(this);
                    return;
                }

                m_HasActiveOverride = false;
                m_OverrideCamA = null;
                m_OverrideCamB = null;

                // 2. Determine target active virtual camera (Solo overrides queue)
                var solo = GetSoloCamera();
                bool isSolo = solo != null;
                ICinemachineCamera nextCam = solo ?? TopCameraFromPriorityQueue();

                // Clean up destroyed active camera reference
                if (m_ActiveCamera != null && !m_ActiveCamera.IsValid)
                    m_ActiveCamera = null;

                // 3. Process camera switch / blending
                if (!ReferenceEquals(nextCam, m_ActiveCamera))
                {
                    ICinemachineCamera prevCam = m_ActiveCamera;
                    if (nextCam == null)
                    {
                        if (m_IsBlending)
                        {
                            FinishBlendNotifyDeactivated();
                        }
                        else if (prevCam != null)
                        {
                            CinemachineCore.CameraDeactivatedEvent?.Invoke(this, prevCam);
                        }
                        m_ActiveCamera = null;
                    }
                    else
                    {
                        CinemachineBlendDefinition blendDef = isSolo || prevCam == null
                            ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f)
                            : CinemachineBlenderSettings.LookupBlend(prevCam, nextCam, DefaultBlend, CustomBlends, this);

                        float duration = blendDef.BlendTime;
                        bool isCut = prevCam == null || duration <= 0.0001f || isSolo;

                        if (isCut)
                        {
                            if (m_IsBlending)
                            {
                                ICinemachineCamera oldOut = m_ActiveBlend.CamA;
                                ICinemachineCamera oldIn = m_ActiveBlend.CamB;
                                m_IsBlending = false;
                                m_ActiveBlend.ClearBlend();
                                CinemachineCore.BlendFinishedEvent?.Invoke(this, oldIn);
                                NotifyDeactivatedRecursive(oldOut, nextCam);
                                ReleaseNestedSource(oldOut);
                            }

                            if (nextCam is CinemachineVirtualCameraBase nextVcam)
                                nextVcam.OnTransitionFromCamera(prevCam, worldUp, deltaTime);

                            m_ActiveCamera = nextCam;

                            var evt = new ICinemachineCamera.ActivationEventParams
                            {
                                Origin = this,
                                IncomingCamera = nextCam,
                                OutgoingCamera = prevCam,
                                IsCut = true,
                            };
                            nextCam.OnCameraActivated(evt);
                            CinemachineCore.CameraActivatedEvent?.Invoke(evt);
                            if (prevCam != null)
                                CinemachineCore.CameraDeactivatedEvent?.Invoke(this, prevCam);
#if CINEMACHINE_URP
                            // URP consumes this request at render time. Never clear another
                            // system's request or invalidate history on ordinary lens updates.
                            var output = OutputCamera;
                            if (output != null && output.TryGetComponent<UniversalAdditionalCameraData>(out var data))
                                data.resetHistory = true;
#endif
                        }
                        else
                        {
                            // Start or nest smooth blend
                            ICinemachineCamera outgoing;
                            if (m_IsBlending && !m_ActiveBlend.IsComplete)
                            {
                                if (ReferenceEquals(nextCam, m_ActiveBlend.CamA))
                                {
                                    // Reversing back to CamA: scale remaining duration proportionally
                                    duration *= Mathf.Clamp01(m_ActiveBlend.BlendWeight);
                                }
                                CinemachineBlend nestedBlend = RentBlend();
                                nestedBlend.CopyFrom(m_ActiveBlend);
                                NestedBlendSource nbs = RentNested(nestedBlend);
                                outgoing = nbs;
                            }
                            else
                            {
                                outgoing = prevCam;
                            }

                            if (nextCam is CinemachineVirtualCameraBase nextVcam)
                                nextVcam.OnTransitionFromCamera(outgoing, worldUp, deltaTime);

                            m_ActiveBlend.CamA = outgoing;
                            m_ActiveBlend.CamB = nextCam;
                            m_ActiveBlend.BlendCurve = blendDef.BlendCurve;
                            m_ActiveBlend.Duration = Mathf.Max(0.0001f, duration);
                            m_ActiveBlend.TimeInBlend = 0f;
                            m_ActiveBlend.CustomBlender = CinemachineCore.GetCustomBlender != null
                                ? CinemachineCore.GetCustomBlender(outgoing, nextCam)
                                : null;
                            m_IsBlending = true;
                            m_ActiveCamera = nextCam;

                            CinemachineCore.BlendCreatedEvent?.Invoke(new CinemachineCore.BlendEventParams
                            {
                                Origin = this,
                                Blend = m_ActiveBlend,
                            });

                            var evt = new ICinemachineCamera.ActivationEventParams
                            {
                                Origin = this,
                                IncomingCamera = nextCam,
                                OutgoingCamera = outgoing,
                                IsCut = false,
                            };
                            nextCam.OnCameraActivated(evt);
                            CinemachineCore.CameraActivatedEvent?.Invoke(evt);
                        }
                    }
                }

                // 4. Advance active blend or update single active camera
                if (m_IsBlending)
                {
                    if (deltaTime > 0f)
                        m_ActiveBlend.TimeInBlend += deltaTime;
                    if (updateAllCameras)
                        m_ActiveBlend.UpdateCameraState(worldUp, deltaTime);
                    else
                        m_ActiveBlend.EvaluateStateWithoutUpdatingCameras(worldUp, deltaTime);
                    m_CurrentState = m_ActiveBlend.State;

                    if (m_ActiveBlend.IsComplete)
                    {
                        FinishBlendNotifyDeactivated();
                    }
                }
                else if (m_ActiveCamera != null && m_ActiveCamera.IsValid)
                {
                    if (updateAllCameras || (m_ActiveCamera is CinemachineVirtualCameraBase vcamInit && !vcamInit.PreviousStateIsValid))
                        m_ActiveCamera.UpdateCameraState(worldUp, deltaTime);
                    m_CurrentState = m_ActiveCamera.State;
                }

                // 5. Standby cameras (in manual mode; clock-driven updates handle standby in their respective clock)
                if (updateAllCameras)
                    CinemachineCore.UpdateStandbyCameras(worldUp, deltaTime);

                // 6. Push state to OutputCamera & notify listeners
                if (m_ActiveCamera != null && m_ActiveCamera.IsValid)
                    PushStateToUnityCamera(in m_CurrentState);

                CinemachineCore.CameraUpdatedEvent?.Invoke(this);
            }
            finally
            {
                CinemachineCore.EndManualUpdate(prevHasFrame, prevFrame, prevDelta, prevIgnore);
                CinemachineCore.s_CurrentUpdatingBrain = prevBrain;
            }
        }

        private void FinishBlendNotifyDeactivated()
        {
            ICinemachineCamera outgoing = m_ActiveBlend.CamA;
            ICinemachineCamera incoming = m_ActiveBlend.CamB;
            m_IsBlending = false;
            m_ActiveBlend.ClearBlend();
            CinemachineCore.BlendFinishedEvent?.Invoke(this, incoming);
            NotifyDeactivatedRecursive(outgoing, incoming);
            ReleaseNestedSource(outgoing);
        }

        private void NotifyDeactivatedRecursive(ICinemachineCamera cam, ICinemachineCamera exclude)
        {
            if (cam == null)
                return;
            if (cam is NestedBlendSource nbs && nbs.Blend != null)
            {
                NotifyDeactivatedRecursive(nbs.Blend.CamA, exclude);
                NotifyDeactivatedRecursive(nbs.Blend.CamB, exclude);
                return;
            }
            if (!ReferenceEquals(cam, exclude))
                CinemachineCore.CameraDeactivatedEvent?.Invoke(this, cam);
        }

        private CinemachineBlend RentBlend()
        {
            return m_BlendPool.Count > 0 ? m_BlendPool.Pop() : new CinemachineBlend();
        }

        private NestedBlendSource RentNested(CinemachineBlend b)
        {
            if (m_NestedPool.Count > 0)
            {
                var n = m_NestedPool.Pop();
                n.SetBlend(b);
                return n;
            }
            return new NestedBlendSource(b);
        }

        private void ReleaseNestedSources(CinemachineBlend blend)
        {
            if (blend == null)
                return;
            ReleaseNestedSource(blend.CamA);
            ReleaseNestedSource(blend.CamB);
        }

        private void ReleaseNestedSource(ICinemachineCamera cam)
        {
            if (cam is NestedBlendSource nbs)
            {
                var inner = nbs.Blend;
                if (inner != null)
                {
                    ReleaseNestedSources(inner);
                    inner.ClearBlend();
                    if (m_BlendPool.Count < 8)
                        m_BlendPool.Push(inner);
                }
                nbs.SetBlend(null);
                if (m_NestedPool.Count < 8)
                    m_NestedPool.Push(nbs);
            }
        }

        private void PushStateToUnityCamera(in CameraState state)
        {
            Camera cam = OutputCamera;
            Transform tf = m_OutputTransform;
            if (tf == null)
            {
                var co = ControlledObject;
                tf = cam != null ? cam.transform : (co != null ? co.transform : null);
                m_OutputTransform = tf;
            }
            if (tf == null)
                return;

            bool writePos = (state.BlendHint & CameraState.BlendHints.NoPosition) == 0;
            bool writeRot = (state.BlendHint & CameraState.BlendHints.NoOrientation) == 0;
            if (writePos && writeRot)
                tf.SetPositionAndRotation(state.GetFinalPosition(), state.GetFinalOrientation());
            else if (writePos)
                tf.position = state.GetFinalPosition();
            else if (writeRot)
                tf.rotation = state.GetFinalOrientation();

            if (cam == null || (state.BlendHint & CameraState.BlendHints.NoLens) != 0)
                return;

            LensSettings lens = state.Lens;
            if (m_HasPushedLens && LensSettings.AreEqual(ref lens, ref m_LastPushedLens) && !LensModeOverride.Enabled)
                return;

            m_LastPushedLens = lens;
            m_HasPushedLens = true;

            cam.nearClipPlane = lens.NearClipPlane;
            cam.farClipPlane = lens.FarClipPlane;

            LensSettings.OverrideModes effectiveMode = lens.ModeOverride;
            if (LensModeOverride.Enabled && effectiveMode == LensSettings.OverrideModes.None)
                effectiveMode = LensModeOverride.DefaultMode;

            if (LensModeOverride.Enabled && effectiveMode != LensSettings.OverrideModes.None)
            {
                if (effectiveMode == LensSettings.OverrideModes.Orthographic)
                {
                    cam.orthographic = true;
                    cam.usePhysicalProperties = false;
                }
                else if (effectiveMode == LensSettings.OverrideModes.Perspective)
                {
                    cam.orthographic = false;
                    cam.usePhysicalProperties = false;
                }
                else if (effectiveMode == LensSettings.OverrideModes.Physical)
                {
                    cam.orthographic = false;
                    cam.usePhysicalProperties = true;
                }
            }

            if (cam.orthographic)
            {
                cam.orthographicSize = lens.OrthographicSize;
            }
            else if (cam.usePhysicalProperties)
            {
                var p = lens.PhysicalProperties;
                cam.gateFit = p.GateFit;
                cam.sensorSize = p.SensorSize;
                cam.lensShift = p.LensShift;
                cam.focusDistance = p.FocusDistance;
                cam.iso = p.Iso;
                cam.shutterSpeed = p.ShutterSpeed;
                cam.aperture = p.Aperture;
                cam.bladeCount = p.BladeCount;
                cam.curvature = p.Curvature;
                cam.barrelClipping = p.BarrelClipping;
                cam.anamorphism = p.Anamorphism;
                if (p.SensorSize.y > 0.0001f && lens.FieldOfView > 0.01f && lens.FieldOfView < 179.9f)
                {
                    float tanHalf = Mathf.Tan(lens.FieldOfView * 0.5f * Mathf.Deg2Rad);
                    if (tanHalf > 1e-6f)
                        cam.focalLength = p.SensorSize.y / (2f * tanHalf);
                }
            }
            else
            {
                cam.fieldOfView = lens.FieldOfView;
            }
        }
    }
}
