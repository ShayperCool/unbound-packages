using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;
using UnityEngine.TestTools;

namespace Unity.Cinemachine.Tests
{
    public class RotationComposerPerspectiveRegressionTests
    {
        private readonly List<UnityEngine.Object> m_Cleanup = new List<UnityEngine.Object>();
        private int m_Frame = 5000;

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            m_Cleanup.Add(obj);
            return obj;
        }

        private CinemachineBrain CreateBrain(float fov = 60f, float aspect = 16f / 9f)
        {
            var go = Track(new GameObject("RegTestBrain"));
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.aspect = aspect;
            var brain = go.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            return brain;
        }

        private void Step(CinemachineBrain brain, float dt = 1f / 60f)
        {
            m_Frame++;
            brain.ManualUpdate(m_Frame, dt);
        }

        [TearDown]
        public void TearDown()
        {
            CinemachineCore.SoloCamera = null;
            for (int i = m_Cleanup.Count - 1; i >= 0; i--)
            {
                if (m_Cleanup[i] != null)
                    UnityEngine.Object.DestroyImmediate(m_Cleanup[i]);
            }
            m_Cleanup.Clear();
        }

        [Test]
        public void RotationComposer_PerspectiveScreenPosition_UsesExactTangentNotLinearFov()
        {
            const float fov = 60f;
            var brain = CreateBrain(fov, 16f / 9f);
            var target = Track(new GameObject("Target"));
            target.transform.position = new Vector3(-9.39f, 0f, -5.73f);

            var vcamGo = Track(new GameObject("FollowCam"));
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Lens.FieldOfView = fov;
            vcam.Target.TrackingTarget = target.transform;

            var follow = vcamGo.AddComponent<CinemachineFollow>();
            follow.TrackerSettings.BindingMode = BindingMode.WorldSpace;
            follow.TrackerSettings.PositionDamping = Vector3.zero;
            follow.FollowOffset = new Vector3(0f, 4.1f, -2.1f);

            var rc = vcamGo.AddComponent<CinemachineRotationComposer>();
            rc.CenterOnActivate = true;
            rc.Damping = Vector2.zero;
            rc.Composition.ScreenPosition = new Vector2(0f, 0.2f);
            rc.Composition.DeadZone.Enabled = false;

            Step(brain, 1f / 60f);

            float exactLookPitch = Mathf.Atan2(4.1f, 2.1f) * Mathf.Rad2Deg;
            float expectedOffset = Mathf.Atan(2f * 0.2f * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad)) * Mathf.Rad2Deg;
            float expectedPitch = exactLookPitch - expectedOffset; // ~49.874 deg (linear fov*0.2 would give ~50.878 deg)

            float actualPitch = brain.OutputCamera.transform.eulerAngles.x;
            Assert.AreEqual(expectedPitch, actualPitch, 0.02f,
                "RotationComposer must use exact perspective atan(2*sy*tan(vFov/2)), not linear sy*vFov");

            // Subsequent steady-state frames with zero damping must stay aligned (must not drift back toward linear fov*sy)
            for (int i = 0; i < 10; i++)
                Step(brain, 1f / 60f);

            Assert.AreEqual(expectedPitch, brain.OutputCamera.transform.eulerAngles.x, 0.02f,
                "Steady-state update must preserve exact perspective alignment without drifting");

