using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineSequencerCamera : CinemachineCameraManagerBase
    {
        [FormerlySerializedAs("m_Loop")]
        public bool Loop = false;

        [FormerlySerializedAs("m_Instructions")]
        public List<Instruction> Instructions = new List<Instruction>();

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
            [FormerlySerializedAs("m_VirtualCamera")]
            public CinemachineVirtualCameraBase Camera;
            [FormerlySerializedAs("m_Hold")]
            public float Hold;
            [FormerlySerializedAs("m_Blend")]
            public CinemachineBlendDefinition Blend;

            public void Validate()
            {
                Hold = Mathf.Max(0f, Hold);
            }
        }

        private int m_CurrentInstruction = -1;
        private float m_ActivationTime;

        public CinemachineSequencerCamera() { }

        protected override void Reset()
        {
            base.Reset();
            Loop = false;
            Instructions = new List<Instruction>();
        }

        protected internal override void PerformLegacyUpgrade(int streamedVersion) { }
        protected override bool UpdateCameraCache() => base.UpdateCameraCache();

        public override void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            base.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            m_CurrentInstruction = -1;
            m_ActivationTime = CinemachineCore.CurrentTime;
        }

        protected override CinemachineBlendDefinition LookupBlend(ICinemachineCamera outgoing, ICinemachineCamera incoming)
        {
            if (Instructions != null && m_CurrentInstruction >= 0 && m_CurrentInstruction < Instructions.Count)
                return Instructions[m_CurrentInstruction].Blend;
            return base.LookupBlend(outgoing, incoming);
        }

        protected override CinemachineVirtualCameraBase ChooseCurrentCamera(Vector3 worldUp, float deltaTime)
        {
            if (Instructions == null || Instructions.Count == 0)
                return null;

            float now = CinemachineCore.CurrentTime;
            if (m_CurrentInstruction < 0)
            {
                m_CurrentInstruction = 0;
                m_ActivationTime = now;
            }
            else if (deltaTime >= 0f)
            {
                float hold = Instructions[m_CurrentInstruction].Hold;
                if (now - m_ActivationTime >= hold)
                {
                    int next = m_CurrentInstruction + 1;
                    if (next < Instructions.Count)
                    {
                        m_CurrentInstruction = next;
                        m_ActivationTime = now;
                    }
                    else if (Loop)
                    {
                        m_CurrentInstruction = 0;
                        m_ActivationTime = now;
                    }
                }
            }
            return Instructions[m_CurrentInstruction].Camera;
        }
    }
}
