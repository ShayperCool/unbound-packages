using System.Collections.Generic;
using UnityEngine;

namespace Unity.Cinemachine
{
    public abstract partial class CinemachineExtension : MonoBehaviour
    {
        protected const float Epsilon = 0.0001f;

        protected partial class VcamExtraStateBase
        {
            public CinemachineVirtualCameraBase Vcam;
            public VcamExtraStateBase() { }
        }

        private CinemachineVirtualCameraBase m_VcamOwner;
        internal bool m_IsEnabled;
        private Dictionary<CinemachineVirtualCameraBase, VcamExtraStateBase> m_ExtraState;
        // Fast single-vcam cache avoids Dictionary lookup & hash overhead on the common 1:1 case
        private CinemachineVirtualCameraBase m_LastExtraKey;
        private VcamExtraStateBase m_LastExtraVal;

        public CinemachineVirtualCameraBase ComponentOwner
        {
            get
            {
                if (m_VcamOwner == null)
                    m_VcamOwner = GetComponent<CinemachineVirtualCameraBase>();
                return m_VcamOwner;
            }
        }

        protected virtual void Awake()
        {
            ConnectToVcam(true);
        }

        protected virtual void OnEnable()
        {
            m_IsEnabled = true;
            ConnectToVcam(true);
        }

        private void OnDisable()
        {
            m_IsEnabled = false;
        }

        protected virtual void OnDestroy()
        {
            m_IsEnabled = false;
            ConnectToVcam(false);
            m_ExtraState?.Clear();
            m_LastExtraKey = null;
            m_LastExtraVal = null;
        }

        protected virtual void ConnectToVcam(bool connect)
        {
            var vcam = ComponentOwner;
            if (vcam != null)
            {
                if (connect)
                    vcam.AddExtension(this);
                else
                    vcam.RemoveExtension(this);
            }
        }

        public virtual void PrePipelineMutateCameraStateCallback(
            CinemachineVirtualCameraBase vcam, ref CameraState curState, float deltaTime) { }

        public void InvokePostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            PostPipelineStageCallback(vcam, stage, ref state, deltaTime);
        }

        protected virtual void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime) { }

        public virtual void OnTargetObjectWarped(
            CinemachineVirtualCameraBase vcam, Transform target, Vector3 positionDelta) { }

        public virtual void ForceCameraPosition(
            CinemachineVirtualCameraBase vcam, Vector3 pos, Quaternion rot) { }

        public virtual void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            if (ComponentOwner != null)
                ForceCameraPosition(ComponentOwner, pos, rot);
        }

        public virtual bool OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime) => false;
        public virtual float GetMaxDampTime() => 0f;

        protected T GetExtraState<T>(CinemachineVirtualCameraBase vcam) where T : VcamExtraStateBase, new()
        {
            if (ReferenceEquals(vcam, m_LastExtraKey) && m_LastExtraVal is T cached)
                return cached;

            if (m_ExtraState == null)
                m_ExtraState = new Dictionary<CinemachineVirtualCameraBase, VcamExtraStateBase>(4);

            if (!m_ExtraState.TryGetValue(vcam, out var extra) || !(extra is T typed))
            {
                typed = new T { Vcam = vcam };
                m_ExtraState[vcam] = typed;
            }
            m_LastExtraKey = vcam;
            m_LastExtraVal = typed;
            return typed;
        }

        protected void GetAllExtraStates<T>(List<T> list) where T : VcamExtraStateBase, new()
        {
            list.Clear();
            if (m_ExtraState == null)
                return;
            foreach (var kv in m_ExtraState)
            {
                if (kv.Value is T typed)
                    list.Add(typed);
            }
        }
    }
}
