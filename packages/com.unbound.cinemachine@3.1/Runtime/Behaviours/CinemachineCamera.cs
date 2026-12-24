using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed partial class CinemachineCamera : CinemachineVirtualCameraBase
    {
        public CameraTarget Target;
        public LensSettings Lens = LensSettings.Default;
        public CinemachineCore.BlendHints BlendHint;

        private CameraState m_State = CameraState.Default;
        private readonly CinemachineComponentBase[] m_Pipeline = new CinemachineComponentBase[4];
        private readonly List<CinemachineComponentBase> m_ScratchComponents = new List<CinemachineComponentBase>(4);
        private bool m_PipelineDirty = true;

        public CinemachineCamera() { }

        public override CameraState State => m_State;

        public override Transform Follow
        {
            get => Target.TrackingTarget;
            set
            {
                Target.TrackingTarget = value;
                m_TargetPoseCacheActive = false;
                m_CachedResolvedFollow = null;
                if (!Target.CustomLookAtTarget)
                    m_CachedResolvedLookAt = null;
            }
        }

        public override Transform LookAt
        {
            get => Target.CustomLookAtTarget ? Target.LookAtTarget : Target.TrackingTarget;
            set
            {
                Target.CustomLookAtTarget = true;
                Target.LookAtTarget = value;
                m_TargetPoseCacheActive = false;
                m_CachedResolvedLookAt = null;
            }
        }

        internal void InvalidateComponentPipeline()
        {
            m_PipelineDirty = true;
        }

        private void UpdateComponentPipeline()
        {
            if (!m_PipelineDirty)
                return;
            m_PipelineDirty = false;
            m_Pipeline[0] = null;
            m_Pipeline[1] = null;
            m_Pipeline[2] = null;
            m_Pipeline[3] = null;

            m_ScratchComponents.Clear();
            GetComponents(m_ScratchComponents);
            for (int i = 0; i < m_ScratchComponents.Count; i++)
            {
                var c = m_ScratchComponents[i];
                if (c == null || !c.enabled)
                    continue;
                int stageIdx = (int)c.Stage;
                if (stageIdx >= 0 && stageIdx < 4 && m_Pipeline[stageIdx] == null)
                    m_Pipeline[stageIdx] = c;
            }
        }

        public override CinemachineComponentBase GetCinemachineComponent(CinemachineCore.Stage stage)
        {
            UpdateComponentPipeline();
            int idx = (int)stage;
            return idx >= 0 && idx < 4 ? m_Pipeline[idx] : null;
        }

        public override float GetMaxDampTime()
        {
            UpdateComponentPipeline();
            float maxDamp = base.GetMaxDampTime();
            for (int i = 0; i < 4; i++)
            {
                var c = m_Pipeline[i];
                if (c != null && c.IsValid)
                    maxDamp = Mathf.Max(maxDamp, c.GetMaxDampTime());
            }
            return maxDamp;
        }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            UpdateComponentPipeline();
            for (int i = 0; i < 4; i++)
            {
                var c = m_Pipeline[i];
                if (c != null)
                    c.OnTargetObjectWarped(target, positionDelta);
            }
            base.OnTargetObjectWarped(target, positionDelta);
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            UpdateComponentPipeline();
            m_State.RawPosition = pos;
            m_State.RawOrientation = rot;
            transform.SetPositionAndRotation(pos, rot);
            for (int i = 0; i < 4; i++)
            {
                var c = m_Pipeline[i];
                if (c != null)
                    c.ForceCameraPosition(pos, rot);
            }
            base.ForceCameraPosition(pos, rot);
        }

        public override void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            UpdateComponentPipeline();
            if (fromCam != null && (BlendHint & CinemachineCore.BlendHints.InheritPosition) != 0)
            {
                transform.position = fromCam.State.RawPosition;
                PreviousStateIsValid = false;
            }
            for (int i = 0; i < 4; i++)
            {
                var c = m_Pipeline[i];
                if (c != null)
                    c.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            }
            base.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
        }

        public override void InternalUpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            UpdateComponentPipeline();

            if (!PreviousStateIsValid)
                deltaTime = -1f;

            m_State = PullStateFromVirtualCamera(worldUp, ref Lens);
            if (m_TargetPoseCacheActive)
            {
                if (m_CachedResolvedLookAt != null)
                    m_State.ReferenceLookAt = m_CachedLookAtPos;
            }
            else
            {
                var lookAt = ResolveLookAt(LookAt);
                if (lookAt != null)
                    m_State.ReferenceLookAt = lookAt.position;
            }

            m_State.BlendHint = (CameraState.BlendHints)((int)BlendHint);

            var body = m_Pipeline[(int)CinemachineCore.Stage.Body];
            var aim = m_Pipeline[(int)CinemachineCore.Stage.Aim];
            var noise = m_Pipeline[(int)CinemachineCore.Stage.Noise];
            var finalize = m_Pipeline[(int)CinemachineCore.Stage.Finalize];

            bool bodyValid = !ReferenceEquals(body, null) && body.IsValid;
            bool aimValid = !ReferenceEquals(aim, null) && aim.IsValid;
            bool noiseValid = !ReferenceEquals(noise, null) && noise.IsValid;
            bool finalizeValid = !ReferenceEquals(finalize, null) && finalize.IsValid;

            // Pre-pipeline callbacks
            if (bodyValid) body.PrePipelineMutateCameraState(ref m_State, deltaTime);
            if (aimValid) aim.PrePipelineMutateCameraState(ref m_State, deltaTime);
            if (noiseValid) noise.PrePipelineMutateCameraState(ref m_State, deltaTime);
            if (finalizeValid) finalize.PrePipelineMutateCameraState(ref m_State, deltaTime);
            InvokePrePipelineMutateCameraStateCallback(this, ref m_State, deltaTime);

            bool bodyAfterAim = bodyValid && body.BodyAppliesAfterAim;
            if (bodyAfterAim)
            {
                if (aimValid)
                    aim.MutateCameraState(ref m_State, deltaTime);
                InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Aim, ref m_State, deltaTime);

                body.MutateCameraState(ref m_State, deltaTime);
                InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Body, ref m_State, deltaTime);
            }
            else
            {
                if (bodyValid)
                    body.MutateCameraState(ref m_State, deltaTime);
                InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Body, ref m_State, deltaTime);

                if (aimValid)
                    aim.MutateCameraState(ref m_State, deltaTime);
                InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Aim, ref m_State, deltaTime);
            }

            if (noiseValid)
                noise.MutateCameraState(ref m_State, deltaTime);
            InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Noise, ref m_State, deltaTime);

            if (finalizeValid)
                finalize.MutateCameraState(ref m_State, deltaTime);
            InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Finalize, ref m_State, deltaTime);

            // Push raw state back to transform
            Transform tf = m_CachedTransform;
            if (ReferenceEquals(tf, null))
                m_CachedTransform = tf = transform;
            bool writePos = (m_State.BlendHint & CameraState.BlendHints.NoPosition) == 0;
            bool writeRot = (m_State.BlendHint & CameraState.BlendHints.NoOrientation) == 0;
            if (writePos && writeRot)
                tf.SetPositionAndRotation(m_State.RawPosition, m_State.RawOrientation);
            else if (writePos)
                tf.position = m_State.RawPosition;
            else if (writeRot)
                tf.rotation = m_State.RawOrientation;

            PreviousStateIsValid = true;
        }
    }
}
