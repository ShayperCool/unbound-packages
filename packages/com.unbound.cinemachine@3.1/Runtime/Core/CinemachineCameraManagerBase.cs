using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    public abstract partial class CinemachineCameraManagerBase : CinemachineVirtualCameraBase, ICinemachineMixer
    {
        public DefaultTargetSettings DefaultTarget;

        [FormerlySerializedAs("m_DefaultBlend")]
        public CinemachineBlendDefinition DefaultBlend = new CinemachineBlendDefinition(
            CinemachineBlendDefinition.Styles.EaseInOut, 0.5f);

        [FormerlySerializedAs("m_CustomBlends")]
        public CinemachineBlenderSettings CustomBlends;

        [Serializable]
        public partial struct DefaultTargetSettings
        {
            public bool Enabled;
            public CameraTarget Target;
        }

        private readonly List<CinemachineVirtualCameraBase> m_ChildCameras = new List<CinemachineVirtualCameraBase>(8);
        private bool m_CacheDirty = true;
        private ICinemachineCamera m_LiveChild;
        private readonly CinemachineBlend m_ActiveBlend = new CinemachineBlend();
        private bool m_IsBlending;
        private CameraState m_State = CameraState.Default;
        private readonly Stack<CinemachineBlend> m_BlendPool = new Stack<CinemachineBlend>(4);
        private readonly Stack<NestedBlendSource> m_NestedPool = new Stack<NestedBlendSource>(4);

        public List<CinemachineVirtualCameraBase> ChildCameras
        {
            get
            {
                UpdateCameraCache();
                return m_ChildCameras;
            }
        }

        public ICinemachineCamera LiveChild => m_LiveChild;

        public CinemachineBlend ActiveBlend
        {
            get => m_IsBlending ? m_ActiveBlend : null;
            set
            {
                if (value == null)
                {
                    ReleaseNestedSources(m_ActiveBlend);
                    m_ActiveBlend.ClearBlend();
                    m_IsBlending = false;
                }
                else
                {
                    m_ActiveBlend.CopyFrom(value);
                    m_IsBlending = m_ActiveBlend.IsValid && !m_ActiveBlend.IsComplete;
                }
            }
        }

        public bool IsBlending => m_IsBlending && !m_ActiveBlend.IsComplete;

        public override string Description => m_LiveChild != null ? m_LiveChild.Name : "(none)";
        public override CameraState State => m_State;

        public override Transform Follow
        {
            get => DefaultTarget.Enabled ? DefaultTarget.Target.TrackingTarget : null;
            set
            {
                DefaultTarget.Enabled = value != null;
                DefaultTarget.Target.TrackingTarget = value;
            }
        }

        public override Transform LookAt
        {
            get => DefaultTarget.Enabled
                ? (DefaultTarget.Target.CustomLookAtTarget ? DefaultTarget.Target.LookAtTarget : DefaultTarget.Target.TrackingTarget)
                : null;
            set
            {
                DefaultTarget.Enabled = value != null;
                DefaultTarget.Target.CustomLookAtTarget = true;
                DefaultTarget.Target.LookAtTarget = value;
            }
        }

        public override bool PreviousStateIsValid
        {
            get => base.PreviousStateIsValid;
            set
            {
                base.PreviousStateIsValid = value;
                if (!value)
                    ResetLiveChild();
            }
        }

        protected virtual void Reset()
        {
            DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.5f);
            InvalidateCameraCache();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            InvalidateCameraCache();
        }

        protected override void OnDisable()
        {
            ResetLiveChild();
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            ResetLiveChild();
            m_BlendPool.Clear();
            m_NestedPool.Clear();
            base.OnDestroy();
        }

        protected virtual void OnTransformChildrenChanged()
        {
            InvalidateCameraCache();
        }

        public void InvalidateCameraCache()
        {
            m_CacheDirty = true;
        }

        protected virtual bool UpdateCameraCache()
        {
            if (!m_CacheDirty)
                return true;
            m_CacheDirty = false;
            m_ChildCameras.Clear();
            int count = transform.childCount;
            for (int i = 0; i < count; i++)
            {
                var child = transform.GetChild(i).GetComponent<CinemachineVirtualCameraBase>();
                if (child != null)
                    m_ChildCameras.Add(child);
            }
            return true;
        }

        public virtual bool IsLiveChild(ICinemachineCamera cam, bool dominantChildOnly = false)
        {
            if (cam == null) return false;
            if (ReferenceEquals(cam, m_LiveChild)) return true;
            if (!dominantChildOnly && m_IsBlending && m_ActiveBlend.Uses(cam)) return true;
            return false;
        }

        protected void ResetLiveChild()
        {
            ReleaseNestedSources(m_ActiveBlend);
            m_LiveChild = null;
            m_ActiveBlend.ClearBlend();
            m_IsBlending = false;
        }

        protected virtual CinemachineBlendDefinition LookupBlend(ICinemachineCamera outgoing, ICinemachineCamera incoming)
        {
            return CinemachineBlenderSettings.LookupBlend(outgoing, incoming, DefaultBlend, CustomBlends, this);
        }

        protected void SetLiveChild(ICinemachineCamera activeCamera, Vector3 worldUp, float deltaTime)
        {
            if (ReferenceEquals(activeCamera, m_LiveChild))
                return;

            ICinemachineCamera prev = m_LiveChild;
            m_LiveChild = activeCamera;

            if (activeCamera == null)
            {
                if (m_IsBlending)
                    FinishChildBlend();
                else if (prev != null)
                    CinemachineCore.CameraDeactivatedEvent?.Invoke(this, prev);
                return;
            }

            CinemachineBlendDefinition def = (prev == null || deltaTime < 0f)
                ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f)
                : LookupBlend(prev, activeCamera);

            float duration = def.BlendTime;
            bool isCut = prev == null || duration <= 0.0001f || deltaTime < 0f;

            if (isCut)
            {
                if (m_IsBlending)
                {
                    ICinemachineCamera oldOut = m_ActiveBlend.CamA;
                    ICinemachineCamera oldIn = m_ActiveBlend.CamB;
                    m_IsBlending = false;
                    m_ActiveBlend.ClearBlend();
                    CinemachineCore.BlendFinishedEvent?.Invoke(this, oldIn);
                    NotifyDeactivatedRecursive(oldOut, activeCamera);
                    ReleaseNestedSource(oldOut);
                }

                if (activeCamera is CinemachineVirtualCameraBase v)
                    v.OnTransitionFromCamera(prev, worldUp, deltaTime);

                var evt = new ICinemachineCamera.ActivationEventParams
                {
                    Origin = this,
                    IncomingCamera = activeCamera,
                    OutgoingCamera = prev,
                    IsCut = true,
                };
                activeCamera.OnCameraActivated(evt);
                CinemachineCore.CameraActivatedEvent?.Invoke(evt);
                if (prev != null)
                    CinemachineCore.CameraDeactivatedEvent?.Invoke(this, prev);
            }
            else
            {
                ICinemachineCamera outgoing;
                if (m_IsBlending && !m_ActiveBlend.IsComplete)
                {
                    if (ReferenceEquals(activeCamera, m_ActiveBlend.CamA))
                        duration *= Mathf.Clamp01(m_ActiveBlend.BlendWeight);
                    CinemachineBlend nested = RentBlend();
                    nested.CopyFrom(m_ActiveBlend);
                    outgoing = RentNested(nested);
                }
                else
                {
                    outgoing = prev;
                }

                if (activeCamera is CinemachineVirtualCameraBase vcam)
                    vcam.OnTransitionFromCamera(outgoing, worldUp, deltaTime);

                m_ActiveBlend.CamA = outgoing;
                m_ActiveBlend.CamB = activeCamera;
                m_ActiveBlend.BlendCurve = def.BlendCurve;
                m_ActiveBlend.Duration = Mathf.Max(0.0001f, duration);
                m_ActiveBlend.TimeInBlend = 0f;
                m_ActiveBlend.CustomBlender = CinemachineCore.GetCustomBlender != null
                    ? CinemachineCore.GetCustomBlender(outgoing, activeCamera)
                    : null;
                m_IsBlending = true;

                CinemachineCore.BlendCreatedEvent?.Invoke(new CinemachineCore.BlendEventParams
                {
                    Origin = this,
                    Blend = m_ActiveBlend,
                });

                var evt = new ICinemachineCamera.ActivationEventParams
                {
                    Origin = this,
                    IncomingCamera = activeCamera,
                    OutgoingCamera = outgoing,
                    IsCut = false,
                };
                activeCamera.OnCameraActivated(evt);
                CinemachineCore.CameraActivatedEvent?.Invoke(evt);
            }
        }

        private void FinishChildBlend()
        {
            ICinemachineCamera outgoing = m_ActiveBlend.CamA;
            ICinemachineCamera incoming = m_ActiveBlend.CamB;
            m_IsBlending = false;
            m_ActiveBlend.ClearBlend();
            CinemachineCore.BlendFinishedEvent?.Invoke(this, incoming);
            NotifyDeactivatedRecursive(outgoing, incoming);
            ReleaseNestedSource(outgoing);
        }

        private void NotifyDeactivatedRecursive(ICinemachineCamera cam, ICinemachineCamera exclude)
        {
            if (cam == null) return;
            if (cam is NestedBlendSource nbs && nbs.Blend != null)
            {
                NotifyDeactivatedRecursive(nbs.Blend.CamA, exclude);
                NotifyDeactivatedRecursive(nbs.Blend.CamB, exclude);
                return;
            }
            if (!ReferenceEquals(cam, exclude))
                CinemachineCore.CameraDeactivatedEvent?.Invoke(this, cam);
        }

        private CinemachineBlend RentBlend() => m_BlendPool.Count > 0 ? m_BlendPool.Pop() : new CinemachineBlend();

        private NestedBlendSource RentNested(CinemachineBlend b)
        {
            if (m_NestedPool.Count > 0)
            {
                var n = m_NestedPool.Pop();
                n.SetBlend(b);
                return n;
            }
            return new NestedBlendSource(b);
        }

        private void ReleaseNestedSources(CinemachineBlend blend)
        {
            if (blend == null) return;
            ReleaseNestedSource(blend.CamA);
            ReleaseNestedSource(blend.CamB);
        }

        private void ReleaseNestedSource(ICinemachineCamera cam)
        {
            if (cam is NestedBlendSource nbs)
            {
                var inner = nbs.Blend;
                if (inner != null)
                {
                    ReleaseNestedSources(inner);
                    inner.ClearBlend();
                    if (m_BlendPool.Count < 8)
                        m_BlendPool.Push(inner);
                }
                nbs.SetBlend(null);
                if (m_NestedPool.Count < 8)
                    m_NestedPool.Push(nbs);
            }
        }

        protected void FinalizeCameraState(float deltaTime)
        {
            InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Finalize, ref m_State, deltaTime);
            PreviousStateIsValid = true;
        }

        protected abstract CinemachineVirtualCameraBase ChooseCurrentCamera(Vector3 worldUp, float deltaTime);

        public override void InternalUpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            UpdateCameraCache();
            var chosen = ChooseCurrentCamera(worldUp, deltaTime);
            SetLiveChild(chosen, worldUp, deltaTime);

            if (m_IsBlending)
            {
                if (deltaTime > 0f)
                    m_ActiveBlend.TimeInBlend += deltaTime;
                m_ActiveBlend.UpdateCameraState(worldUp, deltaTime);
                m_State = m_ActiveBlend.State;
                if (m_ActiveBlend.IsComplete)
                    FinishChildBlend();
            }
            else if (m_LiveChild != null && m_LiveChild.IsValid)
            {
                m_LiveChild.UpdateCameraState(worldUp, deltaTime);
                m_State = m_LiveChild.State;
            }
            else
            {
                m_State = CameraState.Default;
                m_State.RawPosition = transform.position;
                m_State.RawOrientation = transform.rotation;
            }

            FinalizeCameraState(deltaTime);
        }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            UpdateCameraCache();
            for (int i = 0; i < m_ChildCameras.Count; i++)
            {
                if (m_ChildCameras[i] != null)
                    m_ChildCameras[i].OnTargetObjectWarped(target, positionDelta);
            }
            base.OnTargetObjectWarped(target, positionDelta);
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            UpdateCameraCache();
            for (int i = 0; i < m_ChildCameras.Count; i++)
            {
                if (m_ChildCameras[i] != null)
                    m_ChildCameras[i].ForceCameraPosition(pos, rot);
            }
            base.ForceCameraPosition(pos, rot);
        }

        public override void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            base.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            if (m_LiveChild is CinemachineVirtualCameraBase vcam)
                vcam.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
        }
    }
}
