// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [DisallowMultipleComponent]
    [ExcludeFromPreset]
    [ExecuteAlways]
    [AddComponentMenu("Cinemachine/CinemachineVirtualCamera")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineVirtualCamera.html")]
    public class CinemachineVirtualCamera : CinemachineVirtualCameraBase
    {
        public const string PipelineName = "cm";

        public delegate Transform CreatePipelineDelegate(
            CinemachineVirtualCamera vcam, string name, CinemachineComponentBase[] copyFrom);

        public delegate void DestroyPipelineDelegate(GameObject pipeline);

        public static CreatePipelineDelegate CreatePipelineOverride;
        public static DestroyPipelineDelegate DestroyPipelineOverride;

        [Tooltip("The object that the camera wants to look at (the Aim target). If this is null, then the vcam's Transform orientation will define the camera's orientation.")]
        [NoSaveDuringPlay]
        [VcamTargetProperty]
        public Transform m_LookAt;

        [Tooltip("The object that the camera wants to move with (the Body target). If this is null, then the vcam's Transform position will define the camera's position.")]
        [NoSaveDuringPlay]
        [VcamTargetProperty]
        public Transform m_Follow;

        [FormerlySerializedAs("m_LensAttributes")]
        [Tooltip("Specifies the lens properties of this Virtual Camera. This generally mirrors the Unity Camera's lens settings, and will be used to drive the Unity camera when the vcam is active.")]
        public LensSettings m_Lens = LensSettings.Default;

        public TransitionParams m_Transitions = new TransitionParams();

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("m_BlendHint")]
        [FormerlySerializedAs("m_PositionBlending")]
        private BlendHint m_LegacyBlendHint;

        [SerializeField]
        [HideInInspector]
        private Transform m_ComponentOwner;

        private CameraState m_State = CameraState.Default;
        private CinemachineComponentBase[] m_ComponentPipeline;
        private CinemachineComponentBase m_BodyComponent;
        private CinemachineComponentBase m_AimComponent;
        private CinemachineComponentBase m_NoiseComponent;
        private bool m_ComponentPipelineDirty = true;
        private Transform m_CachedComponentOwner;

        private static readonly List<CinemachineComponentBase> s_ScratchComponents = new List<CinemachineComponentBase>(8);

        public override CameraState State => m_State;

        public override Transform LookAt
        {
            get => ResolveLookAt(m_LookAt);
            set => m_LookAt = value;
        }

        public override Transform Follow
        {
            get => ResolveFollow(m_Follow);
            set => m_Follow = value;
        }

        public override float GetMaxDampTime()
        {
            float maxDamp = base.GetMaxDampTime();
            UpdateComponentPipeline();
            if (m_ComponentPipeline != null)
            {
                for (int i = 0; i < m_ComponentPipeline.Length; ++i)
                {
                    if (m_ComponentPipeline[i] != null)
                        maxDamp = Mathf.Max(maxDamp, m_ComponentPipeline[i].GetMaxDampTime());
                }
            }
            return maxDamp;
        }

        public override void InternalUpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            UpdateTargetCache();
            if (deltaTime < 0f)
                PreviousStateIsValid = false;

            m_State = CalculateNewState(worldUp, deltaTime);
            ApplyPositionBlendMethod(ref m_State, m_Transitions.m_BlendHint);

            if (!PreviousStateIsValid)
                PreviousStateIsValid = true;

            if (Follow != null)
                transform.position = m_State.RawPosition;
            if (LookAt != null || (m_State.BlendHint & CameraState.BlendHintValue.NoOrientation) == 0)
            {
                // Push updated transform back onto vcam
                if (Follow == null)
                    transform.position = m_State.RawPosition;
                transform.rotation = m_State.RawOrientation;
            }
        }

        private CameraState CalculateNewState(Vector3 worldUp, float deltaTime)
        {
            FollowTargetAttachment = 1f;
            LookAtTargetAttachment = 1f;
            CameraState state = PullStateFromVirtualCamera(worldUp, ref m_Lens);

            Transform lookAtTarget = LookAt;
            if (lookAtTarget != null)
                state.ReferenceLookAt = TargetPositionCache.GetTargetPosition(lookAtTarget);

            UpdateComponentPipeline();

            // Pre-pipeline
            if (m_ComponentPipeline != null)
            {
                for (int i = 0; i < m_ComponentPipeline.Length; ++i)
                {
                    if (m_ComponentPipeline[i] != null)
                        m_ComponentPipeline[i].PrePipelineMutateCameraState(ref state, deltaTime);
                }
            }
            InvokePrePipelineMutateCameraStateCallback(this, ref state, deltaTime);

            // Determine Body/Aim ordering using cached stage references (zero scan)
            CinemachineComponentBase body = m_BodyComponent;
            CinemachineComponentBase aim = m_AimComponent;
            CinemachineComponentBase noise = m_NoiseComponent;

            bool bodyAfterAim = (body != null && body.IsValid && body.BodyAppliesAfterAim)
                || (aim is CinemachinePOV pov && pov.m_ApplyBeforeBody);

            if (bodyAfterAim)
            {
                if (aim != null && aim.IsValid)
                    aim.MutateCameraState(ref state, deltaTime);
                InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Aim, ref state, deltaTime);

                if (body != null && body.IsValid)
                    body.MutateCameraState(ref state, deltaTime);
                InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Body, ref state, deltaTime);
            }
            else
            {
                if (body != null && body.IsValid)
                    body.MutateCameraState(ref state, deltaTime);
                InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Body, ref state, deltaTime);

                if (aim != null && aim.IsValid)
                    aim.MutateCameraState(ref state, deltaTime);
                InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Aim, ref state, deltaTime);
            }

            if (noise != null && noise.IsValid)
                noise.MutateCameraState(ref state, deltaTime);
            InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Noise, ref state, deltaTime);

            InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Finalize, ref state, deltaTime);

            return state;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            m_State = PullStateFromVirtualCamera(Vector3.up, ref m_Lens);
            InvalidateComponentPipeline();
            if (ValidatingStreamVersion < CinemachineCore.kStreamingVersion)
                LegacyUpgrade(ValidatingStreamVersion);
        }

        protected override void OnDestroy()
        {
            if (m_ComponentOwner != null)
            {
                GameObject ownerGo = m_ComponentOwner.gameObject;
                m_ComponentOwner = null;
                if (DestroyPipelineOverride != null)
                    DestroyPipelineOverride(ownerGo);
                else
                    RuntimeUtility.DestroyObject(ownerGo);
            }
            base.OnDestroy();
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            m_Lens.Validate();
        }

        protected internal override void LegacyUpgrade(int streamedVersion)
        {
            base.LegacyUpgrade(streamedVersion);
            if (m_LegacyBlendHint != BlendHint.None)
            {
                m_Transitions.m_BlendHint = m_LegacyBlendHint;
                m_LegacyBlendHint = BlendHint.None;
            }
        }

        public void InvalidateComponentPipeline()
        {
            m_ComponentPipelineDirty = true;
        }

        public Transform GetComponentOwner()
        {
            UpdateComponentPipeline();
            return m_ComponentOwner;
        }

        public CinemachineComponentBase[] GetComponentPipeline()
        {
            UpdateComponentPipeline();
            return m_ComponentPipeline;
        }

        public CinemachineComponentBase GetCinemachineComponent(CinemachineCore.Stage stage)
        {
            CinemachineComponentBase[] components = GetComponentPipeline();
            if (components != null)
            {
                for (int i = 0; i < components.Length; ++i)
                {
                    if (components[i] != null && components[i].Stage == stage)
                        return components[i];
                }
            }
            return null;
        }

        public T GetCinemachineComponent<T>() where T : CinemachineComponentBase
        {
            CinemachineComponentBase[] components = GetComponentPipeline();
            if (components != null)
            {
                for (int i = 0; i < components.Length; ++i)
                {
                    if (components[i] is T typed)
                        return typed;
                }
            }
            return null;
        }

        public T AddCinemachineComponent<T>() where T : CinemachineComponentBase
        {
            Transform owner = GetComponentOwner();
            if (owner == null)
                return null;

            // Add new component first to check its stage, then remove any existing component of the same stage
            CinemachineComponentBase[] existing = GetComponentPipeline();
            T component = owner.gameObject.AddComponent<T>();
            if (component != null && existing != null)
            {
                CinemachineCore.Stage stage = component.Stage;
                for (int i = 0; i < existing.Length; ++i)
                {
                    if (existing[i] != null && existing[i] != component && existing[i].Stage == stage)
                    {
                        RuntimeUtility.DestroyObject(existing[i]);
                    }
                }
            }
            InvalidateComponentPipeline();
            return component;
        }

        public void DestroyCinemachineComponent<T>() where T : CinemachineComponentBase
        {
            CinemachineComponentBase[] components = GetComponentPipeline();
            if (components != null)
            {
                for (int i = 0; i < components.Length; ++i)
                {
                    if (components[i] is T)
                    {
                        RuntimeUtility.DestroyObject(components[i]);
                        InvalidateComponentPipeline();
                    }
                }
            }
        }

        private void UpdateComponentPipeline()
        {
            if (m_ComponentOwner == null || m_ComponentOwner.parent != transform)
            {
                m_ComponentOwner = FindExistingComponentOwner();
                m_ComponentPipelineDirty = true;
            }

            if (m_ComponentOwner == null)
            {
                if (CreatePipelineOverride != null)
                {
                    m_ComponentOwner = CreatePipelineOverride(this, PipelineName, null);
                }
                else
                {
                    GameObject go = new GameObject(PipelineName);
                    go.transform.SetParent(transform, false);
                    go.hideFlags = CinemachineCore.sShowHiddenObjects
                        ? HideFlags.None
                        : (HideFlags.HideInHierarchy | HideFlags.HideInInspector);
                    go.AddComponent<CinemachinePipeline>();
                    m_ComponentOwner = go.transform;
                }
                m_ComponentPipelineDirty = true;
            }

            if (!m_ComponentPipelineDirty && m_ComponentPipeline != null && m_CachedComponentOwner == m_ComponentOwner)
                return;

            m_CachedComponentOwner = m_ComponentOwner;
            m_ComponentPipelineDirty = false;

            if (m_ComponentOwner == null)
            {
                m_ComponentPipeline = Array.Empty<CinemachineComponentBase>();
                return;
            }

            s_ScratchComponents.Clear();
            m_ComponentOwner.GetComponents(s_ScratchComponents);
            int count = 0;
            for (int i = 0; i < s_ScratchComponents.Count; ++i)
            {
                if (s_ScratchComponents[i] != null)
                    count++;
            }

            m_ComponentPipeline = count > 0 ? new CinemachineComponentBase[count] : Array.Empty<CinemachineComponentBase>();
            int idx = 0;
            for (int i = 0; i < s_ScratchComponents.Count; ++i)
            {
                if (s_ScratchComponents[i] != null)
                    m_ComponentPipeline[idx++] = s_ScratchComponents[i];
            }
            s_ScratchComponents.Clear();

            // Insertion sort by stage (small array <= 4, zero allocation)
            for (int i = 1; i < m_ComponentPipeline.Length; ++i)
            {
                var key = m_ComponentPipeline[i];
                int j = i - 1;
                while (j >= 0 && (int)m_ComponentPipeline[j].Stage > (int)key.Stage)
                {
                    m_ComponentPipeline[j + 1] = m_ComponentPipeline[j];
                    --j;
                }
                m_ComponentPipeline[j + 1] = key;
            }

            m_BodyComponent = null;
            m_AimComponent = null;
            m_NoiseComponent = null;
            for (int i = 0; i < m_ComponentPipeline.Length; ++i)
            {
                var c = m_ComponentPipeline[i];
                if (c == null) continue;
                switch (c.Stage)
                {
                    case CinemachineCore.Stage.Body: m_BodyComponent = c; break;
                    case CinemachineCore.Stage.Aim: m_AimComponent = c; break;
                    case CinemachineCore.Stage.Noise: m_NoiseComponent = c; break;
                }
            }
        }

        private Transform FindExistingComponentOwner()
        {
            for (int i = 0; i < transform.childCount; ++i)
            {
                Transform child = transform.GetChild(i);
                if (child.GetComponent<CinemachinePipeline>() != null)
                    return child;
            }
            return null;
        }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            UpdateComponentPipeline();
            if (m_ComponentPipeline != null)
            {
                for (int i = 0; i < m_ComponentPipeline.Length; ++i)
                {
                    if (m_ComponentPipeline[i] != null)
                        m_ComponentPipeline[i].OnTargetObjectWarped(target, positionDelta);
                }
            }
            base.OnTargetObjectWarped(target, positionDelta);
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            PreviousStateIsValid = true;
            transform.SetPositionAndRotation(pos, rot);
            m_State.RawPosition = pos;
            m_State.RawOrientation = rot;

            UpdateComponentPipeline();
            if (m_ComponentPipeline != null)
            {
                for (int i = 0; i < m_ComponentPipeline.Length; ++i)
                {
                    if (m_ComponentPipeline[i] != null)
                        m_ComponentPipeline[i].ForceCameraPosition(pos, rot);
                }
            }
            base.ForceCameraPosition(pos, rot);
        }

        public override void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            base.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            InvokeOnTransitionInExtensions(fromCam, worldUp, deltaTime);

            bool forceUpdate = false;
            if (m_Transitions.m_InheritPosition && fromCam != null)
            {
                transform.position = fromCam.State.RawPosition;
                m_State.RawPosition = fromCam.State.RawPosition;
                PreviousStateIsValid = false;
                forceUpdate = true;
            }

            UpdateComponentPipeline();
            if (m_ComponentPipeline != null)
            {
                for (int i = 0; i < m_ComponentPipeline.Length; ++i)
                {
                    if (m_ComponentPipeline[i] != null && m_ComponentPipeline[i].OnTransitionFromCamera(fromCam, worldUp, deltaTime, ref m_Transitions))
                        forceUpdate = true;
                }
            }

            if (forceUpdate)
                InternalUpdateCameraState(worldUp, deltaTime);
            else
                UpdateCameraState(worldUp, deltaTime);

            if (m_Transitions.m_OnCameraLive != null)
                m_Transitions.m_OnCameraLive.Invoke(this, fromCam);
        }

        internal override bool RequiresUserInput()
        {
            if (base.RequiresUserInput())
                return true;
            UpdateComponentPipeline();
            if (m_ComponentPipeline != null)
            {
                for (int i = 0; i < m_ComponentPipeline.Length; ++i)
                    if (m_ComponentPipeline[i] != null && m_ComponentPipeline[i].RequiresUserInput)
                        return true;
            }
            return false;
        }
    }
}
