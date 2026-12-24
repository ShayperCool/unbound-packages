// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_URP || CINEMACHINE_HDRP
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cinemachine.PostFX
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [ExecuteAlways]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineVolumeSettings.html")]
    public class CinemachineVolumeSettings : CinemachineExtension
    {
        public enum FocusTrackingMode
        {
            None = 0,
            LookAtTarget = 1,
            FollowTarget = 2,
            CustomTarget = 3,
            Camera = 4
        }

        public static float s_VolumePriority = 1000f;

        [HideInInspector]
        public bool m_FocusTracksTarget;

        [Tooltip("If the profile has the appropriate overrides, will set the base focus distance to be the distance from the selected target to the camera. The Focus Offset field will then modify that distance.")]
        public FocusTrackingMode m_FocusTracking;

        [Tooltip("The target to use if Focus Tracking is set to Custom Target")]
        public Transform m_FocusTarget;

        [Tooltip("Offset from target distance, to be used with Focus Tracking. Zero will set the focus distance to the exact target distance.")]
        public float m_FocusOffset;

        [Tooltip("This profile will be applied whenever this virtual camera is live")]
        public VolumeProfile m_Profile;

        private bool mCachedProfileIsInvalid = true;
        private VolumeProfile mProfileCopy;

        public bool IsValid => m_Profile != null && m_Profile.components.Count > 0;

        public void InvalidateCachedProfile()
        {
            mCachedProfileIsInvalid = true;
        }

        private void CreateProfileCopy()
        {
            DestroyProfileCopy();
            if (m_Profile != null)
            {
                mProfileCopy = ScriptableObject.CreateInstance<VolumeProfile>();
                for (int i = 0; i < m_Profile.components.Count; ++i)
                {
                    var itemCopy = Instantiate(m_Profile.components[i]);
                    mProfileCopy.components.Add(itemCopy);
                }
            }
            mCachedProfileIsInvalid = false;
        }

        private void DestroyProfileCopy()
        {
            if (mProfileCopy != null)
            {
                if (mProfileCopy.components != null)
                {
                    for (int i = 0; i < mProfileCopy.components.Count; ++i)
                    {
                        if (mProfileCopy.components[i] != null)
                            RuntimeUtility.DestroyObject(mProfileCopy.components[i]);
                    }
                    mProfileCopy.components.Clear();
                }
                RuntimeUtility.DestroyObject(mProfileCopy);
                mProfileCopy = null;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (m_FocusTracksTarget)
            {
                m_FocusTracking = VirtualCamera.LookAt != null ? FocusTrackingMode.LookAtTarget : FocusTrackingMode.Camera;
                m_FocusTracksTarget = false;
            }
            CinemachineCore.CameraUpdatedEvent.RemoveListener(ApplyPostFX);
            CinemachineCore.CameraUpdatedEvent.AddListener(ApplyPostFX);
        }

        protected override void OnDestroy()
        {
            DestroyProfileCopy();
            base.OnDestroy();
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage == CinemachineCore.Stage.Finalize)
            {
                if (!IsValid)
                {
                    DestroyProfileCopy();
                }
                else
                {
                    VolumeProfile profile = m_Profile;
                    if (m_FocusTracking != FocusTrackingMode.None)
                    {
                        if (mCachedProfileIsInvalid || mProfileCopy == null)
                            CreateProfileCopy();
                        if (mProfileCopy != null)
                        {
                            float focusDistance = m_FocusOffset;
                            if (m_FocusTracking == FocusTrackingMode.LookAtTarget && state.HasLookAt)
                                focusDistance += (state.FinalPosition - state.ReferenceLookAt).magnitude;
                            else if (m_FocusTracking == FocusTrackingMode.FollowTarget && vcam.Follow != null)
                                focusDistance += (state.FinalPosition - vcam.Follow.position).magnitude;
                            else if (m_FocusTracking == FocusTrackingMode.CustomTarget && m_FocusTarget != null)
                                focusDistance += (state.FinalPosition - m_FocusTarget.position).magnitude;
                            else if (m_FocusTracking == FocusTrackingMode.Camera)
                                focusDistance += state.Lens.FocusDistance;
                            focusDistance = Mathf.Max(0f, focusDistance);
#if CINEMACHINE_URP
                            if (mProfileCopy.TryGet(out UnityEngine.Rendering.Universal.DepthOfField urpDof))
                                urpDof.focusDistance.value = focusDistance;
#elif CINEMACHINE_HDRP
                            if (mProfileCopy.TryGet(out UnityEngine.Rendering.HighDefinition.DepthOfField hdrpDof))
                                hdrpDof.focusDistance.value = focusDistance;
#endif
                        }
                        profile = mProfileCopy;
                    }
                    state.AddCustomBlendable(new CameraState.CustomBlendable(profile, 1f));
                }
            }
        }

        private static readonly Dictionary<CinemachineBrain, List<Volume>> s_Volumes = new Dictionary<CinemachineBrain, List<Volume>>();
        private static readonly List<CinemachineBrain> s_DeadBrains = new List<CinemachineBrain>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitializeModule()
        {
            s_Volumes.Clear();
            s_DeadBrains.Clear();
        }

        private static void ApplyPostFX(CinemachineBrain brain)
        {
            if (brain == null || brain.OutputCamera == null)
                return;

            CameraState state = brain.CurrentCameraState;
            List<Volume> volumes = GetDynamicBrainVolumes(brain, state.NumCustomBlendables);
            int numVolumes = 0;
            for (int i = 0; i < state.NumCustomBlendables; ++i)
            {
                var cb = state.GetCustomBlendable(i);
                if (cb.m_Custom is VolumeProfile profile && numVolumes < volumes.Count)
                {
                    Volume v = volumes[numVolumes++];
                    v.sharedProfile = profile;
                    v.isGlobal = true;
                    v.priority = s_VolumePriority - (state.NumCustomBlendables - i) - 1f;
                    v.weight = cb.m_Weight;
                    v.enabled = true;
                }
            }
            for (int i = numVolumes; i < volumes.Count; ++i)
            {
                volumes[i].weight = 0f;
                volumes[i].enabled = false;
            }
        }

        private static List<Volume> GetDynamicBrainVolumes(CinemachineBrain brain, int minVolumes)
        {
            if (!s_Volumes.TryGetValue(brain, out List<Volume> volumes))
            {
                s_DeadBrains.Clear();
                foreach (var kv in s_Volumes)
                {
                    if (kv.Key == null)
                        s_DeadBrains.Add(kv.Key);
                }
                for (int i = 0; i < s_DeadBrains.Count; ++i)
                    s_Volumes.Remove(s_DeadBrains[i]);
                s_DeadBrains.Clear();

                volumes = new List<Volume>();
                s_Volumes[brain] = volumes;
            }
            for (int i = volumes.Count - 1; i >= 0; --i)
            {
                if (volumes[i] == null)
                    volumes.RemoveAt(i);
            }
            while (volumes.Count < minVolumes)
            {
                GameObject go = new GameObject("__CM_Volume");
                go.hideFlags = HideFlags.HideAndDontSave;
                go.transform.SetParent(brain.transform, false);
                var vol = go.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = s_VolumePriority;
                volumes.Add(vol);
            }
            return volumes;
        }
    }
}
#endif
