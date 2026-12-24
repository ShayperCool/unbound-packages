// MIT License - Copyright (c) 2026 Unbound Contributors
using System.Collections.Generic;
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.API)]
    public abstract class CinemachineExtension : MonoBehaviour
    {
        protected const float Epsilon = UnityVectorExtensions.Epsilon;

        private CinemachineVirtualCameraBase m_vcamOwner;
        private Dictionary<ICinemachineCamera, object> mExtraState;

        public CinemachineVirtualCameraBase VirtualCamera
        {
            get
            {
                if (m_vcamOwner == null)
                    m_vcamOwner = GetComponent<CinemachineVirtualCameraBase>();
                return m_vcamOwner;
            }
        }

        protected virtual void Awake()
        {
            ConnectToVcam(true);
        }

        protected virtual void OnEnable()
        {
            ConnectToVcam(true);
        }

        protected virtual void OnDestroy()
        {
            ConnectToVcam(false);
            if (mExtraState != null)
            {
                mExtraState.Clear();
                mExtraState = null;
            }
            m_vcamOwner = null;
        }

        protected virtual void ConnectToVcam(bool connect)
        {
            if (connect && VirtualCamera == null)
                return;
            if (VirtualCamera != null)
            {
                if (connect)
                    VirtualCamera.AddExtension(this);
                else
                    VirtualCamera.RemoveExtension(this);
            }
            mExtraState = null;
        }

        public virtual void PrePipelineMutateCameraStateCallback(
            CinemachineVirtualCameraBase vcam, ref CameraState curState, float deltaTime)
        {
        }

        public void InvokePostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            PostPipelineStageCallback(vcam, stage, ref state, deltaTime);
        }

        protected abstract void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime);

        public virtual void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
        }

        public virtual void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
        }

        public virtual bool OnTransitionFromCamera(
            ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            return false;
        }

        public virtual float GetMaxDampTime()
        {
            return 0f;
        }

        public virtual bool RequiresUserInput => false;

        protected T GetExtraState<T>(ICinemachineCamera vcam) where T : class, new()
        {
            if (mExtraState == null)
                mExtraState = new Dictionary<ICinemachineCamera, object>(2);
            if (!mExtraState.TryGetValue(vcam, out object extra))
            {
                extra = new T();
                mExtraState[vcam] = extra;
            }
            return extra as T;
        }

        protected List<T> GetAllExtraStates<T>() where T : class, new()
        {
            var list = new List<T>();
            if (mExtraState != null)
            {
                foreach (var kv in mExtraState)
                {
                    if (kv.Value is T val)
                        list.Add(val);
                }
            }
            return list;
        }
    }
}
