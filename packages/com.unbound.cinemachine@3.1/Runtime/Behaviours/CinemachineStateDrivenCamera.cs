#if CINEMACHINE_UNITY_ANIMATION
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineStateDrivenCamera : CinemachineCameraManagerBase
    {
        [FormerlySerializedAs("m_AnimatedTarget")]
        public Animator AnimatedTarget;

        [FormerlySerializedAs("m_LayerIndex")]
        public int LayerIndex = 0;

        [FormerlySerializedAs("m_Instructions")]
        public Instruction[] Instructions = Array.Empty<Instruction>();

        [HideInInspector]
        [SerializeField]
        private List<ParentHash> HashOfParent = new List<ParentHash>();

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("m_LookAt")]
        private Transform m_LegacyLookAt;

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("m_Follow")]
        private Transform m_LegacyFollow;

        [Serializable]
        public partial struct Instruction
        {
            [FormerlySerializedAs("m_FullHash")]
            public int FullHash;
            [FormerlySerializedAs("m_VirtualCamera")]
            public CinemachineVirtualCameraBase Camera;
            [FormerlySerializedAs("m_ActivateAfter")]
            public float ActivateAfter;
            [FormerlySerializedAs("m_MinDuration")]
            public float MinDuration;
        }

        [Serializable]
        internal partial struct ParentHash
        {
            public int Hash;
            public int HashOfParent;
        }

        private float m_ActivationTime;

        public CinemachineStateDrivenCamera() { }

        protected override void Reset()
        {
            base.Reset();
            LayerIndex = 0;
            Instructions = Array.Empty<Instruction>();
        }

        public void CancelWait()
        {
            m_ActivationTime = -1000f;
        }

        protected internal override void PerformLegacyUpgrade(int streamedVersion) { }

        protected override CinemachineVirtualCameraBase ChooseCurrentCamera(Vector3 worldUp, float deltaTime)
        {
            if (Instructions == null || Instructions.Length == 0)
                return null;

            int stateHash = 0;
            if (AnimatedTarget != null && AnimatedTarget.isActiveAndEnabled && LayerIndex >= 0 && LayerIndex < AnimatedTarget.layerCount)
            {
                stateHash = AnimatedTarget.GetCurrentAnimatorStateInfo(LayerIndex).fullPathHash;
            }

            CinemachineVirtualCameraBase defaultCam = null;
            for (int i = 0; i < Instructions.Length; i++)
            {
                ref readonly var inst = ref Instructions[i];
                if (inst.FullHash == stateHash && inst.Camera != null)
                    return inst.Camera;
                if (inst.FullHash == 0 && defaultCam == null)
                    defaultCam = inst.Camera;
            }
            return defaultCam ?? (ChildCameras.Count > 0 ? ChildCameras[0] : null);
        }
    }
}
#endif
