// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections.Generic;
using Cinemachine.Utility;
using UnityEngine;
using UnityEngine.Serialization;

namespace Cinemachine
{
    [SaveDuringPlay]
    public abstract class CinemachineVirtualCameraBase : MonoBehaviour, ICinemachineCamera, ISerializationCallbackReceiver
    {
        public enum StandbyUpdateMode
        {
            Never = 0,
            Always = 1,
            RoundRobin = 2
        }

        public enum BlendHint
        {
            None = 0,
            SphericalPosition = 1,
            CylindricalPosition = 2,
            ScreenSpaceAimWhenTargetsDiffer = 3
        }

        [Serializable]
        public struct TransitionParams
        {
            [Tooltip("Hint for blending positions to and from this virtual camera")]
            [FormerlySerializedAs("m_PositionBlending")]
            public BlendHint m_BlendHint;

            [Tooltip("When this camera goes Live, attempt to force the position to be the same as the current position of the Unity Camera")]
            public bool m_InheritPosition;

            [Tooltip("This event fires when the virtual camera goes Live")]
            public CinemachineBrain.VcamActivatedEvent m_OnCameraLive;
        }

        [HideInInspector]
        [SerializeField]
        [NoSaveDuringPlay]
        public string[] m_ExcludedPropertiesInInspector = new string[] { "m_Script" };

        [HideInInspector]
        [SerializeField]
        [NoSaveDuringPlay]
        public CinemachineCore.Stage[] m_LockStageInInspector;

        [NoSaveDuringPlay]
        [Tooltip("The priority will determine which camera becomes active based on the state of other cameras and this camera. Higher numbers have greater priority.")]
        public int m_Priority = 10;

        [Tooltip("When the virtual camera is not live, this is how often the virtual camera will be updated. Set this to tune for performance. Most of the time Never is fine, unless the virtual camera is doing shot evaluation.")]
        public StandbyUpdateMode m_StandbyUpdate = StandbyUpdateMode.RoundRobin;

        [HideInInspector]
        [SerializeField]
        private int m_StreamingVersion;

        [NonSerialized]
        public float FollowTargetAttachment = 1f;

        [NonSerialized]
        public float LookAtTargetAttachment = 1f;

        private int m_QueuePriority = int.MaxValue;
        private List<CinemachineExtension> mExtensions;
        private bool mSlaveStatusUpdated;
        private CinemachineVirtualCameraBase m_parentVcam;

        private Transform m_CachedFollowTarget;
        private CinemachineVirtualCameraBase m_CachedFollowTargetVcam;
        private ICinemachineTargetGroup m_CachedFollowTargetGroup;
        private Transform m_CachedLookAtTarget;
        private CinemachineVirtualCameraBase m_CachedLookAtTargetVcam;
        private ICinemachineTargetGroup m_CachedLookAtTargetGroup;

        public int ValidatingStreamVersion
        {
            get => m_StreamingVersion;
            private set => m_StreamingVersion = value;
        }

        public virtual float GetMaxDampTime()
        {
            float maxDamp = 0f;
            if (mExtensions != null)
            {
                for (int i = 0; i < mExtensions.Count; ++i)
                {
                    if (mExtensions[i] != null && mExtensions[i].enabled)
                        maxDamp = Mathf.Max(maxDamp, mExtensions[i].GetMaxDampTime());
                }
            }
            return maxDamp;
        }

        public float DetachedFollowTargetDamp(float initial, float dampTime, float deltaTime)
        {
            dampTime = Mathf.Lerp(Mathf.Max(1f, dampTime), dampTime, FollowTargetAttachment);
            deltaTime = Mathf.Lerp(0f, deltaTime, FollowTargetAttachment);
            return Damper.Damp(initial, dampTime, deltaTime);
        }

        public Vector3 DetachedFollowTargetDamp(Vector3 initial, Vector3 dampTime, float deltaTime)
        {
            dampTime = Vector3.Lerp(Vector3.Max(Vector3.one, dampTime), dampTime, FollowTargetAttachment);
            deltaTime = Mathf.Lerp(0f, deltaTime, FollowTargetAttachment);
            return Damper.Damp(initial, dampTime, deltaTime);
        }

        public Vector3 DetachedFollowTargetDamp(Vector3 initial, float dampTime, float deltaTime)
        {
            dampTime = Mathf.Lerp(Mathf.Max(1f, dampTime), dampTime, FollowTargetAttachment);
            deltaTime = Mathf.Lerp(0f, deltaTime, FollowTargetAttachment);
            return Damper.Damp(initial, dampTime, deltaTime);
        }

