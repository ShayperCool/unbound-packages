using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    public abstract partial class CinemachineVirtualCameraBase : MonoBehaviour, ICinemachineCamera
    {
        public PrioritySettings Priority;
        public OutputChannels OutputChannel = OutputChannels.Default;
        [FormerlySerializedAs("m_StandbyUpdate")]
        public StandbyUpdateMode StandbyUpdate = StandbyUpdateMode.RoundRobin;

        [HideInInspector]
        [SerializeField]
        private int m_StreamingVersion = 20241001;

        [HideInInspector]
        [SerializeField]
        [FormerlySerializedAs("m_Priority")]
        private int m_LegacyPriority;

        [NonSerialized]
        public float FollowTargetAttachment = 1f;
        [NonSerialized]
        public float LookAtTargetAttachment = 1f;

        internal long m_ActivationSequence;
        internal int m_LastUpdateFrame;
        internal bool m_HasLastUpdateFrame;
        internal bool m_IsActiveAndEnabled;

        private bool m_PreviousStateIsValid;
        private ICinemachineMixer m_ParentCamera;
        private bool m_ParentCameraCached;
        private Transform m_CachedFollowTarget;
        private ICinemachineTargetGroup m_CachedFollowGroup;
        private CinemachineVirtualCameraBase m_CachedFollowVcam;
        private Transform m_CachedLookAtTarget;
        private ICinemachineTargetGroup m_CachedLookAtGroup;
        private CinemachineVirtualCameraBase m_CachedLookAtVcam;
        private bool m_FollowTargetChanged;
        private bool m_LookAtTargetChanged;
        private List<CinemachineExtension> m_Extensions;

        public enum StandbyUpdateMode
        {
            Never = 0,
            Always = 1,
            RoundRobin = 2,
        }

        public string Name => this != null ? name : "(deleted)";
        public virtual string Description => string.Empty;
        public bool IsValid => !ReferenceEquals(this, null) && (m_IsActiveAndEnabled || this != null);
        public bool IsLive => CinemachineCore.IsLive(this);

        public ICinemachineMixer ParentCamera
        {
            get
            {
                if (!m_ParentCameraCached)
                    UpdateParentCamera();
                return m_ParentCamera;
            }
        }

        public abstract CameraState State { get; }
        public abstract Transform Follow { get; set; }
        public abstract Transform LookAt { get; set; }

        public virtual bool PreviousStateIsValid
        {
            get => m_PreviousStateIsValid;
            set => m_PreviousStateIsValid = value;
        }

        public bool FollowTargetChanged => m_FollowTargetChanged;
        public bool LookAtTargetChanged => m_LookAtTargetChanged;

        public ICinemachineTargetGroup FollowTargetAsGroup => m_CachedFollowGroup;
        public CinemachineVirtualCameraBase FollowTargetAsVcam => m_CachedFollowVcam;
        public ICinemachineTargetGroup LookAtTargetAsGroup => m_CachedLookAtGroup;
        public CinemachineVirtualCameraBase LookAtTargetAsVcam => m_CachedLookAtVcam;

        protected internal virtual bool IsDprecated => false;

        internal void AddExtension(CinemachineExtension extension)
        {
            if (extension == null)
                return;
            if (m_Extensions == null)
                m_Extensions = new List<CinemachineExtension>(4);
            for (int i = 0; i < m_Extensions.Count; i++)
            {
                if (ReferenceEquals(m_Extensions[i], extension))
                    return;
            }
            m_Extensions.Add(extension);
        }

        internal void RemoveExtension(CinemachineExtension extension)
        {
            if (m_Extensions == null || extension == null)
                return;
            for (int i = m_Extensions.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(m_Extensions[i], extension) || m_Extensions[i] == null)
                    m_Extensions.RemoveAt(i);
            }
        }

        private void UpdateParentCamera()
        {
            m_ParentCameraCached = true;
            m_ParentCamera = null;
            Transform p = transform.parent;
            while (p != null)
            {
                var mgr = p.GetComponent<CinemachineCameraManagerBase>();
                if (mgr != null)
                {
                    m_ParentCamera = mgr;
                    return;
                }
                p = p.parent;
            }
        }

        protected virtual void Start() { }

        protected virtual void OnEnable()
        {
            m_IsActiveAndEnabled = true;
            m_ParentCameraCached = false;
            UpdateParentCamera();
            CinemachineCore.AddActiveCamera(this);
        }

        protected virtual void OnDisable()
        {
            m_IsActiveAndEnabled = false;
            CinemachineCore.RemoveActiveCamera(this);
        }

        protected virtual void OnDestroy()
        {
            m_IsActiveAndEnabled = false;
            CinemachineCore.RemoveActiveCamera(this);
            m_CachedResolvedFollow = null;
            m_CachedResolvedLookAt = null;
            m_CachedFollowTarget = null;
            m_CachedLookAtTarget = null;
            m_CachedFollowGroup = null;
            m_CachedLookAtGroup = null;
            m_CachedFollowVcam = null;
            m_CachedLookAtVcam = null;
            m_ParentCamera = null;
            if (m_Extensions != null)
                m_Extensions.Clear();
        }

        protected virtual void OnTransformParentChanged()
        {
            m_ParentCameraCached = false;
            UpdateParentCamera();
        }

        protected virtual void Update() { }

        public void Prioritize()
        {
            MoveToTopOfPrioritySubqueue();
        }

        public void MoveToTopOfPrioritySubqueue()
        {
            m_ActivationSequence = CinemachineCore.NextActivationSequence();
            if (isActiveAndEnabled)
                CinemachineCore.AddActiveCamera(this);
        }

        public bool IsParticipatingInBlend()
        {
            return CinemachineCore.IsLiveInBlend(this);
        }

        public void CancelDamping(bool updateNow = false)
        {
            PreviousStateIsValid = false;
            m_HasLastUpdateFrame = false;
            if (updateNow)
            {
                try
                {
                    UpdateTargetCache();
                    m_TargetPoseCacheActive = true;
                    var brain = CinemachineCore.FindPotentialTargetBrain(this);
                    Vector3 up = brain != null ? brain.DefaultWorldUp : Vector3.up;
                    InternalUpdateCameraState(up, -1f);
                }
                finally
                {
                    m_TargetPoseCacheActive = false;
                }
            }
        }

        public void UpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            int frame = CinemachineCore.CurrentUpdateFrame;
            if (m_HasLastUpdateFrame && m_LastUpdateFrame == frame && deltaTime >= 0f && m_PreviousStateIsValid)
                return;
            m_LastUpdateFrame = frame;
            m_HasLastUpdateFrame = true;
            try
            {
                UpdateTargetCache();
                m_TargetPoseCacheActive = true;
                InternalUpdateCameraState(worldUp, deltaTime);
            }
            finally
            {
                m_TargetPoseCacheActive = false;
            }
        }

        public abstract void InternalUpdateCameraState(Vector3 worldUp, float deltaTime);

        public virtual void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            if (fromCam != null)
                InvokeOnTransitionInExtensions(fromCam, worldUp, deltaTime);
        }

        public virtual void OnCameraActivated(ICinemachineCamera.ActivationEventParams evt) { }

        public virtual void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            if (m_Extensions != null)
            {
                for (int i = 0; i < m_Extensions.Count; i++)
                {
                    var ext = m_Extensions[i];
                    if (ext != null && ext.enabled)
                        ext.OnTargetObjectWarped(this, target, positionDelta);
                }
            }
        }

        public virtual void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            transform.SetPositionAndRotation(pos, rot);
            PreviousStateIsValid = false;
            if (m_Extensions != null)
            {
                for (int i = 0; i < m_Extensions.Count; i++)
                {
                    var ext = m_Extensions[i];
                    if (ext != null && ext.enabled)
                        ext.ForceCameraPosition(this, pos, rot);
                }
            }
        }

        public virtual CinemachineComponentBase GetCinemachineComponent(CinemachineCore.Stage stage) => null;

        public virtual float GetMaxDampTime()
        {
            float maxDamp = 0f;
            if (m_Extensions != null)
            {
                for (int i = 0; i < m_Extensions.Count; i++)
                {
                    var ext = m_Extensions[i];
                    if (ext != null && ext.enabled)
                        maxDamp = Mathf.Max(maxDamp, ext.GetMaxDampTime());
                }
            }
            return maxDamp;
        }

        protected internal virtual void PerformLegacyUpgrade(int streamedVersion) { }

        internal Transform m_CachedResolvedFollow;
        internal Transform m_CachedResolvedLookAt;
        internal Vector3 m_CachedFollowPos;
        internal Quaternion m_CachedFollowRot = Quaternion.identity;
        internal Vector3 m_CachedLookAtPos;
        internal Quaternion m_CachedLookAtRot = Quaternion.identity;
        internal bool m_TargetPoseCacheActive;
        internal Transform m_CachedTransform;

        public void UpdateTargetCache()
        {
            Transform follow = ResolveFollow(Follow);
            m_CachedResolvedFollow = follow;
            m_FollowTargetChanged = !ReferenceEquals(follow, m_CachedFollowTarget);
            if (m_FollowTargetChanged)
            {
                m_CachedFollowTarget = follow;
                m_CachedFollowGroup = follow != null ? follow.GetComponent<ICinemachineTargetGroup>() : null;
                m_CachedFollowVcam = follow != null ? follow.GetComponent<CinemachineVirtualCameraBase>() : null;
            }

            Transform lookAt = ResolveLookAt(LookAt);
            m_CachedResolvedLookAt = lookAt;
            m_LookAtTargetChanged = !ReferenceEquals(lookAt, m_CachedLookAtTarget);
            if (m_LookAtTargetChanged)
            {
                m_CachedLookAtTarget = lookAt;
                m_CachedLookAtGroup = lookAt != null ? lookAt.GetComponent<ICinemachineTargetGroup>() : null;
                m_CachedLookAtVcam = lookAt != null ? lookAt.GetComponent<CinemachineVirtualCameraBase>() : null;
            }

            if (follow != null)
                follow.GetPositionAndRotation(out m_CachedFollowPos, out m_CachedFollowRot);
            if (lookAt != null)
            {
                if (ReferenceEquals(lookAt, follow))
                {
                    m_CachedLookAtPos = m_CachedFollowPos;
                    m_CachedLookAtRot = m_CachedFollowRot;
                }
                else
                {
                    lookAt.GetPositionAndRotation(out m_CachedLookAtPos, out m_CachedLookAtRot);
                }
            }
        }

        public Transform ResolveFollow(Transform localFollow)
        {
            if (localFollow != null)
                return localFollow;
            if (ParentCamera is CinemachineVirtualCameraBase parentVcam)
                return parentVcam.Follow;
            return null;
        }

        public Transform ResolveLookAt(Transform localLookAt)
        {
            if (localLookAt != null)
                return localLookAt;
            if (ParentCamera is CinemachineVirtualCameraBase parentVcam)
                return parentVcam.LookAt;
            return null;
        }

        protected CameraState PullStateFromVirtualCamera(Vector3 worldUp, ref LensSettings lens)
        {
            CameraState state = default;
            Transform tf = m_CachedTransform;
            if (ReferenceEquals(tf, null))
                m_CachedTransform = tf = transform;
            tf.GetPositionAndRotation(out state.RawPosition, out state.RawOrientation);
            state.ReferenceUp = worldUp.AlmostZero() ? Vector3.up : worldUp.normalized;
            state.ReferenceLookAt = CameraState.kNoPoint;
            state.OrientationCorrection = Quaternion.identity;
            state.RotationDampingBypass = Quaternion.identity;
            state.ShotQuality = 1f;

            var brain = CinemachineCore.s_CurrentUpdatingBrain ?? CinemachineCore.FindPotentialTargetBrain(this);
            if (!ReferenceEquals(brain, null))
            {
                var cam = brain.OutputCamera;
                if (!ReferenceEquals(cam, null))
                    lens.PullInheritedPropertiesFromCamera(cam);
            }

            state.Lens = lens;
            return state;
        }

        protected void InvokePrePipelineMutateCameraStateCallback(
            CinemachineVirtualCameraBase vcam, ref CameraState newState, float deltaTime)
        {
            if (m_Extensions != null)
            {
                int count = m_Extensions.Count;
                for (int i = 0; i < count; i++)
                {
                    var ext = m_Extensions[i];
                    if (!ReferenceEquals(ext, null) && ext.m_IsEnabled)
                        ext.PrePipelineMutateCameraStateCallback(vcam, ref newState, deltaTime);
                }
            }
        }

        protected void InvokePostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState newState, float deltaTime)
        {
            if (m_Extensions != null)
            {
                int count = m_Extensions.Count;
                for (int i = 0; i < count; i++)
                {
                    var ext = m_Extensions[i];
                    if (!ReferenceEquals(ext, null) && ext.m_IsEnabled)
                        ext.InvokePostPipelineStageCallback(vcam, stage, ref newState, deltaTime);
                }
            }
        }

        protected bool InvokeOnTransitionInExtensions(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            bool handled = false;
            if (m_Extensions != null)
            {
                for (int i = 0; i < m_Extensions.Count; i++)
                {
                    var ext = m_Extensions[i];
                    if (ext != null && ext.enabled)
                        handled |= ext.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
                }
            }
            return handled;
        }

        public float DetachedFollowTargetDamp(float initial, float dampTime, float deltaTime)
        {
            if (FollowTargetAttachment >= 0.9999f)
                return Damper.Damp(initial, dampTime, deltaTime);
            dampTime = Mathf.Lerp(Mathf.Max(1f, dampTime), dampTime, FollowTargetAttachment);
            deltaTime = Mathf.Lerp(0f, deltaTime, FollowTargetAttachment);
            return Damper.Damp(initial, dampTime, deltaTime);
        }

        public Vector3 DetachedFollowTargetDamp(Vector3 initial, Vector3 dampTime, float deltaTime)
        {
            if (FollowTargetAttachment >= 0.9999f)
                return Damper.Damp(initial, dampTime, deltaTime);
            dampTime = Vector3.Lerp(Vector3.Max(Vector3.one, dampTime), dampTime, FollowTargetAttachment);
            deltaTime = Mathf.Lerp(0f, deltaTime, FollowTargetAttachment);
            return Damper.Damp(initial, dampTime, deltaTime);
        }

        public Vector3 DetachedFollowTargetDamp(Vector3 initial, float dampTime, float deltaTime)
        {
            if (FollowTargetAttachment >= 0.9999f)
                return Damper.Damp(initial, dampTime, deltaTime);
            dampTime = Mathf.Lerp(Mathf.Max(1f, dampTime), dampTime, FollowTargetAttachment);
            deltaTime = Mathf.Lerp(0f, deltaTime, FollowTargetAttachment);
            return Damper.Damp(initial, dampTime, deltaTime);
        }

        public float DetachedLookAtTargetDamp(float initial, float dampTime, float deltaTime)
        {
            if (LookAtTargetAttachment >= 0.9999f)
                return Damper.Damp(initial, dampTime, deltaTime);
            dampTime = Mathf.Lerp(Mathf.Max(1f, dampTime), dampTime, LookAtTargetAttachment);
            deltaTime = Mathf.Lerp(0f, deltaTime, LookAtTargetAttachment);
            return Damper.Damp(initial, dampTime, deltaTime);
        }

        public Vector3 DetachedLookAtTargetDamp(Vector3 initial, Vector3 dampTime, float deltaTime)
        {
            if (LookAtTargetAttachment >= 0.9999f)
                return Damper.Damp(initial, dampTime, deltaTime);
            dampTime = Vector3.Lerp(Vector3.Max(Vector3.one, dampTime), dampTime, LookAtTargetAttachment);
            deltaTime = Mathf.Lerp(0f, deltaTime, LookAtTargetAttachment);
            return Damper.Damp(initial, dampTime, deltaTime);
        }

        public Vector3 DetachedLookAtTargetDamp(Vector3 initial, float dampTime, float deltaTime)
        {
            if (LookAtTargetAttachment >= 0.9999f)
                return Damper.Damp(initial, dampTime, deltaTime);
            dampTime = Mathf.Lerp(Mathf.Max(1f, dampTime), dampTime, LookAtTargetAttachment);
            deltaTime = Mathf.Lerp(0f, deltaTime, LookAtTargetAttachment);
            return Damper.Damp(initial, dampTime, deltaTime);
        }
    }
}
