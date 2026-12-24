using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineMixingCamera : CinemachineCameraManagerBase
    {
        public const int MaxCameras = 8;

        [FormerlySerializedAs("m_Weight0")] public float Weight0 = 0.5f;
        [FormerlySerializedAs("m_Weight1")] public float Weight1 = 0.5f;
        [FormerlySerializedAs("m_Weight2")] public float Weight2 = 0.5f;
        [FormerlySerializedAs("m_Weight3")] public float Weight3 = 0.5f;
        [FormerlySerializedAs("m_Weight4")] public float Weight4 = 0.5f;
        [FormerlySerializedAs("m_Weight5")] public float Weight5 = 0.5f;
        [FormerlySerializedAs("m_Weight6")] public float Weight6 = 0.5f;
        [FormerlySerializedAs("m_Weight7")] public float Weight7 = 0.5f;

        private CameraState m_MixState = CameraState.Default;

        public CinemachineMixingCamera() { }

        public override CameraState State => m_MixState;
        public override string Description => "MixingCamera";

        protected override void Reset()
        {
            base.Reset();
            Weight0 = Weight1 = Weight2 = Weight3 = Weight4 = Weight5 = Weight6 = Weight7 = 0.5f;
        }

        public float GetWeight(int index)
        {
            switch (index)
            {
                case 0: return Weight0;
                case 1: return Weight1;
                case 2: return Weight2;
                case 3: return Weight3;
                case 4: return Weight4;
                case 5: return Weight5;
                case 6: return Weight6;
                case 7: return Weight7;
                default: return 0f;
            }
        }

        public void SetWeight(int index, float w)
        {
            switch (index)
            {
                case 0: Weight0 = w; break;
                case 1: Weight1 = w; break;
                case 2: Weight2 = w; break;
                case 3: Weight3 = w; break;
                case 4: Weight4 = w; break;
                case 5: Weight5 = w; break;
                case 6: Weight6 = w; break;
                case 7: Weight7 = w; break;
            }
        }

        public float GetWeight(CinemachineVirtualCameraBase vcam)
        {
            var children = ChildCameras;
            int n = Mathf.Min(MaxCameras, children.Count);
            for (int i = 0; i < n; i++)
            {
                if (ReferenceEquals(children[i], vcam))
                    return GetWeight(i);
            }
            return 0f;
        }

        public void SetWeight(CinemachineVirtualCameraBase vcam, float w)
        {
            var children = ChildCameras;
            int n = Mathf.Min(MaxCameras, children.Count);
            for (int i = 0; i < n; i++)
            {
                if (ReferenceEquals(children[i], vcam))
                {
                    SetWeight(i, w);
                    return;
                }
            }
        }

        public override bool IsLiveChild(ICinemachineCamera vcam, bool dominantChildOnly = false)
        {
            var children = ChildCameras;
            int n = Mathf.Min(MaxCameras, children.Count);
            float maxW = -1f;
            int maxIdx = -1;
            for (int i = 0; i < n; i++)
            {
                var c = children[i];
                if (c == null || !c.isActiveAndEnabled) continue;
                float w = GetWeight(i);
                if (w > maxW) { maxW = w; maxIdx = i; }
                if (!dominantChildOnly && w > 0.0001f && ReferenceEquals(c, vcam))
                    return true;
            }
            return maxIdx >= 0 && ReferenceEquals(children[maxIdx], vcam);
        }

        protected override bool UpdateCameraCache() => base.UpdateCameraCache();

        protected override CinemachineVirtualCameraBase ChooseCurrentCamera(Vector3 worldUp, float deltaTime)
        {
            var children = ChildCameras;
            int n = Mathf.Min(MaxCameras, children.Count);
            CinemachineVirtualCameraBase best = null;
            float bestW = -1f;
            for (int i = 0; i < n; i++)
            {
                var c = children[i];
                if (c == null || !c.isActiveAndEnabled) continue;
                float w = GetWeight(i);
                if (w > bestW) { bestW = w; best = c; }
            }
            return best;
        }

        public override void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            base.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            var children = ChildCameras;
            int n = Mathf.Min(MaxCameras, children.Count);
            for (int i = 0; i < n; i++)
            {
                if (children[i] != null && children[i].isActiveAndEnabled && GetWeight(i) > 0.0001f)
                    children[i].OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            }
        }

        public override void InternalUpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            var children = ChildCameras;
            int n = Mathf.Min(MaxCameras, children.Count);
            float totalWeight = 0f;
            m_MixState = CameraState.Default;

            for (int i = 0; i < n; i++)
            {
                var child = children[i];
                if (child == null || !child.isActiveAndEnabled)
                    continue;
                float w = Mathf.Max(0f, GetWeight(i));
                if (w <= 0.0001f)
                    continue;

                child.UpdateCameraState(worldUp, deltaTime);
                CameraState cs = child.State;
                totalWeight += w;
                if (totalWeight <= w + 1e-6f)
                {
                    m_MixState = cs;
                }
                else
                {
                    float frac = w / totalWeight;
                    m_MixState = CameraState.Lerp(in m_MixState, in cs, frac);
                }
            }

            InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Finalize, ref m_MixState, deltaTime);
            PreviousStateIsValid = true;
        }
    }
}