        public float DetachedLookAtTargetDamp(float initial, float dampTime, float deltaTime)
        {
            dampTime = Mathf.Lerp(Mathf.Max(1f, dampTime), dampTime, LookAtTargetAttachment);
            deltaTime = Mathf.Lerp(0f, deltaTime, LookAtTargetAttachment);
            return Damper.Damp(initial, dampTime, deltaTime);
        }

        public Vector3 DetachedLookAtTargetDamp(Vector3 initial, Vector3 dampTime, float deltaTime)
        {
            dampTime = Vector3.Lerp(Vector3.Max(Vector3.one, dampTime), dampTime, LookAtTargetAttachment);
            deltaTime = Mathf.Lerp(0f, deltaTime, LookAtTargetAttachment);
            return Damper.Damp(initial, dampTime, deltaTime);
        }

        public Vector3 DetachedLookAtTargetDamp(Vector3 initial, float dampTime, float deltaTime)
        {
            dampTime = Mathf.Lerp(Mathf.Max(1f, dampTime), dampTime, LookAtTargetAttachment);
            deltaTime = Mathf.Lerp(0f, deltaTime, LookAtTargetAttachment);
            return Damper.Damp(initial, dampTime, deltaTime);
        }

        public virtual void AddExtension(CinemachineExtension extension)
        {
            if (extension == null)
                return;
            if (mExtensions == null)
                mExtensions = new List<CinemachineExtension>(2);
            else
                mExtensions.Remove(extension);
            mExtensions.Add(extension);
        }

        public virtual void RemoveExtension(CinemachineExtension extension)
        {
            if (mExtensions != null)
                mExtensions.Remove(extension);
        }

        protected void InvokePostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage,
            ref CameraState newState, float deltaTime)
        {
            if (mExtensions != null)
            {
                for (int i = 0; i < mExtensions.Count; ++i)
                {
                    CinemachineExtension e = mExtensions[i];
                    if (e == null)
                    {
                        mExtensions.RemoveAt(i);
                        --i;
                    }
                    else if (e.enabled)
                    {
                        e.InvokePostPipelineStageCallback(vcam, stage, ref newState, deltaTime);
                    }
                }
            }
            CinemachineVirtualCameraBase parent = ParentCamera as CinemachineVirtualCameraBase;
            if (parent != null)
                parent.InvokePostPipelineStageCallback(vcam, stage, ref newState, deltaTime);
        }

        protected void InvokePrePipelineMutateCameraStateCallback(
            CinemachineVirtualCameraBase vcam, ref CameraState newState, float deltaTime)
        {
            if (mExtensions != null)
            {
                for (int i = 0; i < mExtensions.Count; ++i)
                {
                    CinemachineExtension e = mExtensions[i];
                    if (e == null)
                    {
                        mExtensions.RemoveAt(i);
                        --i;
                    }
                    else if (e.enabled)
                    {
                        e.PrePipelineMutateCameraStateCallback(vcam, ref newState, deltaTime);
                    }
                }
            }
            CinemachineVirtualCameraBase parent = ParentCamera as CinemachineVirtualCameraBase;
            if (parent != null)
                parent.InvokePrePipelineMutateCameraStateCallback(vcam, ref newState, deltaTime);
        }

        protected bool InvokeOnTransitionInExtensions(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            bool handled = false;
            if (mExtensions != null)
            {
                for (int i = 0; i < mExtensions.Count; ++i)
                {
                    CinemachineExtension e = mExtensions[i];
                    if (e == null)
                    {
                        mExtensions.RemoveAt(i);
                        --i;
                    }
                    else if (e.enabled && e.OnTransitionFromCamera(fromCam, worldUp, deltaTime))
                    {
                        handled = true;
                    }
                }
            }
            return handled;
        }

        public string Name => name;

        public virtual string Description => "";

        public int Priority
        {
            get => m_Priority;
            set
            {
                if (m_Priority != value)
                {
                    m_Priority = value;
                    if (isActiveAndEnabled && ParentCamera == null)
                    {
                        m_QueuePriority = m_Priority;
                        CinemachineCore.Instance.AddActiveCamera(this);
                    }
                }
            }
        }

        protected void ApplyPositionBlendMethod(ref CameraState state, BlendHint hint)
        {
            switch (hint)
            {
                case BlendHint.SphericalPosition:
                    state.BlendHint |= CameraState.BlendHintValue.SphericalPositionBlend;
                    break;
                case BlendHint.CylindricalPosition:
                    state.BlendHint |= CameraState.BlendHintValue.CylindricalPositionBlend;
                    break;
                case BlendHint.ScreenSpaceAimWhenTargetsDiffer:
                    state.BlendHint |= CameraState.BlendHintValue.RadialAimBlend;
                    break;
            }
        }

