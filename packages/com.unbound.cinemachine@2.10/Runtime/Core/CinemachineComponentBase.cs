// MIT License - Copyright (c) 2026 Unbound Contributors
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.API)]
    public abstract class CinemachineComponentBase : MonoBehaviour
    {
        protected const float Epsilon = UnityVectorExtensions.Epsilon;

        private CinemachineVirtualCameraBase m_vcamOwner;

        public CinemachineVirtualCameraBase VirtualCamera
        {
            get
            {
                if (m_vcamOwner == null)
                    m_vcamOwner = gameObject.transform.parent != null
                        ? gameObject.transform.parent.gameObject.GetComponent<CinemachineVirtualCameraBase>()
                        : GetComponent<CinemachineVirtualCameraBase>();
                return m_vcamOwner;
            }
        }

        public Transform FollowTarget
        {
            get
            {
                CinemachineVirtualCameraBase vcam = VirtualCamera;
                return vcam == null ? null : vcam.ResolveFollow(vcam.Follow);
            }
        }

        public Transform LookAtTarget
        {
            get
            {
                CinemachineVirtualCameraBase vcam = VirtualCamera;
                return vcam == null ? null : vcam.ResolveLookAt(vcam.LookAt);
            }
        }

        public ICinemachineTargetGroup AbstractFollowTargetGroup
        {
            get
            {
                CinemachineVirtualCameraBase vcam = VirtualCamera;
                return vcam == null ? null : vcam.AbstractFollowTargetGroup;
            }
        }

        public CinemachineTargetGroup FollowTargetGroup => AbstractFollowTargetGroup as CinemachineTargetGroup;

        public Vector3 FollowTargetPosition
        {
            get
            {
                CinemachineVirtualCameraBase vcam = VirtualCamera;
                if (vcam != null && vcam.FollowTargetAsVcam != null)
                    return vcam.FollowTargetAsVcam.State.FinalPosition;
                Transform target = FollowTarget;
                if (target != null)
                    return TargetPositionCache.GetTargetPosition(target);
                return Vector3.zero;
            }
        }

        public Quaternion FollowTargetRotation
        {
            get
            {
                CinemachineVirtualCameraBase vcam = VirtualCamera;
                if (vcam != null && vcam.FollowTargetAsVcam != null)
                    return vcam.FollowTargetAsVcam.State.FinalOrientation;
                Transform target = FollowTarget;
                if (target != null)
                    return TargetPositionCache.GetTargetRotation(target);
                return Quaternion.identity;
            }
        }

        public ICinemachineTargetGroup AbstractLookAtTargetGroup
        {
            get
            {
                CinemachineVirtualCameraBase vcam = VirtualCamera;
                return vcam == null ? null : vcam.AbstractLookAtTargetGroup;
            }
        }

        public CinemachineTargetGroup LookAtTargetGroup => AbstractLookAtTargetGroup as CinemachineTargetGroup;

        public Vector3 LookAtTargetPosition
        {
            get
            {
                CinemachineVirtualCameraBase vcam = VirtualCamera;
                if (vcam != null && vcam.LookAtTargetAsVcam != null)
                    return vcam.LookAtTargetAsVcam.State.FinalPosition;
                Transform target = LookAtTarget;
                if (target != null)
                    return TargetPositionCache.GetTargetPosition(target);
                return Vector3.zero;
            }
        }

        public Quaternion LookAtTargetRotation
        {
            get
            {
                CinemachineVirtualCameraBase vcam = VirtualCamera;
                if (vcam != null && vcam.LookAtTargetAsVcam != null)
                    return vcam.LookAtTargetAsVcam.State.FinalOrientation;
                Transform target = LookAtTarget;
                if (target != null)
                    return TargetPositionCache.GetTargetRotation(target);
                return Quaternion.identity;
            }
        }

        public CameraState VcamState
        {
            get
            {
                CinemachineVirtualCameraBase vcam = VirtualCamera;
                return vcam == null ? CameraState.Default : vcam.State;
            }
        }

        public abstract bool IsValid { get; }

        public virtual void PrePipelineMutateCameraState(ref CameraState curState, float deltaTime)
        {
        }

        public abstract CinemachineCore.Stage Stage { get; }

        public virtual bool BodyAppliesAfterAim => false;

        public abstract void MutateCameraState(ref CameraState curState, float deltaTime);

        public virtual bool OnTransitionFromCamera(
            ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime,
            ref CinemachineVirtualCameraBase.TransitionParams transitionParams)
        {
            return false;
        }

        public virtual void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
        }

        public virtual void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
        }

        public virtual float GetMaxDampTime()
        {
            return 0f;
        }

        public virtual bool RequiresUserInput => false;

        internal virtual void OnDestroy()
        {
            m_vcamOwner = null;
        }
    }
}
