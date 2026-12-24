// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using Cinemachine.Utility;
using UnityEngine;
using UnityEngine.Serialization;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [DisallowMultipleComponent]
    [ExcludeFromPreset]
    [ExecuteAlways]
    [AddComponentMenu("Cinemachine/CinemachineFreeLook")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineFreeLook.html")]
    public class CinemachineFreeLook : CinemachineVirtualCameraBase
    {
        [Serializable]
        public struct Orbit
        {
            public float m_Height;
            public float m_Radius;

            public Orbit(float h, float r)
            {
                m_Height = h;
                m_Radius = r;
            }
        }

        public delegate CinemachineVirtualCamera CreateRigDelegate(
            CinemachineFreeLook vcam, string name, CinemachineVirtualCamera copyFrom);

        public delegate void DestroyRigDelegate(GameObject rig);

        public static CreateRigDelegate CreateRigOverride;
        public static DestroyRigDelegate DestroyRigOverride;

        private static readonly string[] s_RigNames = new string[] { "TopRig", "MiddleRig", "BottomRig" };
        public static string[] RigNames => s_RigNames;

        [Tooltip("Object for the camera children to look at (the aim target).")]
        [NoSaveDuringPlay]
        [VcamTargetProperty]
        public Transform m_LookAt;

        [Tooltip("Object for the camera children wants to move with (the body target).")]
        [NoSaveDuringPlay]
        [VcamTargetProperty]
        public Transform m_Follow;

        [Tooltip("If enabled, this setting will enable a common lens setting for all three rigs. If disabled, each rig will have its own lens settings")]
        [FormerlySerializedAs("m_UseCommonLensSetting")]
        public bool m_CommonLens = true;

        [FormerlySerializedAs("m_LensAttributes")]
        [Tooltip("Specifies the lens properties of this Virtual Camera. This generally mirrors the Unity Camera's lens settings, and will be used to drive the Unity camera when the vcam is active")]
        public LensSettings m_Lens = LensSettings.Default;

        public TransitionParams m_Transitions = new TransitionParams();

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("m_BlendHint")]
        [FormerlySerializedAs("m_PositionBlending")]
        private BlendHint m_LegacyBlendHint;

        [Header("Axis Control")]
        [Tooltip("The Vertical axis. Value is 0..1. Chooses how to blend the child rigs")]
        [AxisStateProperty]
        public AxisState m_YAxis = new AxisState(0f, 1f, false, true, 2f, 0.2f, 0.1f, "Mouse Y", false);

        [Tooltip("Controls how automatic recentering of the Y axis is accomplished")]
        public AxisState.Recentering m_YAxisRecentering = new AxisState.Recentering(false, 1f, 2f);

        [Tooltip("The Horizontal axis. Value is -180..180. This is passed on to the rigs' OrbitalTransposer component")]
        [AxisStateProperty]
        public AxisState m_XAxis = new AxisState(-180f, 180f, true, false, 300f, 0.1f, 0.1f, "Mouse X", true);

        [OrbitalTransposerHeadingProperty]
        [Tooltip("The definition of Forward. Camera will follow behind.")]
        public CinemachineOrbitalTransposer.Heading m_Heading = new CinemachineOrbitalTransposer.Heading(
            CinemachineOrbitalTransposer.Heading.HeadingDefinition.TargetForward, 4, 0f);

        [Tooltip("Controls how automatic recentering of the X axis is accomplished")]
        public AxisState.Recentering m_RecenterToTargetHeading = new AxisState.Recentering(false, 1f, 2f);

        [Header("Orbits")]
        [Tooltip("The coordinate space to use when interpreting the offset from the target. This is also used to set the camera's Up vector, which will be maintained when aiming the camera.")]
        public CinemachineTransposer.BindingMode m_BindingMode = CinemachineTransposer.BindingMode.SimpleFollowWithWorldUp;

        [Tooltip("Controls how taut is the line that connects the rigs' orbits, which determines final placement on the Y axis")]
        [Range(0f, 1f)]
        [FormerlySerializedAs("m_SplineTension")]
        public float m_SplineCurvature = 0.2f;

        [Tooltip("The radius and height of the three orbiting rigs.")]
        public Orbit[] m_Orbits = new Orbit[3]
        {
            new Orbit(4.5f, 1.75f),
            new Orbit(2.5f, 3f),
            new Orbit(0.4f, 1.3f)
        };

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("m_HeadingBias")]
        private float m_LegacyHeadingBias = float.MaxValue;

        [SerializeField]
        [HideInInspector]
        private CinemachineVirtualCamera[] m_Rigs = new CinemachineVirtualCamera[3];

        private CinemachineOrbitalTransposer[] mOrbitals;
        private CinemachineBlend mBlendA;
        private CinemachineBlend mBlendB;
        private CameraState m_State = CameraState.Default;
        private bool mIsDestroyed;

        private Orbit[] m_CachedOrbits;
        private float m_CachedTension;
        private Vector4[] m_CachedKnots;
        private Vector4[] m_CachedCtrl1;
        private Vector4[] m_CachedCtrl2;
        private float m_CachedHeading;
        private CinemachineOrbitalTransposer.UpdateHeadingDelegate m_SlaveHeadingUpdater;

        public override CameraState State => m_State;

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

        public override bool PreviousStateIsValid
        {
            get => base.PreviousStateIsValid;
            set
            {
                if (!value)
                {
                    for (int i = 0; m_Rigs != null && i < m_Rigs.Length; ++i)
                        if (m_Rigs[i] != null)
                            m_Rigs[i].PreviousStateIsValid = false;
                }
                base.PreviousStateIsValid = value;
            }
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            if (m_LegacyHeadingBias != float.MaxValue)
            {
                m_Heading.m_Bias = m_LegacyHeadingBias;
                m_LegacyHeadingBias = float.MaxValue;
                m_XAxis.m_MaxSpeed /= 10f;
                m_XAxis.m_AccelTime /= 10f;
                m_XAxis.m_DecelTime /= 10f;
                m_YAxis.m_MaxSpeed /= 10f;
                m_YAxis.m_AccelTime /= 10f;
                m_YAxis.m_DecelTime /= 10f;
            }
            if (m_LegacyBlendHint != BlendHint.None)
            {
                m_Transitions.m_BlendHint = m_LegacyBlendHint;
                m_LegacyBlendHint = BlendHint.None;
            }
            m_YAxis.Validate();
            m_XAxis.Validate();
            m_RecenterToTargetHeading.Validate();
            m_YAxisRecentering.Validate();
            m_Lens.Validate();
            InvalidateRigCache();
        }

        public CinemachineVirtualCamera GetRig(int i)
        {
            if (mIsDestroyed)
                return null;
            return UpdateRigCache() && i >= 0 && i < 3 ? m_Rigs[i] : null;
        }

        protected override void OnEnable()
        {
            mIsDestroyed = false;
            base.OnEnable();
            InvalidateRigCache();
            UpdateInputAxisProvider();
        }

        public void UpdateInputAxisProvider()
        {
            m_XAxis.SetInputAxisProvider(0, null);
            m_YAxis.SetInputAxisProvider(1, null);
            var provider = GetInputAxisProvider();
            if (provider != null)
            {
                m_XAxis.SetInputAxisProvider(0, provider);
                m_YAxis.SetInputAxisProvider(1, provider);
            }
        }

        protected override void OnDestroy()
        {
            if (m_Rigs != null)
            {
                for (int i = 0; i < m_Rigs.Length; ++i)
                {
                    if (m_Rigs[i] != null && m_Rigs[i].gameObject != null)
                        m_Rigs[i].gameObject.hideFlags &= ~(HideFlags.HideInHierarchy | HideFlags.HideInInspector);
                }
            }
            mIsDestroyed = true;
            base.OnDestroy();
        }

        public override bool IsLiveChild(ICinemachineCamera vcam, bool dominantChildOnly = false)
        {
            if (!UpdateRigCache())
                return false;
            float y = GetYAxisValue();
            if (dominantChildOnly)
            {
                if (ReferenceEquals(vcam, m_Rigs[0])) return y > 0.666f;
                if (ReferenceEquals(vcam, m_Rigs[2])) return y < 0.333f;
                if (ReferenceEquals(vcam, m_Rigs[1])) return y >= 0.333f && y <= 0.666f;
                return false;
            }
            if (ReferenceEquals(vcam, m_Rigs[1]))
                return true;
            if (y < 0.5f)
                return ReferenceEquals(vcam, m_Rigs[2]);
            return ReferenceEquals(vcam, m_Rigs[0]);
        }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            UpdateRigCache();
            if (m_Rigs != null)
            {
                for (int i = 0; i < m_Rigs.Length; ++i)
                    if (m_Rigs[i] != null)
                        m_Rigs[i].OnTargetObjectWarped(target, positionDelta);
            }
            base.OnTargetObjectWarped(target, positionDelta);
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            Vector3 up = State.ReferenceUp;
            m_YAxis.Value = GetYAxisClosestValue(pos, up);
            PreviousStateIsValid = true;
            transform.SetPositionAndRotation(pos, rot);
            m_State.RawPosition = pos;
            m_State.RawOrientation = rot;

            if (UpdateRigCache())
            {
                if (m_BindingMode != CinemachineTransposer.BindingMode.SimpleFollowWithWorldUp)
                    m_XAxis.Value = mOrbitals[1].GetAxisClosestValue(pos, up);
                m_CachedHeading = m_XAxis.Value;
                PushSettingsToRigs();
                for (int i = 0; i < 3; ++i)
                    m_Rigs[i].ForceCameraPosition(pos, rot);
                InternalUpdateCameraState(up, -1f);
            }
            base.ForceCameraPosition(pos, rot);
        }

        public override void InternalUpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            UpdateTargetCache();
            if (deltaTime < 0f)
                PreviousStateIsValid = false;

            if (!UpdateRigCache())
                return;

            PushSettingsToRigs();
            m_State = CalculateNewState(worldUp, deltaTime);
            ApplyPositionBlendMethod(ref m_State, m_Transitions.m_BlendHint);

            if (Follow != null)
            {
                Vector3 delta = State.RawPosition - transform.position;
                transform.position = State.RawPosition;
                for (int i = 0; i < 3; ++i)
                {
                    if (m_Rigs[i] != null)
                        m_Rigs[i].transform.position -= delta;
                }
            }
            PreviousStateIsValid = true;

            bool active = CinemachineCore.Instance.IsLive(this);
            if (active)
            {
                if (m_YAxis.Update(deltaTime))
                    m_YAxisRecentering.CancelRecentering();
            }
            PushSettingsToRigs();
        }

        public override void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            base.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            InvokeOnTransitionInExtensions(fromCam, worldUp, deltaTime);
            bool forceUpdate = false;

            if (fromCam != null && m_Transitions.m_InheritPosition && !CinemachineCore.Instance.IsLiveInBlend(this))
            {
                Vector3 cameraPos = fromCam.State.RawPosition;
                if (fromCam is CinemachineFreeLook fl)
                {
                    m_XAxis.Value = fl.m_XAxis.Value;
                    m_YAxis.Value = fl.m_YAxis.Value;
                }
                else
                {
                    UpdateRigCache();
                    if (m_BindingMode != CinemachineTransposer.BindingMode.SimpleFollowWithWorldUp && mOrbitals != null && mOrbitals[1] != null)
                        m_XAxis.Value = mOrbitals[1].GetAxisClosestValue(cameraPos, worldUp);
                    m_YAxis.Value = GetYAxisClosestValue(cameraPos, worldUp);
                }
                transform.SetPositionAndRotation(cameraPos, fromCam.State.RawOrientation);
                PreviousStateIsValid = false;
                forceUpdate = true;
            }

            if (UpdateRigCache())
            {
                for (int i = 0; i < 3; ++i)
                    m_Rigs[i].OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            }

            if (forceUpdate)
                InternalUpdateCameraState(worldUp, deltaTime);
            else
                UpdateCameraState(worldUp, deltaTime);

            if (m_Transitions.m_OnCameraLive != null)
                m_Transitions.m_OnCameraLive.Invoke(this, fromCam);
        }

        private float GetYAxisClosestValue(Vector3 cameraPos, Vector3 up)
        {
            if (Follow != null)
            {
                Quaternion q = Quaternion.FromToRotation(up, Vector3.up);
                Vector3 dir = q * (cameraPos - Follow.position);
                Vector3 flatDir = dir;
                flatDir.y = 0f;
                if (!flatDir.AlmostZero())
                {
                    float angle = Vector3.SignedAngle(flatDir, dir, Vector3.Cross(flatDir, Vector3.up));
                    dir = new Vector3(0f, dir.y, flatDir.magnitude);
                }
                float bestT = 0.5f;
                float bestDist = float.MaxValue;
                const int samples = 16;
                for (int i = 0; i <= samples; ++i)
                {
                    float t = i / (float)samples;
                    Vector3 p = GetLocalPositionForCameraFromInput(t);
                    float d = Vector2.SqrMagnitude(new Vector2(dir.y - p.y, dir.z - Mathf.Abs(p.z)));
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestT = t;
                    }
                }
                return bestT;
            }
            return m_YAxis.Value;
        }

        private void InvalidateRigCache()
        {
            mOrbitals = null;
        }

        private bool UpdateRigCache()
        {
            if (mIsDestroyed)
                return false;

            if (mOrbitals != null && mOrbitals.Length == 3 && m_Rigs != null && m_Rigs.Length == 3
                && m_Rigs[0] != null && m_Rigs[1] != null && m_Rigs[2] != null
                && mOrbitals[0] != null && mOrbitals[1] != null && mOrbitals[2] != null)
            {
                return true;
            }

            if (m_Rigs == null || m_Rigs.Length != 3)
                m_Rigs = new CinemachineVirtualCamera[3];
            if (m_Orbits == null || m_Orbits.Length != 3)
            {
                m_Orbits = new Orbit[3]
                {
                    new Orbit(4.5f, 1.75f),
                    new Orbit(2.5f, 3f),
                    new Orbit(0.4f, 1.3f)
                };
            }

            // Locate existing child rigs
            for (int i = 0; i < transform.childCount; ++i)
            {
                var childVcam = transform.GetChild(i).GetComponent<CinemachineVirtualCamera>();
                if (childVcam != null)
                {
                    for (int r = 0; r < 3; ++r)
                    {
                        if (childVcam.name == s_RigNames[r])
                            m_Rigs[r] = childVcam;
                    }
                }
            }

            // Create missing rigs
            for (int r = 0; r < 3; ++r)
            {
                if (m_Rigs[r] == null)
                {
                    if (CreateRigOverride != null)
                    {
                        m_Rigs[r] = CreateRigOverride(this, s_RigNames[r], null);
                    }
                    else
                    {
                        GameObject go = new GameObject(s_RigNames[r]);
                        go.transform.SetParent(transform, false);
                        go.hideFlags = CinemachineCore.sShowHiddenObjects
                            ? HideFlags.None
                            : (HideFlags.HideInHierarchy | HideFlags.HideInInspector);
                        var vcam = go.AddComponent<CinemachineVirtualCamera>();
                        vcam.AddCinemachineComponent<CinemachineOrbitalTransposer>();
                        vcam.AddCinemachineComponent<CinemachineComposer>();
                        m_Rigs[r] = vcam;
                    }
                }
            }

            mOrbitals = new CinemachineOrbitalTransposer[3];
            for (int r = 0; r < 3; ++r)
            {
                mOrbitals[r] = m_Rigs[r].GetCinemachineComponent<CinemachineOrbitalTransposer>();
                if (mOrbitals[r] == null)
                    mOrbitals[r] = m_Rigs[r].AddCinemachineComponent<CinemachineOrbitalTransposer>();
            }

            mBlendA = new CinemachineBlend(m_Rigs[1], m_Rigs[0], AnimationCurve.Linear(0f, 0f, 1f, 1f), 1f, 0f);
            mBlendB = new CinemachineBlend(m_Rigs[2], m_Rigs[1], AnimationCurve.Linear(0f, 0f, 1f, 1f), 1f, 0f);
            if (m_SlaveHeadingUpdater == null)
                m_SlaveHeadingUpdater = ReturnCachedHeading;

            PushSettingsToRigs();
            return true;
        }

        private float ReturnCachedHeading(CinemachineOrbitalTransposer orbital, float deltaTime, Vector3 up)
        {
            return m_CachedHeading;
        }

        private void PushSettingsToRigs()
        {
            for (int i = 0; i < 3; ++i)
            {
                if (m_Rigs[i] == null)
                    continue;
                if (m_CommonLens)
                    m_Rigs[i].m_Lens = m_Lens;

                if (mOrbitals != null && mOrbitals[i] != null)
                {
                    mOrbitals[i].m_BindingMode = m_BindingMode;
                    mOrbitals[i].m_Heading = m_Heading;
                    mOrbitals[i].m_XAxis = m_XAxis;
                    mOrbitals[i].m_RecenterToTargetHeading = m_RecenterToTargetHeading;
                    mOrbitals[i].m_HeadingIsSlave = true;
                    mOrbitals[i].HideOffsetInInspector = true;
                    mOrbitals[i].m_FollowOffset = new Vector3(0f, m_Orbits[i].m_Height, -m_Orbits[i].m_Radius);
                    mOrbitals[i].HeadingUpdater = m_SlaveHeadingUpdater;
                }
            }
        }

        private float GetYAxisValue()
        {
            float range = m_YAxis.m_MaxValue - m_YAxis.m_MinValue;
            return (range > UnityVectorExtensions.Epsilon)
                ? (m_YAxis.Value - m_YAxis.m_MinValue) / range
                : 0.5f;
        }

        private CameraState CalculateNewState(Vector3 worldUp, float deltaTime)
        {
            CameraState state = PullStateFromVirtualCamera(worldUp, ref m_Lens);
            m_YAxisRecentering.DoRecentering(ref m_YAxis, deltaTime, 0.5f);

            // Compute shared horizontal orbit heading once (MiddleRig is always active)
            // so all 3 rigs share fresh heading regardless of m_YAxis value.
            if (mOrbitals != null && mOrbitals[1] != null)
            {
                m_CachedHeading = mOrbitals[1].UpdateHeading(
                    deltaTime, worldUp, ref m_XAxis, ref m_RecenterToTargetHeading,
                    CinemachineCore.Instance.IsLive(this));
            }
            else
            {
                m_CachedHeading = m_XAxis.Value;
            }

            float t = GetYAxisValue();
            if (t > 0.5f)
            {
                if (m_Rigs[2] != null)
                    m_Rigs[2].UpdateCameraState(worldUp, deltaTime);
                if (mBlendA != null)
                {
                    mBlendA.TimeInBlend = (t - 0.5f) * 2f;
                    mBlendA.UpdateCameraState(worldUp, deltaTime);
                    state = mBlendA.State;
                }
            }
            else
            {
                if (m_Rigs[0] != null)
                    m_Rigs[0].UpdateCameraState(worldUp, deltaTime);
                if (mBlendB != null)
                {
                    mBlendB.TimeInBlend = t * 2f;
                    mBlendB.UpdateCameraState(worldUp, deltaTime);
                    state = mBlendB.State;
                }
            }

            // Override position along smooth spline connecting the 3 fresh rig positions
            if (Follow != null)
            {
                Vector3 rigPos0 = m_Rigs[0].State.RawPosition;
                Vector3 rigPos1 = m_Rigs[1].State.RawPosition;
                Vector3 rigPos2 = m_Rigs[2].State.RawPosition;

                UpdateCachedSpline();
                Vector3 p = t > 0.5f
                    ? SplineHelpers.Bezier3((t - 0.5f) * 2f, rigPos1,
                        Vector3.Lerp(rigPos1, rigPos0, 0.333f) + (rigPos1 - rigPos2) * (m_SplineCurvature * 0.25f),
                        Vector3.Lerp(rigPos1, rigPos0, 0.666f),
                        rigPos0)
                    : SplineHelpers.Bezier3(t * 2f, rigPos2,
                        Vector3.Lerp(rigPos2, rigPos1, 0.333f),
                        Vector3.Lerp(rigPos2, rigPos1, 0.666f) + (rigPos1 - rigPos0) * (m_SplineCurvature * 0.25f),
                        rigPos1);
                state.RawPosition = p;
            }

            InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Finalize, ref state, deltaTime);
            return state;
        }

        public Vector3 GetLocalPositionForCameraFromInput(float t)
        {
            if (m_Orbits == null || m_Orbits.Length < 3)
                return Vector3.zero;
            UpdateCachedSpline();
            int n = 1;
            if (t > 0.5f)
            {
                t -= 0.5f;
                n = 2;
            }
            return SplineHelpers.Bezier3(
                t * 2f,
                m_CachedKnots[n], m_CachedCtrl1[n], m_CachedCtrl2[n], m_CachedKnots[n + 1]);
        }

        private void UpdateCachedSpline()
        {
            bool cacheIsValid = m_CachedOrbits != null && m_CachedOrbits.Length == 3 && m_CachedTension == m_SplineCurvature;
            for (int i = 0; i < 3 && cacheIsValid; ++i)
            {
                cacheIsValid = m_CachedOrbits[i].m_Height == m_Orbits[i].m_Height
                    && m_CachedOrbits[i].m_Radius == m_Orbits[i].m_Radius;
            }
            if (!cacheIsValid)
            {
                float t = m_SplineCurvature;
                m_CachedKnots = new Vector4[5];
                m_CachedCtrl1 = new Vector4[5];
                m_CachedCtrl2 = new Vector4[5];
                m_CachedKnots[1] = new Vector4(0f, m_Orbits[2].m_Height, -m_Orbits[2].m_Radius, 0f);
                m_CachedKnots[2] = new Vector4(0f, m_Orbits[1].m_Height, -m_Orbits[1].m_Radius, 0f);
                m_CachedKnots[3] = new Vector4(0f, m_Orbits[0].m_Height, -m_Orbits[0].m_Radius, 0f);
                m_CachedKnots[0] = Vector4.Lerp(m_CachedKnots[1], Vector4.zero, t);
                m_CachedKnots[4] = Vector4.Lerp(m_CachedKnots[3], Vector4.zero, t);
                SplineHelpers.ComputeSmoothControlPoints(ref m_CachedKnots, ref m_CachedCtrl1, ref m_CachedCtrl2);
                m_CachedOrbits = new Orbit[3];
                for (int i = 0; i < 3; ++i)
                    m_CachedOrbits[i] = m_Orbits[i];
                m_CachedTension = m_SplineCurvature;
            }
        }
    }
}
