// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_UNITY_ANIMATION
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [DisallowMultipleComponent]
    [ExcludeFromPreset]
    [ExecuteAlways]
    [AddComponentMenu("Cinemachine/CinemachineStateDrivenCamera")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineStateDrivenCamera.html")]
    public class CinemachineStateDrivenCamera : CinemachineVirtualCameraBase
    {
        [Serializable]
        public struct Instruction
        {
            [Tooltip("The full hash of the animation state")]
            public int m_FullHash;

            [Tooltip("The virtual camera to activate when the animation state becomes active")]
            public CinemachineVirtualCameraBase m_VirtualCamera;

            [Tooltip("How long to wait (in seconds) before activating the virtual camera. This filters out very short state durations")]
            public float m_ActivateAfter;

            [Tooltip("The minimum length of time (in seconds) to keep a virtual camera active")]
            public float m_MinDuration;
        }

        [Serializable]
        internal struct ParentHash
        {
            public int m_Hash;
            public int m_ParentHash;

            public ParentHash(int h, int p)
            {
                m_Hash = h;
                m_ParentHash = p;
            }
        }

        private struct HashPair : IEquatable<HashPair>
        {
            public int parentHash;
            public int hash;

            public bool Equals(HashPair other) => parentHash == other.parentHash && hash == other.hash;
            public override bool Equals(object obj) => obj is HashPair other && Equals(other);
            public override int GetHashCode() => (parentHash * 397) ^ hash;
        }

        [Tooltip("Default object for the camera children to look at (the aim target), if not specified in a child camera. May be empty if all of the children define targets of their own.")]
        [NoSaveDuringPlay]
        [VcamTargetProperty]
        public Transform m_LookAt;

        [Tooltip("Default object for the camera children wants to move with (the body target), if not specified in a child camera. May be empty if all of the children define targets of their own.")]
        [NoSaveDuringPlay]
        [VcamTargetProperty]
        public Transform m_Follow;

        [Space]
        [Tooltip("The state machine whose state changes will drive this camera's choice of active child")]
        [NoSaveDuringPlay]
        public Animator m_AnimatedTarget;

        [Tooltip("Which layer in the target state machine to observe")]
        [NoSaveDuringPlay]
        public int m_LayerIndex;

        [Tooltip("When enabled, the current child camera and blend will be indicated in the game window, for debugging")]
        public bool m_ShowDebugText = false;

        [SerializeField]
        [HideInInspector]
        internal CinemachineVirtualCameraBase[] m_ChildCameras;

        [Tooltip("The set of instructions associating virtual cameras with states. These instructions are used to choose the live child at any given moment")]
        public Instruction[] m_Instructions = Array.Empty<Instruction>();

        [CinemachineBlendDefinitionProperty]
        [Tooltip("The blend which is used if you don't explicitly define a blend between two Virtual Camera children")]
        public CinemachineBlendDefinition m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut, 0.5f);

        [Tooltip("This is the asset which contains custom settings for specific child blends")]
        public CinemachineBlenderSettings m_CustomBlends;

        [HideInInspector]
        [SerializeField]
        internal ParentHash[] m_ParentHash;

        private CameraState m_State = CameraState.Default;
        private float mActivationTime;
        private Instruction mActiveInstruction;
        private float mPendingActivationTime;
        private Instruction mPendingInstruction;
        private CinemachineBlend mActiveBlend;
        private Dictionary<int, int> mInstructionDictionary;
        private Dictionary<int, int> mStateParentLookup;
        private Dictionary<HashPair, int> m_FakeHashCache;
        private readonly List<AnimatorClipInfo> m_clipInfoList = new List<AnimatorClipInfo>();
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

        public static int CreateFakeHash(int parentHash, AnimationClip clip)
        {
            return Animator.StringToHash(parentHash + "_" + (clip != null ? clip.name : ""));
        }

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
            LiveChild = null;
        }

        private void UpdateListOfChildren()
        {
            if (m_ChildCameras != null && mInstructionDictionary != null && mStateParentLookup != null)
                return;

            var list = new List<CinemachineVirtualCameraBase>();
            var kids = GetComponentsInChildren<CinemachineVirtualCameraBase>(true);
            for (int i = 0; i < kids.Length; ++i)
            {
                if (kids[i].transform.parent == transform)
                    list.Add(kids[i]);
            }
            m_ChildCameras = list.ToArray();
            ValidateInstructions();
        }

        internal void ValidateInstructions()
        {
            if (m_Instructions == null)
                m_Instructions = Array.Empty<Instruction>();

            mInstructionDictionary = new Dictionary<int, int>(m_Instructions.Length);
            for (int i = 0; i < m_Instructions.Length; ++i)
            {
                if (m_Instructions[i].m_VirtualCamera != null && m_Instructions[i].m_VirtualCamera.transform.parent != transform)
                    m_Instructions[i].m_VirtualCamera = null;
                mInstructionDictionary[m_Instructions[i].m_FullHash] = i;
            }

            mStateParentLookup = new Dictionary<int, int>();
            if (m_ParentHash != null)
            {
                for (int i = 0; i < m_ParentHash.Length; ++i)
                    mStateParentLookup[m_ParentHash[i].m_Hash] = m_ParentHash[i].m_ParentHash;
            }
            mActivationTime = mPendingActivationTime = 0f;
            mActiveBlend = null;
        }

        public override void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            base.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            InvokeOnTransitionInExtensions(fromCam, worldUp, deltaTime);
            m_TransitioningFrom = fromCam;
            InternalUpdateCameraState(worldUp, deltaTime);
        }

        public override void InternalUpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            UpdateListOfChildren();

            CinemachineVirtualCameraBase best = ChooseCurrentCamera();
            if (best != null && !best.gameObject.activeInHierarchy)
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
                LiveChild.UpdateCameraState(worldUp, deltaTime);
                m_State = LiveChild.State;
            }

            m_TransitioningFrom = null;
            InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Finalize, ref m_State, deltaTime);
            PreviousStateIsValid = true;
        }

        private int LookupFakeHash(int parentHash, AnimationClip clip)
        {
            if (m_FakeHashCache == null)
                m_FakeHashCache = new Dictionary<HashPair, int>();
            HashPair key = new HashPair
            {
                parentHash = parentHash,
                hash = clip != null ? clip.GetInstanceID() : 0
            };
            if (!m_FakeHashCache.TryGetValue(key, out int fakeHash))
            {
                fakeHash = CreateFakeHash(parentHash, clip);
                m_FakeHashCache[key] = fakeHash;
            }
            return fakeHash;
        }

        private CinemachineVirtualCameraBase ChooseCurrentCamera()
        {
            if (m_ChildCameras == null || m_ChildCameras.Length == 0)
            {
                mActivationTime = 0f;
                return null;
            }

            CinemachineVirtualCameraBase defaultCam = m_ChildCameras[0];
            if (m_Instructions == null || m_Instructions.Length == 0)
            {
                mActivationTime = 0f;
                return defaultCam;
            }

            // Rebuild instruction lookup if array changed at runtime
            if (mInstructionDictionary == null || mInstructionDictionary.Count != m_Instructions.Length)
                ValidateInstructions();

            int hash = GetClipHash(m_LayerIndex, m_clipInfoList);
            while (hash != 0 && !mInstructionDictionary.ContainsKey(hash))
            {
                hash = mStateParentLookup != null && mStateParentLookup.TryGetValue(hash, out int parent) ? parent : 0;
            }

            float now = CinemachineCore.CurrentTime;
            if (mActivationTime != 0f)
            {
                if (mActiveInstruction.m_FullHash == hash)
                {
                    mPendingActivationTime = 0f;
                    return mActiveInstruction.m_VirtualCamera;
                }
                if (PreviousStateIsValid && mPendingActivationTime != 0f && mPendingInstruction.m_FullHash == hash)
                {
                    if ((now - mPendingActivationTime) > mPendingInstruction.m_ActivateAfter
                        && ((now - mActivationTime) > mActiveInstruction.m_MinDuration || mPendingInstruction.m_VirtualCamera.Priority > mActiveInstruction.m_VirtualCamera.Priority))
                    {
                        mActiveInstruction = mPendingInstruction;
                        mActivationTime = now;
                        mPendingActivationTime = 0f;
                    }
                    return mActiveInstruction.m_VirtualCamera;
                }
            }

            mPendingActivationTime = 0f;
            if (!mInstructionDictionary.TryGetValue(hash, out int idx))
            {
                if (mActivationTime != 0f)
                    return mActiveInstruction.m_VirtualCamera;
                return defaultCam;
            }

            Instruction newInstr = m_Instructions[idx];
            if (newInstr.m_VirtualCamera == null)
                newInstr.m_VirtualCamera = defaultCam;

            if (PreviousStateIsValid && mActivationTime > 0f && (newInstr.m_ActivateAfter > 0f || ((now - mActivationTime) < mActiveInstruction.m_MinDuration && newInstr.m_VirtualCamera.Priority <= mActiveInstruction.m_VirtualCamera.Priority)))
            {
                mPendingInstruction = newInstr;
                mPendingActivationTime = now;
                if (mActivationTime != 0f)
                    return mActiveInstruction.m_VirtualCamera;
                return defaultCam;
            }

            mActiveInstruction = newInstr;
            mActivationTime = now;
            return mActiveInstruction.m_VirtualCamera;
        }

        private int GetClipHash(int layerIndex, List<AnimatorClipInfo> clipInfoList)
        {
            if (m_AnimatedTarget == null || !m_AnimatedTarget.gameObject.activeSelf
                || m_AnimatedTarget.runtimeAnimatorController == null
                || layerIndex < 0 || layerIndex >= m_AnimatedTarget.layerCount)
            {
                return 0;
            }

            int hash;
            if (m_AnimatedTarget.IsInTransition(layerIndex))
            {
                AnimatorStateInfo info = m_AnimatedTarget.GetNextAnimatorStateInfo(layerIndex);
                hash = info.fullPathHash;
                if (m_AnimatedTarget.GetNextAnimatorClipInfoCount(layerIndex) > 1)
                {
                    m_AnimatedTarget.GetNextAnimatorClipInfo(layerIndex, clipInfoList);
                    hash = GetWeightedClipHash(hash, clipInfoList);
                }
            }
            else
            {
                AnimatorStateInfo info = m_AnimatedTarget.GetCurrentAnimatorStateInfo(layerIndex);
                hash = info.fullPathHash;
                if (m_AnimatedTarget.GetCurrentAnimatorClipInfoCount(layerIndex) > 1)
                {
                    m_AnimatedTarget.GetCurrentAnimatorClipInfo(layerIndex, clipInfoList);
                    hash = GetWeightedClipHash(hash, clipInfoList);
                }
            }
            return hash;
        }

        private int GetWeightedClipHash(int parentHash, List<AnimatorClipInfo> clipInfoList)
        {
            int bestClip = -1;
            for (int i = 0; i < clipInfoList.Count; ++i)
            {
                if (bestClip < 0 || clipInfoList[i].weight > clipInfoList[bestClip].weight)
                    bestClip = i;
            }
            if (bestClip >= 0 && clipInfoList[bestClip].weight > 0f)
                return LookupFakeHash(parentHash, clipInfoList[bestClip].clip);
            return parentHash;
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
#endif