        public GameObject VirtualCameraGameObject => this == null ? null : gameObject;

        public bool IsValid => !(this == null);

        public abstract CameraState State { get; }

        public ICinemachineCamera ParentCamera
        {
            get
            {
                if (!mSlaveStatusUpdated || !Application.isPlaying)
                    UpdateSlaveStatus();
                return m_parentVcam;
            }
        }

        public virtual bool IsLiveChild(ICinemachineCamera vcam, bool dominantChildOnly = false)
        {
            return false;
        }

        public abstract Transform LookAt { get; set; }
        public abstract Transform Follow { get; set; }

        public virtual bool PreviousStateIsValid { get; set; }

        public void UpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            CinemachineCore.Instance.UpdateVirtualCamera(this, worldUp, deltaTime);
        }

        public abstract void InternalUpdateCameraState(Vector3 worldUp, float deltaTime);

        public virtual void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            if (!gameObject.activeInHierarchy)
                PreviousStateIsValid = false;
        }

        protected virtual void OnDestroy()
        {
            CinemachineCore.Instance.CameraDestroyed(this);
        }

        protected virtual void OnTransformParentChanged()
        {
            UpdateSlaveStatus();
            UpdateVcamPoolStatus();
        }

        protected virtual void Start()
        {
        }

        internal virtual bool RequiresUserInput()
        {
            if (mExtensions != null)
            {
                for (int i = 0; i < mExtensions.Count; ++i)
                    if (mExtensions[i] != null && mExtensions[i].enabled && mExtensions[i].RequiresUserInput)
                        return true;
            }
            return false;
        }

        public AxisState.IInputAxisProvider GetInputAxisProvider()
        {
            var components = GetComponentsInChildren<MonoBehaviour>();
            for (int i = 0; i < components.Length; ++i)
            {
                if (components[i] is AxisState.IInputAxisProvider provider)
                    return provider;
            }
            return null;
        }

        protected virtual void OnValidate()
        {
            UpdateVcamPoolStatus();
        }

        protected virtual void OnEnable()
        {
            UpdateSlaveStatus();
            UpdateVcamPoolStatus();
            if (!CinemachineCore.Instance.IsLive(this))
                PreviousStateIsValid = false;
        }

        protected virtual void OnDisable()
        {
            UpdateVcamPoolStatus();
        }

        protected virtual void Update()
        {
            if (m_Priority != m_QueuePriority)
                UpdateVcamPoolStatus();
        }

        private void UpdateSlaveStatus()
        {
            mSlaveStatusUpdated = true;
            m_parentVcam = null;
            Transform p = transform.parent;
            if (p != null)
                m_parentVcam = p.GetComponent<CinemachineVirtualCameraBase>();
        }

        public Transform ResolveLookAt(Transform localLookAt)
        {
            Transform lookAt = localLookAt;
            if (lookAt == null && ParentCamera != null)
                lookAt = ParentCamera.LookAt;
            return lookAt;
        }

        public Transform ResolveFollow(Transform localFollow)
        {
            Transform follow = localFollow;
            if (follow == null && ParentCamera != null)
                follow = ParentCamera.Follow;
            return follow;
        }

        private void UpdateVcamPoolStatus()
        {
            m_QueuePriority = m_Priority;
            if (isActiveAndEnabled && ParentCamera == null)
                CinemachineCore.Instance.CameraEnabled(this);
            else
                CinemachineCore.Instance.CameraDisabled(this);
        }

        public void MoveToTopOfPrioritySubqueue()
        {
            if (isActiveAndEnabled && ParentCamera == null)
                CinemachineCore.Instance.MoveToTopOfPrioritySubqueue(this);
        }

        public virtual void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            if (mExtensions != null)
            {
                for (int i = 0; i < mExtensions.Count; ++i)
                    if (mExtensions[i] != null && mExtensions[i].enabled)
                        mExtensions[i].OnTargetObjectWarped(target, positionDelta);
            }
        }

        public virtual void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            if (mExtensions != null)
            {
                for (int i = 0; i < mExtensions.Count; ++i)
                    if (mExtensions[i] != null && mExtensions[i].enabled)
                        mExtensions[i].ForceCameraPosition(pos, rot);
            }
        }

        protected CinemachineBlend CreateBlend(
            ICinemachineCamera camA, ICinemachineCamera camB,
            CinemachineBlendDefinition blendDef, CinemachineBlend activeBlend)
        {
            if (blendDef.BlendCurve == null || blendDef.BlendTime <= 0f || (camA == null && camB == null))
                return null;

            if (activeBlend != null)
            {
                if (activeBlend != null && activeBlend.CamA == camB && activeBlend.CamB == camA && activeBlend.Duration <= blendDef.BlendTime)
                {
                    blendDef.m_Time = activeBlend.TimeInBlend;
                }
                camA = new BlendSourceVirtualCamera(activeBlend);
            }
            if (camA == null)
                camA = new StaticPointVirtualCamera(State, "(none)");

            return new CinemachineBlend(camA, camB, blendDef.BlendCurve, blendDef.BlendTime, 0f);
        }

        protected CameraState PullStateFromVirtualCamera(Vector3 worldUp, ref LensSettings lens)
        {
            CameraState state = CameraState.Default;
            state.RawPosition = TargetPositionCache.GetTargetPosition(transform);
            state.RawOrientation = TargetPositionCache.GetTargetRotation(transform);
            state.ReferenceUp = worldUp;

            CinemachineBrain brain = CinemachineCore.Instance.FindPotentialTargetBrain(this);
            if (brain != null && brain.OutputCamera != null)
                lens.SnapshotCameraReadOnlyProperties(brain.OutputCamera);

            state.Lens = lens;
            return state;
        }

        public bool FollowTargetChanged { get; private set; }
        public bool LookAtTargetChanged { get; private set; }

        protected void UpdateTargetCache()
        {
            Transform target = ResolveFollow(Follow);
            FollowTargetChanged = target != m_CachedFollowTarget;
            if (FollowTargetChanged)
            {
                m_CachedFollowTarget = target;
                m_CachedFollowTargetVcam = null;
                m_CachedFollowTargetGroup = null;
                if (m_CachedFollowTarget != null)
                {
                    m_CachedFollowTarget.TryGetComponent(out m_CachedFollowTargetVcam);
                    m_CachedFollowTarget.TryGetComponent(out m_CachedFollowTargetGroup);
                }
            }

            target = ResolveLookAt(LookAt);
            LookAtTargetChanged = target != m_CachedLookAtTarget;
            if (LookAtTargetChanged)
            {
                m_CachedLookAtTarget = target;
                m_CachedLookAtTargetVcam = null;
                m_CachedLookAtTargetGroup = null;
                if (m_CachedLookAtTarget != null)
                {
                    m_CachedLookAtTarget.TryGetComponent(out m_CachedLookAtTargetVcam);
                    m_CachedLookAtTarget.TryGetComponent(out m_CachedLookAtTargetGroup);
                }
            }
        }

        public ICinemachineTargetGroup AbstractFollowTargetGroup => m_CachedFollowTargetGroup;
        public CinemachineVirtualCameraBase FollowTargetAsVcam => m_CachedFollowTargetVcam;
        public ICinemachineTargetGroup AbstractLookAtTargetGroup => m_CachedLookAtTargetGroup;
        public CinemachineVirtualCameraBase LookAtTargetAsVcam => m_CachedLookAtTargetVcam;

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            OnBeforeSerialize();
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            if (m_StreamingVersion < CinemachineCore.kStreamingVersion)
                LegacyUpgrade(m_StreamingVersion);
            m_StreamingVersion = CinemachineCore.kStreamingVersion;
        }

        internal virtual void OnBeforeSerialize()
        {
        }

        protected internal virtual void LegacyUpgrade(int streamedVersion)
        {
        }

        public void CancelDamping(bool updateNow = false)
        {
            PreviousStateIsValid = false;
            if (updateNow)
            {
                Vector3 up = State.ReferenceUp;
                CinemachineBrain brain = CinemachineCore.Instance.FindPotentialTargetBrain(this);
                if (brain != null)
                    up = brain.DefaultWorldUp;
                InternalUpdateCameraState(up, -1f);
            }
        }
    }

    internal class StaticPointVirtualCamera : ICinemachineCamera
    {
        public StaticPointVirtualCamera(CameraState state, string name)
        {
            State = state;
            Name = name;
        }

        public string Name { get; private set; }
        public string Description => "";
        public int Priority { get; set; }
        public Transform LookAt { get; set; }
        public Transform Follow { get; set; }
        public CameraState State { get; private set; }
        public GameObject VirtualCameraGameObject => null;
        public bool IsValid => true;
        public ICinemachineCamera ParentCamera => null;
        public bool IsLiveChild(ICinemachineCamera vcam, bool dominantChildOnly = false) => false;
        public void UpdateCameraState(Vector3 worldUp, float deltaTime) { }
        public void InternalUpdateCameraState(Vector3 worldUp, float deltaTime) { }
        public void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime) { }
        public void OnTargetObjectWarped(Transform target, Vector3 positionDelta) { }
    }
}
