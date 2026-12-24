using UnityEngine;

namespace Unity.Cinemachine
{
    [ExecuteAlways]
    public abstract partial class CinemachineComponentBase : MonoBehaviour
    {
        protected const float Epsilon = 0.0001f;

        private CinemachineVirtualCameraBase m_VcamOwner;
        internal bool m_IsEnabled;

        public CinemachineVirtualCameraBase VirtualCamera
        {
            get
            {
                if (m_VcamOwner == null)
                {
                    m_VcamOwner = GetComponent<CinemachineVirtualCameraBase>();
                    if (m_VcamOwner == null && transform.parent != null)
                        m_VcamOwner = transform.parent.GetComponent<CinemachineVirtualCameraBase>();
                }
                return m_VcamOwner;
            }
        }

        public Transform FollowTarget
        {
            get
            {
                var vcam = VirtualCamera;
                if (vcam == null) return null;
                if (vcam.m_TargetPoseCacheActive)
                    return vcam.m_CachedResolvedFollow;
                return vcam.ResolveFollow(vcam.Follow);
            }
        }

        public Transform LookAtTarget
        {
            get
            {
                var vcam = VirtualCamera;
                if (vcam == null) return null;
                if (vcam.m_TargetPoseCacheActive)
                    return vcam.m_CachedResolvedLookAt;
                return vcam.ResolveLookAt(vcam.LookAt);
            }
        }

        public ICinemachineTargetGroup FollowTargetAsGroup
        {
            get
            {
                var vcam = VirtualCamera;
                return vcam != null ? vcam.FollowTargetAsGroup : null;
            }
        }

        public Vector3 FollowTargetPosition
        {
            get
            {
                var vcam = VirtualCamera;
                if (vcam != null)
                {
                    if (vcam.FollowTargetAsVcam != null)
                        return vcam.FollowTargetAsVcam.State.GetFinalPosition();
                    if (vcam.m_TargetPoseCacheActive && vcam.m_CachedResolvedFollow != null)
                        return vcam.m_CachedFollowPos;
                }
                var target = FollowTarget;
                return target != null ? TargetPositionCache.GetTargetPosition(target) : Vector3.zero;
            }
        }

        public Quaternion FollowTargetRotation
        {
            get
            {
                var vcam = VirtualCamera;
                if (vcam != null)
                {
                    if (vcam.FollowTargetAsVcam != null)
                        return vcam.FollowTargetAsVcam.State.GetFinalOrientation();
                    if (vcam.m_TargetPoseCacheActive && vcam.m_CachedResolvedFollow != null)
                        return vcam.m_CachedFollowRot;
                }
                var target = FollowTarget;
                return target != null ? TargetPositionCache.GetTargetRotation(target) : Quaternion.identity;
            }
        }

        public ICinemachineTargetGroup LookAtTargetAsGroup
        {
            get
            {
                var vcam = VirtualCamera;
                return vcam != null ? vcam.LookAtTargetAsGroup : null;
            }
        }

        public Vector3 LookAtTargetPosition
        {
            get
            {
                var vcam = VirtualCamera;
                if (vcam != null)
                {
                    if (vcam.LookAtTargetAsVcam != null)
                        return vcam.LookAtTargetAsVcam.State.GetFinalPosition();
                    if (vcam.m_TargetPoseCacheActive && vcam.m_CachedResolvedLookAt != null)
                        return vcam.m_CachedLookAtPos;
                }
                var target = LookAtTarget;
                return target != null ? TargetPositionCache.GetTargetPosition(target) : Vector3.zero;
            }
        }

        public Quaternion LookAtTargetRotation
        {
            get
            {
                var vcam = VirtualCamera;
                if (vcam != null)
                {
                    if (vcam.LookAtTargetAsVcam != null)
                        return vcam.LookAtTargetAsVcam.State.GetFinalOrientation();
                    if (vcam.m_TargetPoseCacheActive && vcam.m_CachedResolvedLookAt != null)
                        return vcam.m_CachedLookAtRot;
                }
                var target = LookAtTarget;
                return target != null ? TargetPositionCache.GetTargetRotation(target) : Quaternion.identity;
            }
        }

        public CameraState VcamState
        {
            get
            {
                var vcam = VirtualCamera;
                return vcam != null ? vcam.State : CameraState.Default;
            }
        }

        public abstract bool IsValid { get; }
        public abstract CinemachineCore.Stage Stage { get; }
        public virtual bool BodyAppliesAfterAim => false;

        protected virtual void OnEnable()
        {
            m_IsEnabled = true;
            m_VcamOwner = null;
            if (VirtualCamera is CinemachineCamera cmCam)
                cmCam.InvalidateComponentPipeline();
        }

        protected virtual void OnDisable()
        {
            m_IsEnabled = false;
            if (VirtualCamera is CinemachineCamera cmCam)
                cmCam.InvalidateComponentPipeline();
        }

        public virtual void PrePipelineMutateCameraState(ref CameraState curState, float deltaTime) { }
        public abstract void MutateCameraState(ref CameraState curState, float deltaTime);
        public virtual bool OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime) => false;
        public virtual void OnTargetObjectWarped(Transform target, Vector3 positionDelta) { }
        public virtual void ForceCameraPosition(Vector3 pos, Quaternion rot) { }
        public virtual float GetMaxDampTime() => 0f;
    }
}
