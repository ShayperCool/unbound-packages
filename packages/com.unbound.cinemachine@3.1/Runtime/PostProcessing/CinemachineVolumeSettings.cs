#if CINEMACHINE_URP || CINEMACHINE_HDRP
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineVolumeSettings : CinemachineExtension
    {
        public static float s_VolumePriority = 1000f;

        public float Weight = 1f;
        [FormerlySerializedAs("m_FocusTracking")]
        public FocusTrackingMode FocusTracking = FocusTrackingMode.None;
        [FormerlySerializedAs("m_FocusTarget")]
        public Transform FocusTarget;
        [FormerlySerializedAs("m_FocusOffset")]
        public float FocusOffset = 0f;
        [FormerlySerializedAs("m_Profile")]
        public VolumeProfile Profile;

        public enum FocusTrackingMode
        {
            None = 0,
            LookAtTarget = 1,
            FollowTarget = 2,
            CustomTarget = 3,
            Camera = 4,
        }

        private float m_CalculatedFocusDistance;
        private Volume m_RuntimeVolume;
        private GameObject m_VolumeGo;
        private int m_RegisteredGeneration = -1;

        private static bool s_BrainHookInstalled;
        private static int s_ResetGeneration;
        private static readonly List<CinemachineVolumeSettings> s_ActiveInstances = new List<CinemachineVolumeSettings>(8);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_BrainHookInstalled = false;
            s_ResetGeneration++;
            s_ActiveInstances.Clear();
            CinemachineCore.s_OnResetCameraState -= OnCoreReset;
            CinemachineCore.s_OnResetCameraState += OnCoreReset;
        }

        private static void OnCoreReset()
        {
            for (int i = 0; i < s_ActiveInstances.Count; i++)
            {
                var inst = s_ActiveInstances[i];
                if (inst != null && inst.m_RuntimeVolume != null)
                    inst.m_RuntimeVolume.weight = 0f;
            }
            s_BrainHookInstalled = false;
            s_ResetGeneration++;
            s_ActiveInstances.Clear();
        }

        private void EnsureRegistered()
        {
            if (m_RegisteredGeneration != s_ResetGeneration)
            {
                m_RegisteredGeneration = s_ResetGeneration;
                if (!s_ActiveInstances.Contains(this))
                    s_ActiveInstances.Add(this);
            }
        }

        public CinemachineVolumeSettings() { }

        public bool IsValid => Profile != null;
        public float CalculatedFocusDistance => m_CalculatedFocusDistance;

        public void InvalidateCachedProfile()
        {
            if (m_RuntimeVolume != null)
                m_RuntimeVolume.sharedProfile = Profile;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            EnsureRegistered();
            EnsureBrainHook();
        }

        private void OnDisable()
        {
            m_IsEnabled = false;
            if (m_RuntimeVolume != null)
                m_RuntimeVolume.weight = 0f;
        }

        protected override void OnDestroy()
        {
            m_RegisteredGeneration = -1;
            s_ActiveInstances.Remove(this);
            if (m_VolumeGo != null)
            {
                RuntimeUtility.DestroyObject(m_VolumeGo);
                m_VolumeGo = null;
                m_RuntimeVolume = null;
            }
            base.OnDestroy();
        }

        private static void EnsureBrainHook()
        {
            if (!s_BrainHookInstalled)
            {
                s_BrainHookInstalled = true;
                CinemachineCore.s_OnResetCameraState -= OnCoreReset;
                CinemachineCore.s_OnResetCameraState += OnCoreReset;
                CinemachineCore.CameraUpdatedEvent.AddListener(OnBrainUpdated);
            }
        }

        private Volume EnsureVolume()
        {
            if (m_RuntimeVolume == null)
            {
                m_VolumeGo = new GameObject("CM Volume " + name);
                m_VolumeGo.hideFlags = HideFlags.HideAndDontSave;
                m_RuntimeVolume = m_VolumeGo.AddComponent<Volume>();
                m_RuntimeVolume.isGlobal = true;
                m_RuntimeVolume.priority = s_VolumePriority;
                m_RuntimeVolume.weight = 0f;
            }
            m_RuntimeVolume.priority = s_VolumePriority;
            if (m_RuntimeVolume.sharedProfile != Profile)
                m_RuntimeVolume.sharedProfile = Profile;
            return m_RuntimeVolume;
        }

        private static void OnBrainUpdated(CinemachineBrain brain)
        {
            if (brain == null)
                return;

            // Aggregate max active weight across all active brains so multi-brain scenes do not clobber each other
            for (int i = s_ActiveInstances.Count - 1; i >= 0; i--)
            {
                var inst = s_ActiveInstances[i];
                if (inst == null)
                {
                    s_ActiveInstances.RemoveAt(i);
                    continue;
                }
                if (inst.m_RuntimeVolume != null)
                    inst.m_RuntimeVolume.weight = 0f;
            }

            int brainCount = CinemachineBrain.ActiveBrainCount;
            for (int b = 0; b < brainCount; b++)
            {
                var activeBrain = CinemachineBrain.GetActiveBrain(b);
                if (activeBrain == null)
                    continue;
                CameraState state = activeBrain.State;
                int n = state.GetNumCustomBlendables();
                for (int i = 0; i < n; i++)
                {
                    var item = state.GetCustomBlendable(i);
                    if (item.Custom is CinemachineVolumeSettings cvs && cvs.IsValid && cvs.enabled)
                    {
                        var vol = cvs.EnsureVolume();
                        float w = Mathf.Clamp01(item.Weight * cvs.Weight);
                        if (w > vol.weight)
                            vol.weight = w;
                    }
                }
            }
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize || !IsValid)
                return;

            EnsureRegistered();
            EnsureBrainHook();

            if (FocusTracking != FocusTrackingMode.None)
            {
                Vector3 pos = state.GetFinalPosition();
                switch (FocusTracking)
                {
                    case FocusTrackingMode.LookAtTarget:
                        if (state.HasLookAt())
                            m_CalculatedFocusDistance = Vector3.Distance(pos, state.ReferenceLookAt) + FocusOffset;
                        break;
                    case FocusTrackingMode.FollowTarget:
                        if (vcam.Follow != null)
                            m_CalculatedFocusDistance = Vector3.Distance(pos, vcam.Follow.position) + FocusOffset;
                        break;
                    case FocusTrackingMode.CustomTarget:
                        if (FocusTarget != null)
                            m_CalculatedFocusDistance = Vector3.Distance(pos, FocusTarget.position) + FocusOffset;
                        break;
                    case FocusTrackingMode.Camera:
                        m_CalculatedFocusDistance = state.Lens.PhysicalProperties.FocusDistance + FocusOffset;
                        break;
                }
                m_CalculatedFocusDistance = Mathf.Max(0.1f, m_CalculatedFocusDistance);
            }

            state.AddCustomBlendable(new CameraState.CustomBlendableItems.Item
            {
                Custom = this,
                Weight = Mathf.Clamp01(Weight),
            });
        }
    }
}
#endif
