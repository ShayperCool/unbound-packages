using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineVirtualCamera : CinemachineVirtualCameraBase, AxisState.IRequiresInput
    {
        public Transform m_LookAt;
        public Transform m_Follow;
        [FormerlySerializedAs("m_LensAttributes")]
        public LegacyLensSettings m_Lens;
        public CinemachineCore.BlendHints BlendHint;
        public CinemachineLegacyCameraEvents.OnCameraLiveEvent m_OnCameraLiveEvent = new CinemachineLegacyCameraEvents.OnCameraLiveEvent();

        [HideInInspector]
        [SerializeField]
        internal string[] m_ExcludedPropertiesInInspector;

        [HideInInspector]
        [SerializeField]
        internal CinemachineCore.Stage[] m_LockStageInInspector;

        [FormerlySerializedAs("m_Transitions")]
        [SerializeField]
        [HideInInspector]
        private LegacyTransitionParams m_LegacyTransitions;

        [SerializeField]
        [HideInInspector]
        private Transform m_ComponentOwner;

        public delegate Transform CreatePipelineDelegate(
            CinemachineVirtualCamera vcam, string name, CinemachineComponentBase[] copyFrom);
        public delegate void DestroyPipelineDelegate(GameObject pipeline);

        public static CreatePipelineDelegate CreatePipelineOverride;
        public static DestroyPipelineDelegate DestroyPipelineOverride;

        [Serializable]
        internal partial struct LegacyTransitionParams
        {
            [FormerlySerializedAs("m_PositionBlending")]
            public int m_BlendHint;
            public bool m_InheritPosition;
            public CinemachineLegacyCameraEvents.OnCameraLiveEvent m_OnCameraLive;
        }

        private CameraState m_State = CameraState.Default;
        private CinemachineComponentBase[] m_ComponentPipeline;
        private readonly List<CinemachineComponentBase> m_ScratchList = new List<CinemachineComponentBase>(4);

        public CinemachineVirtualCamera() { }

        protected internal override bool IsDprecated => true;
        public override CameraState State => m_State;
        public override Transform Follow { get => m_Follow; set => m_Follow = value; }
        public override Transform LookAt { get => m_LookAt; set => m_LookAt = value; }

        protected override void OnEnable()
        {
            base.OnEnable();
            InvalidateComponentPipeline();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
        }

        protected void OnValidate() { }
        protected internal override void PerformLegacyUpgrade(int streamedVersion) { }

        public Transform GetComponentOwner()
        {
            return m_ComponentOwner != null ? m_ComponentOwner : transform;
        }

        public void InvalidateComponentPipeline()
        {
            m_ComponentPipeline = null;
        }

        public CinemachineComponentBase[] GetComponentPipeline()
        {
            if (m_ComponentPipeline == null)
            {
                m_ScratchList.Clear();
                GetComponentOwner().GetComponents(m_ScratchList);
                m_ComponentPipeline = m_ScratchList.ToArray();
            }
            return m_ComponentPipeline;
        }

        public override CinemachineComponentBase GetCinemachineComponent(CinemachineCore.Stage stage)
        {
            var pipeline = GetComponentPipeline();
            for (int i = 0; i < pipeline.Length; i++)
            {
                if (pipeline[i] != null && pipeline[i].Stage == stage)
                    return pipeline[i];
            }
            return null;
        }

        public T GetCinemachineComponent<T>() where T : CinemachineComponentBase
        {
            var pipeline = GetComponentPipeline();
            for (int i = 0; i < pipeline.Length; i++)
            {
                if (pipeline[i] is T typed)
                    return typed;
            }
            return null;
        }

        public T AddCinemachineComponent<T>() where T : CinemachineComponentBase
        {
            var owner = GetComponentOwner();
            var existing = owner.GetComponent<T>();
            if (existing != null)
                return existing;
            var added = owner.gameObject.AddComponent<T>();
            InvalidateComponentPipeline();
            return added;
        }

        public void DestroyCinemachineComponent<T>() where T : CinemachineComponentBase
        {
            var existing = GetCinemachineComponent<T>();
            if (existing != null)
            {
                RuntimeUtility.DestroyObject(existing);
                InvalidateComponentPipeline();
            }
        }

        public override float GetMaxDampTime()
        {
            float maxDamp = base.GetMaxDampTime();
            var pipeline = GetComponentPipeline();
            for (int i = 0; i < pipeline.Length; i++)
            {
                if (pipeline[i] != null && pipeline[i].IsValid)
                    maxDamp = Mathf.Max(maxDamp, pipeline[i].GetMaxDampTime());
            }
            return maxDamp;
        }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            var pipeline = GetComponentPipeline();
            for (int i = 0; i < pipeline.Length; i++)
                pipeline[i]?.OnTargetObjectWarped(target, positionDelta);
            base.OnTargetObjectWarped(target, positionDelta);
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            var pipeline = GetComponentPipeline();
            for (int i = 0; i < pipeline.Length; i++)
                pipeline[i]?.ForceCameraPosition(pos, rot);
            base.ForceCameraPosition(pos, rot);
        }

        public override void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            var pipeline = GetComponentPipeline();
            for (int i = 0; i < pipeline.Length; i++)
                pipeline[i]?.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            base.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
        }

        bool AxisState.IRequiresInput.RequiresInput() => false;

        public override void InternalUpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            if (!PreviousStateIsValid)
                deltaTime = -1f;

            LensSettings lens = m_Lens.ToLensSettings();
            m_State = PullStateFromVirtualCamera(worldUp, ref lens);
            if (LookAt != null)
                m_State.ReferenceLookAt = LookAt.position;
            m_State.BlendHint = (CameraState.BlendHints)((int)BlendHint);

            InvokePrePipelineMutateCameraStateCallback(this, ref m_State, deltaTime);
            var pipeline = GetComponentPipeline();
            for (int stage = 0; stage < 4; stage++)
            {
                var st = (CinemachineCore.Stage)stage;
                for (int i = 0; i < pipeline.Length; i++)
                {
                    var c = pipeline[i];
                    if (c != null && c.Stage == st && c.IsValid)
                        c.MutateCameraState(ref m_State, deltaTime);
                }
                InvokePostPipelineStageCallback(this, st, ref m_State, deltaTime);
            }

            transform.SetPositionAndRotation(m_State.RawPosition, m_State.RawOrientation);
            PreviousStateIsValid = true;
        }
    }
}
