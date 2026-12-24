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
    [AddComponentMenu("Cinemachine/CinemachineClearShot")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineClearShot.html")]
    public class CinemachineClearShot : CinemachineVirtualCameraBase
    {
        [Tooltip("Default object for the camera children to look at (the aim target), if not specified in a child camera. May be empty if all children specify targets of their own.")]
        [NoSaveDuringPlay]
        [VcamTargetProperty]
        public Transform m_LookAt;

        [Tooltip("Default object for the camera children wants to move with (the body target), if not specified in a child camera. May be empty if all children specify targets of their own.")]
        [NoSaveDuringPlay]
        [VcamTargetProperty]
        public Transform m_Follow;

        [Tooltip("When enabled, the current child camera and blend will be indicated in the game window, for debugging")]
        [NoSaveDuringPlay]
        public bool m_ShowDebugText = false;

        [SerializeField]
        [HideInInspector]
        internal CinemachineVirtualCameraBase[] m_ChildCameras;

        [Tooltip("Wait this many seconds before activating a new child camera")]
        public float m_ActivateAfter;

        [Tooltip("An active camera must be active for at least this many seconds")]
        public float m_MinDuration;

        [Tooltip("If checked, camera choice will be randomized if multiple cameras are equally desirable. Otherwise, child list order and child camera priority will be used.")]
        public bool m_RandomizeChoice = false;

        [CinemachineBlendDefinitionProperty]
        [Tooltip("The blend which is used if you don't explicitly define a blend between two Virtual Cameras")]
        public CinemachineBlendDefinition m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.Cut, 0.5f);

        [HideInInspector]
        public CinemachineBlenderSettings m_CustomBlends;

        private CameraState m_State = CameraState.Default;
        private float mActivationTime;
        private float mPendingActivationTime;
        private ICinemachineCamera mPendingCamera;
        private CinemachineBlend mActiveBlend;
        private bool mRandomizeNow;
        private CinemachineVirtualCameraBase[] m_RandomizedChilden;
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

        public CinemachineBlend ActiveBlend => mActiveBlend;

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

        public void OnTransformChildrenChanged()
        {
            InvalidateListOfChildren();
        }

        private void InvalidateListOfChildren()
        {
            m_ChildCameras = null;
            m_RandomizedChilden = null;
            LiveChild = null;
        }

        public void ResetRandomization()
        {
            m_RandomizedChilden = null;
            mRandomizeNow = true;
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
            mActivationTime = mPendingActivationTime = 0f;
            mPendingCamera = null;
            LiveChild = null;
            mActiveBlend = null;
        }

        public override void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            base.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            InvokeOnTransitionInExtensions(fromCam, worldUp, deltaTime);
            m_TransitioningFrom = fromCam;
            if (m_RandomizeChoice && mActiveBlend == null)
            {
                m_RandomizedChilden = null;
                LiveChild = null;
            }
            InternalUpdateCameraState(worldUp, deltaTime);
        }

        public override void InternalUpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            if (!PreviousStateIsValid)
                mActiveBlend = null;

            UpdateListOfChildren();

            // Update all active child cameras so ShotQuality is fresh
            if (m_ChildCameras != null)
            {
                for (int i = 0; i < m_ChildCameras.Length; ++i)
                {
                    var vcam = m_ChildCameras[i];
                    if (vcam != null && vcam.gameObject.activeInHierarchy && vcam.enabled)
                        vcam.UpdateCameraState(worldUp, deltaTime);
                }
            }

            ICinemachineCamera previousCam = LiveChild;
            LiveChild = ChooseCurrentCamera(worldUp);

            if (previousCam != LiveChild && LiveChild != null)
            {
                LiveChild.OnTransitionFromCamera(previousCam, worldUp, deltaTime);
                CinemachineCore.Instance.GenerateCameraActivationEvent(LiveChild, previousCam);

                if (previousCam != null)
                {
                    mActiveBlend = CreateBlend(
                        previousCam, LiveChild,
                        LookupBlend(previousCam, LiveChild),
                        mActiveBlend);
                    if (mActiveBlend == null)
                        CinemachineCore.Instance.GenerateCameraCutEvent(LiveChild);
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
                m_State = LiveChild.State;
            }
            m_TransitioningFrom = null;
            InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Finalize, ref m_State, deltaTime);
            PreviousStateIsValid = true;
        }

        private ICinemachineCamera ChooseCurrentCamera(Vector3 worldUp)
        {
            if (m_ChildCameras == null || m_ChildCameras.Length == 0)
            {
                mActivationTime = 0f;
                return null;
            }

            CinemachineVirtualCameraBase[] childCameras = m_ChildCameras;
            if (!m_RandomizeChoice)
            {
                m_RandomizedChilden = null;
            }
            else if (m_ChildCameras.Length > 1)
            {
                if (m_RandomizedChilden == null)
                    m_RandomizedChilden = Randomize(m_ChildCameras);
                childCameras = m_RandomizedChilden;
            }

            if (LiveChild != null && (!LiveChild.IsValid || !LiveChild.VirtualCameraGameObject.activeSelf))
                LiveChild = null;

            ICinemachineCamera best = LiveChild;
            for (int i = 0; i < childCameras.Length; ++i)
            {
                CinemachineVirtualCameraBase vcam = childCameras[i];
                if (vcam != null && vcam.gameObject.activeInHierarchy && vcam.enabled)
                {
                    if (best == null
                        || vcam.State.ShotQuality > best.State.ShotQuality
                        || (vcam.State.ShotQuality == best.State.ShotQuality && vcam.Priority > best.Priority)
                        || (m_RandomizeChoice && mRandomizeNow && (ICinemachineCamera)vcam != LiveChild
                            && vcam.State.ShotQuality == best.State.ShotQuality && vcam.Priority == best.Priority))
                    {
                        best = vcam;
                    }
                }
            }
            mRandomizeNow = false;

            float now = CinemachineCore.CurrentTime;
            if (mActivationTime != 0f)
            {
                if (LiveChild == best)
                {
                    mPendingActivationTime = 0f;
                    mPendingCamera = null;
                    return best;
                }
                if (PreviousStateIsValid && mPendingActivationTime != 0f && mPendingCamera == best)
                {
                    if ((now - mPendingActivationTime) > m_ActivateAfter && (now - mActivationTime) > m_MinDuration)
                    {
                        m_RandomizedChilden = null;
                        mActivationTime = now;
                        mPendingActivationTime = 0f;
                        mPendingCamera = null;
                        return best;
                    }
                    return LiveChild;
                }
            }

            mPendingActivationTime = 0f;
            mPendingCamera = null;

            if (PreviousStateIsValid && mActivationTime > 0f && (m_ActivateAfter > 0f || (now - mActivationTime) < m_MinDuration))
            {
                mPendingCamera = best;
                mPendingActivationTime = now;
                return LiveChild;
            }

            m_RandomizedChilden = null;
            mActivationTime = now;
            return best;
        }

        private static CinemachineVirtualCameraBase[] Randomize(CinemachineVirtualCameraBase[] src)
        {
            var dst = new CinemachineVirtualCameraBase[src.Length];
            Array.Copy(src, dst, src.Length);
            for (int i = dst.Length - 1; i > 0; --i)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var tmp = dst[i];
                dst[i] = dst[j];
                dst[j] = tmp;
            }
            return dst;
        }

        private CinemachineBlendDefinition LookupBlend(ICinemachineCamera fromKey, ICinemachineCamera toKey)
        {
            CinemachineBlendDefinition blend = m_DefaultBlend;
            if (m_CustomBlends != null)
            {
                string fromCameraName = (fromKey != null) ? fromKey.Name : string.Empty;
                string toCameraName = (toKey != null) ? toKey.Name : string.Empty;
                blend = m_CustomBlends.GetBlendForVirtualCameras(fromCameraName, toCameraName, blend);
            }
            if (CinemachineCore.GetBlendOverride != null)
                blend = CinemachineCore.GetBlendOverride(fromKey, toKey, blend, this);
            return blend;
        }
    }
}