            // Project target through camera: ScreenPosition.y = +0.2 below center => viewport y = 0.5 - 0.2 = 0.3
            Vector3 vp = brain.OutputCamera.WorldToViewportPoint(target.transform.position);
            Assert.AreEqual(0.5f, vp.x, 0.002f);
            Assert.AreEqual(0.3f, vp.y, 0.002f);
        }

        [Test]
        public void RotationComposer_DeadZoneEnabled_CentersOnAngularDeadZoneMidpoint()
        {
            const float fov = 60f;
            var brain = CreateBrain(fov, 16f / 9f);
            var target = Track(new GameObject("Target"));
            target.transform.position = new Vector3(-9.39f, 0f, -5.73f);

            var vcamGo = Track(new GameObject("FollowCam"));
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Lens.FieldOfView = fov;
            vcam.Target.TrackingTarget = target.transform;

            var follow = vcamGo.AddComponent<CinemachineFollow>();
            follow.TrackerSettings.BindingMode = BindingMode.WorldSpace;
            follow.TrackerSettings.PositionDamping = Vector3.one;
            follow.FollowOffset = new Vector3(0f, 4.1f, -2.1f);

            var rc = vcamGo.AddComponent<CinemachineRotationComposer>();
            rc.CenterOnActivate = true;
            rc.Damping = new Vector2(0.5f, 0.5f);
            rc.Composition.ScreenPosition = new Vector2(0f, 0.2f);
            rc.Composition.DeadZone.Enabled = true;
            rc.Composition.DeadZone.Size = new Vector2(0.1f, 0.1f);

            Step(brain, 1f / 60f);

            // DeadZone y in [0.65, 0.75] -> angular midpoint = (atan(2*0.15*tan30) + atan(2*0.25*tan30)) / 2 ~= 12.96427 deg
            float tanHalfV = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            float ayMin = Mathf.Atan(2f * 0.15f * tanHalfV) * Mathf.Rad2Deg;
            float ayMax = Mathf.Atan(2f * 0.25f * tanHalfV) * Mathf.Rad2Deg;
            float expectedPitch = Mathf.Atan2(4.1f, 2.1f) * Mathf.Rad2Deg - 0.5f * (ayMin + ayMax);

            Assert.AreEqual(expectedPitch, brain.OutputCamera.transform.eulerAngles.x, 0.02f,
                "CenterOnActivate with DeadZone enabled must center on the angular dead-zone midpoint");

            Quaternion initialRot = brain.OutputCamera.transform.rotation;
            for (int i = 0; i < 60; i++)
                Step(brain, 1f / 60f);

            Assert.Less(Quaternion.Angle(initialRot, brain.OutputCamera.transform.rotation), 0.001f,
                "Stationary target inside dead zone must produce zero rotation drift");
        }

        [Test]
        public void RotationComposer_OffAxis2DScreenPosition_SphericalCameraRotationAndZeroRoll()
        {
            const float fov = 60f;
            const float aspect = 16f / 9f;
            var brain = CreateBrain(fov, aspect);
            var target = Track(new GameObject("Target"));
            target.transform.position = new Vector3(3f, -4.1f, 2.1f);

            var vcamGo = Track(new GameObject("OffAxisCam"));
            vcamGo.transform.position = Vector3.zero;
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Lens.FieldOfView = fov;
            vcam.Target.TrackingTarget = target.transform;

            var rc = vcamGo.AddComponent<CinemachineRotationComposer>();
            rc.CenterOnActivate = true;
            rc.Damping = Vector2.zero;
            rc.Composition.ScreenPosition = new Vector2(-0.2f, 0.25f);
            rc.Composition.DeadZone.Enabled = false;

            Step(brain, 1f / 60f);

            // Cinemachine 3.1 composes world-up yaw and local-right pitch relative to LookRotation(dir, worldUp)
            float tanHalfV = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            float tanHalfH = tanHalfV * aspect;
            float ax = Mathf.Atan(2f * (-0.2f) * tanHalfH) * Mathf.Rad2Deg;
            float ay = Mathf.Atan(2f * 0.25f * tanHalfV) * Mathf.Rad2Deg;
            float targetYaw = Mathf.Atan2(3f, 2.1f) * Mathf.Rad2Deg;
            float targetPitch = Mathf.Atan2(4.1f, Mathf.Sqrt(3f * 3f + 2.1f * 2.1f)) * Mathf.Rad2Deg;

            Vector3 euler = brain.OutputCamera.transform.eulerAngles;
            Assert.AreEqual(targetPitch - ay, euler.x, 0.02f,
                "Off-axis pitch must compose local-right offset directly on LookRotation(dir, worldUp)");
            Assert.AreEqual(targetYaw - ax, euler.y, 0.02f,
                "Off-axis yaw must compose world-up offset directly on LookRotation(dir, worldUp)");
            Assert.Less(Mathf.Abs(Vector3.Dot(brain.OutputCamera.transform.right, Vector3.up)), 1e-4f,
                "Camera must remain roll-free relative to worldUp");

            // Control: zero screen offset places target at exact viewport center (0.5, 0.5)
            rc.Composition.ScreenPosition = Vector2.zero;
            vcam.PreviousStateIsValid = false;
            Step(brain, 1f / 60f);
            Vector3 vpCenter = brain.OutputCamera.WorldToViewportPoint(target.transform.position);
            Assert.AreEqual(0.5f, vpCenter.x, 0.002f);
            Assert.AreEqual(0.5f, vpCenter.y, 0.002f);
        }

        [Test]
        public void UnityVectorExtensions_SmallAngle_AndRotationComposer_ZeroDeadZoneNoOscillation()
        {
            // Small-angle precision regression: Acos(dot) loses half precision near dot == 1
            Vector3 a = Vector3.forward;
            Vector3 b = new Vector3(1e-7f, 0f, 1f).normalized;
            float expectedDeg = 1e-7f * Mathf.Rad2Deg;
            Assert.AreEqual(expectedDeg, UnityVectorExtensions.Angle(a, b), 1e-6f,
                "UnityVectorExtensions.Angle must preserve full float32 precision for tiny angles");
            Assert.AreEqual(0f, UnityVectorExtensions.Angle(a, a), 1e-9f);
            // Control: 180-degree opposite vectors
            Assert.AreEqual(180f, UnityVectorExtensions.Angle(Vector3.forward, Vector3.back), 1e-4f);

            // RotationComposer with DeadZone disabled must not oscillate in yaw on steady-state frames
            const float fov = 60f;
            var brain = CreateBrain(fov, 16f / 9f);
            var target = Track(new GameObject("SteadyTarget"));
            target.transform.position = new Vector3(-9.39f, 0f, -5.73f);

            var vcamGo = Track(new GameObject("SteadyCam"));
            vcamGo.transform.position = new Vector3(-9.39f, 4.1f, -7.83f);
            vcamGo.transform.rotation = Quaternion.identity;
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Lens.FieldOfView = fov;
            vcam.Target.TrackingTarget = target.transform;

            var rc = vcamGo.AddComponent<CinemachineRotationComposer>();
            rc.CenterOnActivate = true;
            rc.Damping = new Vector2(0.5f, 0.5f);
            rc.Composition.ScreenPosition = new Vector2(0f, 0.2f);
            rc.Composition.DeadZone.Enabled = false;

            Step(brain, 1f / 60f);
            Quaternion prev = brain.OutputCamera.transform.rotation;
            float maxFrameJumpDeg = 0f;
            for (int i = 0; i < 30; i++)
            {
                Step(brain, 1f / 60f);
                Quaternion cur = brain.OutputCamera.transform.rotation;
                maxFrameJumpDeg = Mathf.Max(maxFrameJumpDeg, Quaternion.Angle(prev, cur));
                prev = cur;
            }
            Assert.Less(maxFrameJumpDeg, 1e-4f,
                $"Zero-dead-zone RotationComposer must not oscillate frame-to-frame (maxJump={maxFrameJumpDeg:E3} deg)");
        }

        [Test]
        public void RotationComposer_HardLimitsAndZeroSteadyStateAlloc()
        {
            const float fov = 60f;
            var brain = CreateBrain(fov, 16f / 9f);
            var target = Track(new GameObject("Target"));
            target.transform.position = new Vector3(0f, 0f, 10f);

            var vcamGo = Track(new GameObject("HardLimitCam"));
            vcamGo.transform.position = Vector3.zero;
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Lens.FieldOfView = fov;
            vcam.Target.TrackingTarget = target.transform;

            var rc = vcamGo.AddComponent<CinemachineRotationComposer>();
            rc.CenterOnActivate = true;
            rc.Damping = new Vector2(5f, 5f);
            rc.Composition.ScreenPosition = new Vector2(0f, 0.15f);
            rc.Composition.DeadZone.Enabled = true;
            rc.Composition.DeadZone.Size = new Vector2(0.1f, 0.1f);
            rc.Composition.HardLimits.Enabled = true;
            rc.Composition.HardLimits.Size = new Vector2(0.6f, 0.6f);

            Step(brain, 1f / 60f);

            // Jump target sharply upward/right: hard limits must keep target inside angular HardLimitsRect
            target.transform.position = new Vector3(15f, 8f, 10f);
            Step(brain, 1f / 60f);

            Rect hard = rc.Composition.HardLimitsRect;
            float tanHalfV = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            float tanHalfH = tanHalfV * (16f / 9f);
            float hardXMin = Mathf.Atan(2f * (hard.xMin - 0.5f) * tanHalfH) * Mathf.Rad2Deg;
            float hardXMax = Mathf.Atan(2f * (hard.xMax - 0.5f) * tanHalfH) * Mathf.Rad2Deg;
            float hardYMin = Mathf.Atan(2f * (hard.yMin - 0.5f) * tanHalfV) * Mathf.Rad2Deg;
            float hardYMax = Mathf.Atan(2f * (hard.yMax - 0.5f) * tanHalfV) * Mathf.Rad2Deg;
            Vector2 rotToTarget = brain.OutputCamera.transform.rotation.GetCameraRotationToTarget(
                target.transform.position - brain.OutputCamera.transform.position, Vector3.up);
            Assert.GreaterOrEqual(rotToTarget.y, hardXMin - 0.05f);
            Assert.LessOrEqual(rotToTarget.y, hardXMax + 0.05f);
            Assert.GreaterOrEqual(rotToTarget.x, hardYMin - 0.05f);
            Assert.LessOrEqual(rotToTarget.x, hardYMax + 0.05f);

            // Warmup & verify 0 B GC allocations on steady-state updates
            for (int i = 0; i < 10; i++)
            {
                target.transform.position = new Vector3(15f + i * 0.1f, 8f, 10f);
                Step(brain, 1f / 60f);
            }

            long beforeBytes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                target.transform.position = new Vector3(16f + (i % 5) * 0.2f, 8f, 10f);
                Step(brain, 1f / 60f);
            }
            long allocBytes = GC.GetAllocatedBytesForCurrentThread() - beforeBytes;
            Assert.AreEqual(0L, allocBytes, "RotationComposer steady-state update must allocate 0 B");
        }

        [Test]
        public void RotationComposer_SteepElevationAndZenith_NeverFlipsUpsideDownOrSpins()
        {
            const float fov = 60f;
            var brain = CreateBrain(fov, 16f / 9f);
            var target = Track(new GameObject("HighTarget"));
            // Elevation = atan2(10, 2) ~= 78.69 deg; with ScreenPosition.y = +0.25 (ay ~= +16.10 deg),
            // unclamped pitch would be -94.79 deg (upside-down + 180 deg yaw flip).
            target.transform.position = new Vector3(0f, 10f, 2f);

            var vcamGo = Track(new GameObject("SteepCam"));
            vcamGo.transform.position = Vector3.zero;
            vcamGo.transform.rotation = Quaternion.identity;
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Lens.FieldOfView = fov;
            vcam.Target.TrackingTarget = target.transform;

            var rc = vcamGo.AddComponent<CinemachineRotationComposer>();
            rc.CenterOnActivate = true;
            rc.Damping = new Vector2(0.5f, 0.5f);
            rc.Composition.ScreenPosition = new Vector2(0f, 0.25f);
            rc.Composition.DeadZone.Enabled = false;

            Step(brain, 1f / 60f);
            Assert.Greater(Vector3.Dot(brain.OutputCamera.transform.up, Vector3.up), 0f,
                "Camera must stay right-side-up when target elevation + vertical screen offset exceeds 90 deg");
            Assert.Greater(brain.OutputCamera.transform.forward.z, 0f,
                "Camera must keep facing target hemisphere (+Z) without 180 deg yaw flip");

            // Damped steady-state steps must stay right-side-up and in +Z hemisphere
            for (int i = 0; i < 30; i++)
            {
                Step(brain, 1f / 60f);
                Assert.Greater(Vector3.Dot(brain.OutputCamera.transform.up, Vector3.up), 0f);
                Assert.Greater(brain.OutputCamera.transform.forward.z, 0f);
            }

            // Exact zenith with non-zero horizontal ScreenPosition must not continuously spin yaw
            rc.Composition.ScreenPosition = new Vector2(0.25f, 0f);
            target.transform.position = new Vector3(0f, 10f, 0f);
            Step(brain, 1f / 60f);
            Quaternion zenithRot = brain.OutputCamera.transform.rotation;
            for (int i = 0; i < 20; i++)
                Step(brain, 1f / 60f);
            Assert.Less(Quaternion.Angle(zenithRot, brain.OutputCamera.transform.rotation), 0.05f,
                "Exact zenith target with non-zero ScreenPosition.x must not spin camera yaw continuously");

            // Near-zenith tiny horizontal offset (in old 1e-10..1e-8 band) must not snap yaw 90 deg in a single frame
            rc.Composition.ScreenPosition = Vector2.zero;
            target.transform.position = new Vector3(0f, 10f, 2f);
            vcam.PreviousStateIsValid = false;
            Step(brain, 1f / 60f);
            Quaternion beforeNearPole = brain.OutputCamera.transform.rotation;
            target.transform.position = new Vector3(5e-5f, 10f, 0f);
            Step(brain, 1f / 60f);
            Vector3 horizFwd = brain.OutputCamera.transform.forward;
            horizFwd.y = 0f;
            Assert.Greater(horizFwd.z, 0f,
                "Near-zenith offset (5e-5, 10, 0) must preserve +Z heading without snapping 90 deg in yaw");
            Assert.Less(Quaternion.Angle(beforeNearPole, brain.OutputCamera.transform.rotation), 15f,
                "Near-zenith offset must not teleport camera orientation in a single damped frame");

            // Control: off-pole lateral move damps yaw smoothly toward target (+X)
            target.transform.position = new Vector3(10f, 0f, 10f);
            Step(brain, 1f / 60f);
            Assert.Greater(brain.OutputCamera.transform.forward.x, 0.01f,
                "Control: off-pole lateral target must damp camera yaw toward +X");
        }

        [Test]
        public void RotationComposer_CenterOnActivateFalse_PreservesInsideAndClampsOutsideToDeadZoneEdge()
        {
            const float fov = 60f;
            var brain = CreateBrain(fov, 16f / 9f);
            var target = Track(new GameObject("Target"));
            // Place target slightly right of center (within DeadZone width 0.4 -> x in [0.3, 0.7])
            target.transform.position = new Vector3(1.5f, 0f, 10f);

            var vcamGo = Track(new GameObject("NoCenterCam"));
            vcamGo.transform.position = Vector3.zero;
            vcamGo.transform.rotation = Quaternion.identity; // looking +Z
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Lens.FieldOfView = fov;
            vcam.Target.TrackingTarget = target.transform;

            var rc = vcamGo.AddComponent<CinemachineRotationComposer>();
            rc.CenterOnActivate = false;
            rc.Damping = new Vector2(1f, 1f);
            rc.Composition.ScreenPosition = Vector2.zero;
            rc.Composition.DeadZone.Enabled = true;
            rc.Composition.DeadZone.Size = new Vector2(0.4f, 0.4f);

            // 1. Target inside dead zone on initial activation -> orientation preserved exactly
            Step(brain, 1f / 60f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, brain.OutputCamera.transform.rotation), 0.01f,
                "CenterOnActivate=false must preserve initial orientation when target is already inside dead zone");

            // 2. Target far outside dead zone on re-activation -> snaps to nearest dead-zone edge (xMax=0.7), not center (0.5)
            target.transform.position = new Vector3(10f, 0f, 10f); // 45 deg right
            vcamGo.transform.rotation = Quaternion.identity;
            vcam.PreviousStateIsValid = false;
            Step(brain, 1f / 60f);

            Vector3 vp = brain.OutputCamera.WorldToViewportPoint(target.transform.position);
            Assert.AreEqual(0.7f, vp.x, 0.01f,
                "CenterOnActivate=false must clamp an out-of-dead-zone target to the nearest dead-zone edge, not center");
        }

        [Test]
        public void RotationComposer_PhysicalLensMode_AndBehindCameraRecovery()
        {
            const float fov = 60f;
            const float aspect = 16f / 9f;
            var brain = CreateBrain(fov, aspect);
            brain.LensModeOverride.Enabled = true;
            brain.LensModeOverride.DefaultMode = LensSettings.OverrideModes.Physical;

            var target = Track(new GameObject("Target"));
            target.transform.position = new Vector3(0f, 0f, 10f);

            var vcamGo = Track(new GameObject("PhysCam"));
            vcamGo.transform.position = Vector3.zero;
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Lens.ModeOverride = LensSettings.OverrideModes.Physical;
            vcam.Lens.FieldOfView = fov;
            vcam.Lens.PhysicalProperties.LensShift = new Vector2(0.1f, -0.05f);
            vcam.Target.TrackingTarget = target.transform;

            var rc = vcamGo.AddComponent<CinemachineRotationComposer>();
            rc.CenterOnActivate = true;
            rc.Damping = Vector2.zero;
            rc.Composition.ScreenPosition = new Vector2(0f, 0.1f);
            rc.Composition.DeadZone.Enabled = false;

            Step(brain, 1f / 60f);
            // Physical LensShift is applied to camera projection, not RotationComposer's FOV angular bounds
            Quaternion shiftedRot = brain.OutputCamera.transform.rotation;
            vcam.Lens.PhysicalProperties.LensShift = Vector2.zero;
            vcam.PreviousStateIsValid = false;
            Step(brain, 1f / 60f);
            Quaternion unshiftedRot = brain.OutputCamera.transform.rotation;
            Assert.Less(Quaternion.Angle(shiftedRot, unshiftedRot), 0.01f,
                "RotationComposer angular bounds depend on FOV/aspect and remain consistent across physical LensShift");

            // Behind-camera recovery: teleport target directly behind camera (localDir.z < 0)
            target.transform.position = new Vector3(0.5f, 0f, -10f);
            Step(brain, 1f / 60f);
            Assert.Less(brain.OutputCamera.transform.forward.z, -0.5f,
                "RotationComposer must recover cleanly when target moves behind camera");
        }

        private sealed class SmartClockProbeExtension : CinemachineExtension
        {
            public int FixedUpdates;
            public int LateUpdates;

            protected override void PostPipelineStageCallback(
                CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage,
                ref CameraState state, float deltaTime)
            {
                if (stage != CinemachineCore.Stage.Finalize || deltaTime < 0f)
                    return;
                if (Time.inFixedTimeStep)
                    ++FixedUpdates;
                else
                    ++LateUpdates;
            }
        }

        private sealed class FixedStepTargetMover : MonoBehaviour
        {
            public bool MoveInFixed;

            private void FixedUpdate()
            {
                if (MoveInFixed)
                    transform.position += new Vector3(0.05f, 0f, 0f);
            }
        }

        [UnityTest]
        public IEnumerator SmartUpdate_StationaryRigidbodyUsesLateClock_AndPhysicsMovingSwitchesToFixedClock()
        {
            yield return null;

            // 1. Stationary target with Rigidbody(interpolation=None) must stay on LateUpdate clock (not forced to FixedUpdate)
            var statTarget = Track(new GameObject("StatRbTarget"));
            statTarget.transform.position = new Vector3(0f, 0f, 10f);
            var statRb = statTarget.AddComponent<Rigidbody>();
            statRb.useGravity = false;
            statRb.interpolation = RigidbodyInterpolation.None;

            var statVcamGo = Track(new GameObject("StatRbVCam"));
            var statVcam = statVcamGo.AddComponent<CinemachineCamera>();
            statVcam.OutputChannel = OutputChannels.Channel01;
            statVcam.Target.TrackingTarget = statTarget.transform;
            statVcamGo.AddComponent<CinemachineFollow>();
            var statProbe = statVcamGo.AddComponent<SmartClockProbeExtension>();

            var statBrainGo = Track(new GameObject("StatRbBrain"));
            statBrainGo.AddComponent<Camera>();
            var statBrain = statBrainGo.AddComponent<CinemachineBrain>();
            statBrain.OutputCamera.enabled = false;
            statBrain.ChannelMask = OutputChannels.Channel01;
            statBrain.UpdateMethod = CinemachineBrain.UpdateMethods.SmartUpdate;
            statBrain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;

            // 2. Control: target with Rigidbody(interpolation=None) actively moving in FixedUpdate switches to FixedUpdate clock
            var movTarget = Track(new GameObject("MovRbTarget"));
            movTarget.transform.position = new Vector3(0f, 0f, 10f);
            var movRb = movTarget.AddComponent<Rigidbody>();
            movRb.useGravity = false;
            movRb.interpolation = RigidbodyInterpolation.None;
            var mover = movTarget.AddComponent<FixedStepTargetMover>();
            mover.MoveInFixed = true;

            var movVcamGo = Track(new GameObject("MovRbVCam"));
            var movVcam = movVcamGo.AddComponent<CinemachineCamera>();
            movVcam.OutputChannel = OutputChannels.Channel02;
            movVcam.Target.TrackingTarget = movTarget.transform;
            movVcamGo.AddComponent<CinemachineFollow>();
            var movProbe = movVcamGo.AddComponent<SmartClockProbeExtension>();

            var movBrainGo = Track(new GameObject("MovRbBrain"));
            movBrainGo.AddComponent<Camera>();
            var movBrain = movBrainGo.AddComponent<CinemachineBrain>();
            movBrain.OutputCamera.enabled = false;
            movBrain.ChannelMask = OutputChannels.Channel02;
            movBrain.UpdateMethod = CinemachineBrain.UpdateMethods.SmartUpdate;
            movBrain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;

            for (int i = 0; i < 12; i++)
            {
                yield return new WaitForFixedUpdate();
                yield return null;
            }

            Assert.AreEqual(0, statProbe.FixedUpdates,
                "SmartUpdate must keep a stationary Rigidbody target on LateUpdate instead of forcing FixedUpdate");
            Assert.GreaterOrEqual(statProbe.LateUpdates, 10,
                "SmartUpdate must update a stationary Rigidbody target on LateUpdate every frame");

            Assert.Greater(movProbe.FixedUpdates, 0,
                "SmartUpdate control: a target actively moving in FixedUpdate must switch to the FixedUpdate clock");
        }

        private sealed class FirstFrameMover : MonoBehaviour
        {
            public Vector3 Delta;
            public bool Moved;

            private void Update()
            {
                if (!Moved)
                {
                    Moved = true;
                    transform.position += Delta;
                }
            }
        }

        [UnityTest]
        public IEnumerator CinemachineBrain_Start_SnapsInitialPoseBeforeFirstFrameUpdate()
        {
            // Set up between frames so Start seeds damping before the first Update.
            yield return new WaitForEndOfFrame();
            var target = Track(new GameObject("StartSnapTarget"));
            target.transform.position = new Vector3(0f, 0f, 0f);
            var mover = target.AddComponent<FirstFrameMover>();
            mover.Delta = new Vector3(10f, 0f, 0f);

            var vcamGo = Track(new GameObject("StartSnapVCam"));
            vcamGo.transform.position = new Vector3(0f, 5f, -5f);
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Target.TrackingTarget = target.transform;
            var follow = vcamGo.AddComponent<CinemachineFollow>();
            follow.TrackerSettings.BindingMode = BindingMode.WorldSpace;
            follow.TrackerSettings.PositionDamping = new Vector3(2f, 2f, 2f);
            follow.FollowOffset = new Vector3(0f, 2f, -5f);

            var brainGo = Track(new GameObject("StartSnapBrain"));
            brainGo.transform.position = new Vector3(99f, 99f, 99f);
            brainGo.AddComponent<Camera>();
            var brain = brainGo.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);

            // A null yield can resume after Update but before LateUpdate publishes the shot.
            yield return new WaitForEndOfFrame();

            Assert.IsTrue(mover.Moved, "FirstFrameMover.Update must have shifted target on frame 1");
            Assert.IsNotNull(brain.ActiveVirtualCamera, "Brain must activate the seeded virtual camera by the first LateUpdate()");
            float camX = brain.OutputCamera.transform.position.x;
            // Without Brain.Start(), frame-1 LateUpdate would snap straight to x = 10.0!
            // With Brain.Start(), Start() snapped to x = 0.0 and frame-1 LateUpdate damped only partway toward 10.0.
            Assert.GreaterOrEqual(camX, 0f, $"Camera X should be >= 0 after moving right, got {camX}");
            Assert.Less(camX, 4.0f,
                $"CinemachineBrain.Start() must snap to initial target pose (x=0) before frame-1 Update moves target to x=10; got x={camX:F3}");
        }
    }
}
