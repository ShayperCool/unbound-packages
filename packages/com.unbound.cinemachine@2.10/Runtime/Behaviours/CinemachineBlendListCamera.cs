// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [DisallowMultipleComponent]
    [ExcludeFromPreset]
    [ExecuteAlways]
    [AddComponentMenu("Cinemachine/CinemachineBlendListCamera")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineBlendListCamera.html")]
    public class CinemachineBlendListCamera : CinemachineVirtualCameraBase
    {
        [Serializable]
        public struct Instruction
        {
            [Tooltip("The virtual camera to activate when this instruction becomes active")]
            public CinemachineVirtualCameraBase m_VirtualCamera;

            [Tooltip("How long to wait (in seconds) before activating the next virtual camera in the list (if any)")]
            public float m_Hold;

            [CinemachineBlendDefinitionProperty]
            [Tooltip("How to blend to the next virtual camera in the list (if any)")]
            public CinemachineBlendDefinition m_Blend;
        }

        [Tooltip("Default object for the camera children to look at (the aim target), if not specified in a child camera. May be empty if all of the children define targets of their own.")]
        [NoSaveDuringPlay]
        [VcamTargetProperty]
        public Transform m_LookAt;

        [Tooltip("Default object for the camera children wants to move with (the body target), if not specified in a child camera. May be empty if all of the children define targets of their own.")]
        [NoSaveDuringPlay]
        [VcamTargetProperty]
        public Transform m_Follow;

        [Tooltip("When enabled, the current child camera and blend will be indicated in the game window, for debugging")]
        public bool m_ShowDebugText = false;

        [Tooltip("When enabled, the child vcams will cycle indefinitely instead of just stopping at the last one")]
        public bool m_Loop = false;

        [SerializeField]
        [HideInInspector]
        internal CinemachineVirtualCameraBase[] m_ChildCameras;

        [Tooltip("The set of instructions for enabling child cameras.")]
        public Instruction[] m_Instructions = Array.Empty<Instruction>();

        private CameraState m_State = CameraState.Default;
        private CinemachineBlend mActiveBlend;
        private int mCurrentInstruction = -1;
        private float mActivationTime = -1f;
        private ICinemachineCamera m_TransitioningFrom;

        public override string Description
        {
            get
            {
                if (mActiveBlend != null)
                    return mActiveBlend.Description;
                ICinemachineCamera vcam = LiveChild;
                if (vcam == null)
                    return "(none)";
                return "[" + vcam.Name + "]";
            }
        }

        public ICinemachineCamera LiveChild { get; set; }

        public override CameraState State => m_State;

        public override bool IsLiveChild(ICinemachineCamera vcam, bool dominantChildOnly = false)
        {
            return vcam == LiveChild || (mActiveBlend != null && mActiveBlend.Uses(vcam));
        }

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

        public CinemachineVirtualCameraBase[] ChildCameras
        {
            get
            {
                UpdateListOfChildren();
                return m_ChildCameras;
            }
        }

        public bool IsBlending => mActiveBlend != null;

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            UpdateListOfChildren();
            if (m_ChildCameras != null)
            {
                for (int i = 0; i < m_ChildCameras.Length; ++i)
                    m_ChildCameras[i].OnTargetObjectWarped(target, positionDelta);
            }
            base.OnTargetObjectWarped(target, positionDelta);
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            UpdateListOfChildren();
            if (m_ChildCameras != null)
            {
                for (int i = 0; i < m_ChildCameras.Length; ++i)
                    m_ChildCameras[i].ForceCameraPosition(pos, rot);
            }
            base.ForceCameraPosition(pos, rot);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            InvalidateListOfChildren();
            mActiveBlend = null;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
        }

        private void OnTransformChildrenChanged()
        {
            InvalidateListOfChildren();
        }

        private void InvalidateListOfChildren()
        {
            m_ChildCameras = null;
            LiveChild = null;
        }

        private void UpdateListOfChildren()
        {
            if (m_ChildCameras != null)
                return;
            var list = new List<CinemachineVirtualCameraBase>();
            var kids = GetComponentsInChildren<CinemachineVirtualCameraBase>(true);
            for (int i = 0; i < kids.Length; ++i)
            {
                if (kids[i].transform.parent == transform)
                    list.Add(kids[i]);
            }
            m_ChildCameras = list.ToArray();
        }

        public override void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            base.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            InvokeOnTransitionInExtensions(fromCam, worldUp, deltaTime);
            mActivationTime = CinemachineCore.CurrentTime;
            mCurrentInstruction = 0;
            LiveChild = null;
            mActiveBlend = null;
            m_TransitioningFrom = fromCam;
            InternalUpdateCameraState(worldUp, deltaTime);
        }

        public override void InternalUpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            if (!PreviousStateIsValid)
            {
                mCurrentInstruction = -1;
                mActiveBlend = null;
            }

            UpdateListOfChildren();
            AdvanceCurrentInstruction(deltaTime);

            CinemachineVirtualCameraBase best = null;
            if (m_Instructions != null && mCurrentInstruction >= 0 && mCurrentInstruction < m_Instructions.Length)
                best = m_Instructions[mCurrentInstruction].m_VirtualCamera;

            if (best != null)
            {
                if (!best.gameObject.activeInHierarchy)
                {
                    best.gameObject.SetActive(true);
                    best.UpdateCameraState(worldUp, deltaTime);
                }

                ICinemachineCamera previousCam = LiveChild;
                LiveChild = best;

                if (previousCam != LiveChild && LiveChild != null)
                {
                    LiveChild.OnTransitionFromCamera(previousCam, worldUp, deltaTime);
                    CinemachineCore.Instance.GenerateCameraActivationEvent(LiveChild, previousCam);

                    if (previousCam != null)
                    {
                        mActiveBlend = CreateBlend(
                            previousCam, LiveChild,
                            m_Instructions[mCurrentInstruction].m_Blend,
                            mActiveBlend);
                        if (mActiveBlend == null)
                            CinemachineCore.Instance.GenerateCameraCutEvent(LiveChild);
                    }
                }
            }

            if (mActiveBlend != null)
            {
                mActiveBlend.TimeInBlend += (deltaTime >= 0f) ? deltaTime : mActiveBlend.Duration;
                if (mActiveBlend.IsComplete)
                    mActiveBlend = null;
            }

            if (mActiveBlend != null)
            {
                mActiveBlend.UpdateCameraState(worldUp, deltaTime);
                m_State = mActiveBlend.State;
            }
            else if (LiveChild != null)
            {
                if (m_TransitioningFrom != null)
                    LiveChild.OnTransitionFromCamera(m_TransitioningFrom, worldUp, deltaTime);
                LiveChild.UpdateCameraState(worldUp, deltaTime);
                m_State = LiveChild.State;
            }
            m_TransitioningFrom = null;
            InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Finalize, ref m_State, deltaTime);
            PreviousStateIsValid = true;
        }

        private void AdvanceCurrentInstruction(float deltaTime)
        {
            if (m_ChildCameras == null || m_ChildCameras.Length == 0 || m_Instructions == null || m_Instructions.Length == 0)
            {
                mActivationTime = -1f;
                mCurrentInstruction = -1;
                mActiveBlend = null;
                return;
            }

            float now = CinemachineCore.CurrentTime;
            if (mActivationTime < 0f || mCurrentInstruction < 0)
            {
                mActivationTime = now;
                mCurrentInstruction = 0;
            }
            else if (mCurrentInstruction <= m_Instructions.Length - 1)
            {
                float holdTime = m_Instructions[mCurrentInstruction].m_Hold;
                if (mCurrentInstruction > 0)
                    holdTime += m_Instructions[mCurrentInstruction].m_Blend.BlendTime;
                if (now - mActivationTime >= Mathf.Max(0f, holdTime))
                {
                    if (mCurrentInstruction < m_Instructions.Length - 1)
                    {
                        ++mCurrentInstruction;
                        mActivationTime = now;
                    }
                    else if (m_Loop)
                    {
                        mCurrentInstruction = 0;
                        mActivationTime = now;
                    }
                }
            }
        }
    }
}
