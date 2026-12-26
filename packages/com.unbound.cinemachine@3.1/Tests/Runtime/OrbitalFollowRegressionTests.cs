using System.Collections;
using NUnit.Framework;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;
using UnityEngine.TestTools;

namespace Unity.Cinemachine.Tests
{
    public class OrbitalFollowRegressionTests
    {
        private sealed class DefaultOrderLateUpdateTarget : MonoBehaviour
        {
            public int Moves;

            private void LateUpdate()
            {
                Moves++;
                transform.position = new Vector3(Moves * 2f, 0f, 0f);
            }
        }

        [Test]
        public void OrbitRotationIsImmediateWhileTargetTranslationDamps()
        {
            var target = new GameObject("Target");
            var vcamGo = new GameObject("OrbitalCam");
            var camGo = new GameObject("OutputCam");
            try
            {
                var vcam = vcamGo.AddComponent<CinemachineCamera>();
                vcam.Follow = target.transform;
                var orbital = vcamGo.AddComponent<CinemachineOrbitalFollow>();
                orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
                orbital.Radius = 6f;
                orbital.TrackerSettings.BindingMode = BindingMode.WorldSpace;
                orbital.TrackerSettings.PositionDamping = Vector3.one;
                orbital.HorizontalAxis.Value = 0f;
                orbital.VerticalAxis.Value = 0f;

                var cam = camGo.AddComponent<Camera>();
                var brain = camGo.AddComponent<CinemachineBrain>();
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;

                brain.ManualUpdate(1, -1f);
                Assert.Less(Vector3.Distance(cam.transform.position, new Vector3(0f, 0f, -6f)), 1e-4f);

                // Orbit 90 degrees in one frame while target is stationary: camera must land
                // immediately on the orbit sphere without chord-cutting or PositionDamping lag.
                const float dt = 1f / 60f;
                orbital.HorizontalAxis.Value = 90f;
                brain.ManualUpdate(2, dt);
                Assert.Less(Vector3.Distance(cam.transform.position, new Vector3(-6f, 0f, 0f)), 1e-4f);
                Assert.AreEqual(6f, cam.transform.position.magnitude, 1e-4f);

                // Control: translating the target MUST still damp with PositionDamping = (1, 1, 1).
                target.transform.position = new Vector3(0f, 0f, 10f);
                brain.ManualUpdate(3, dt);
                float expectedZ = Damper.Damp(10f, 1f, dt);
                Assert.AreEqual(-6f, cam.transform.position.x, 1e-4f);
                Assert.AreEqual(expectedZ, cam.transform.position.z, 1e-4f);
                Assert.Less(cam.transform.position.z, 2f);
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(vcamGo);
                Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void RotationDampingBypassKeepsTargetCenteredDuringOrbitButDampsTargetMotion()
        {
            var target = new GameObject("Target");
            var vcamGo = new GameObject("OrbitalCam");
            var camGo = new GameObject("OutputCam");
            try
            {
                var vcam = vcamGo.AddComponent<CinemachineCamera>();
                vcam.Follow = target.transform;
                vcam.LookAt = target.transform;

                var orbital = vcamGo.AddComponent<CinemachineOrbitalFollow>();
                orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.ThreeRing;
                orbital.Orbits = new Cinemachine3OrbitRig.Settings
                {
                    Top = new Cinemachine3OrbitRig.Orbit { Height = 4.5f, Radius = 3f },
                    Center = new Cinemachine3OrbitRig.Orbit { Height = 2.5f, Radius = 6f },
                    Bottom = new Cinemachine3OrbitRig.Orbit { Height = 0.4f, Radius = 1.3f },
                    SplineCurvature = 0.2f,
                };
                orbital.TrackerSettings.BindingMode = BindingMode.LazyFollow;
                orbital.TrackerSettings.PositionDamping = Vector3.one;
                orbital.HorizontalAxis.Value = 0f;
                orbital.VerticalAxis.Range = new Vector2(-10f, 45f);
                orbital.VerticalAxis.Value = 17.5f;

                var composer = vcamGo.AddComponent<CinemachineRotationComposer>();
                composer.TargetOffset = new Vector3(0f, 1.5f, 0f);
                composer.Damping = new Vector2(0.5f, 0.5f);
                composer.Composition.DeadZone.Enabled = false;

                var cam = camGo.AddComponent<Camera>();
                cam.aspect = 16f / 9f;
                var brain = camGo.AddComponent<CinemachineBrain>();
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;

                const float dt = 1f / 60f;
                brain.ManualUpdate(1, -1f);
                Vector3 lookPoint = target.transform.position + composer.TargetOffset;
                Vector3 vpInit = cam.WorldToViewportPoint(lookPoint);
                Assert.AreEqual(0.5f, vpInit.x, 1e-3f);
                Assert.AreEqual(0.5f, vpInit.y, 1e-3f);

                // Orbit aggressively both horizontally (+65 deg) and vertically (+18 deg) across frames.
                for (int frame = 2; frame <= 12; frame++)
                {
                    orbital.HorizontalAxis.Value += 6f;
                    orbital.VerticalAxis.Value += 1.5f;
                    brain.ManualUpdate(frame, dt);
                    Vector3 vp = cam.WorldToViewportPoint(lookPoint);
                    Assert.AreEqual(0.5f, vp.x, 2e-3f, $"Frame {frame}: target drifted horizontally off-center during orbit");
                    Assert.AreEqual(0.5f, vp.y, 2e-3f, $"Frame {frame}: target drifted vertically off-center during orbit");
                    Assert.Greater(vp.z, 0f);
                }

                // Control: when the target suddenly translates sideways (no user orbit), RotationComposer
                // damping MUST NOT be bypassed — target must visibly lag off center on the next frame.
                target.transform.position += cam.transform.right * 4f;
                lookPoint = target.transform.position + composer.TargetOffset;
                brain.ManualUpdate(13, dt);
                Vector3 vpAfterTargetMove = cam.WorldToViewportPoint(lookPoint);
                Assert.Greater(Mathf.Abs(vpAfterTargetMove.x - 0.5f), 0.05f,
                    "Target translation must retain RotationComposer aim damping rather than bypassing it.");
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(vcamGo);
                Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void LazyFollowIgnoresTargetSpinAvoidsOrbitRunawayAndSwingsBehindLateralMotion()
        {
            var target = new GameObject("Target");
            var vcamGo = new GameObject("OrbitalCam");
            var camGo = new GameObject("OutputCam");
            try
            {
                var vcam = vcamGo.AddComponent<CinemachineCamera>();
                vcam.Follow = target.transform;
                var orbital = vcamGo.AddComponent<CinemachineOrbitalFollow>();
                orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
                orbital.Radius = 5f;
                orbital.TrackerSettings.BindingMode = BindingMode.LazyFollow;
                orbital.TrackerSettings.PositionDamping = Vector3.zero;
                orbital.TrackerSettings.RotationDamping = new Vector3(0.2f, 0.2f, 0.2f);
                orbital.HorizontalAxis.Value = 0f;
                orbital.VerticalAxis.Value = 0f;

                var cam = camGo.AddComponent<Camera>();
                var brain = camGo.AddComponent<CinemachineBrain>();
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;

                const float dt = 1f / 60f;
                brain.ManualUpdate(1, -1f);
                Vector3 initialPos = cam.transform.position;

                // 1. Spinning the target transform in place must not move a LazyFollow camera.
                target.transform.rotation = Quaternion.Euler(0f, 135f, 0f);
                brain.ManualUpdate(2, dt);
                Assert.Less(Vector3.Distance(cam.transform.position, initialPos), 1e-4f);

                // 2. User mouse orbit (+45 deg) while target is stationary must settle immediately
                // with zero runaway spinning on subsequent idle frames.
                orbital.HorizontalAxis.Value = 45f;
                brain.ManualUpdate(3, dt);
                Vector3 orbitedPos = cam.transform.position;
                for (int frame = 4; frame <= 20; frame++)
                {
                    brain.ManualUpdate(frame, dt);
                    Assert.Less(Vector3.Distance(cam.transform.position, orbitedPos), 1e-4f,
                        $"LazyFollow drifted on idle frame {frame} after user orbit.");
                }

                // 3. Reset to 0 deg and move target continuously laterally (+X): LazyFollow must
                // smoothly swing the camera behind the direction of travel (-X side of target).
                orbital.HorizontalAxis.Value = 0f;
                target.transform.position = Vector3.zero;
                target.transform.rotation = Quaternion.identity;
                brain.ManualUpdate(21, -1f);
                for (int frame = 22; frame <= 80; frame++)
                {
                    target.transform.position += Vector3.right * 0.25f;
                    brain.ManualUpdate(frame, dt);
                }
                Vector3 toCam = (cam.transform.position - target.transform.position).normalized;
                Assert.Less(toCam.x, -0.5f,
                    $"Expected LazyFollow camera to swing behind +X travel direction, got offset dir {toCam}");
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(vcamGo);
                Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void ThreeRingSplineCurvatureInterpolatesSmoothlyThroughAllThreeRings()
        {
            var target = new GameObject("Target");
            var vcamGo = new GameObject("OrbitalCam");
            var camGo = new GameObject("OutputCam");
            try
            {
                var vcam = vcamGo.AddComponent<CinemachineCamera>();
                vcam.Follow = target.transform;
                var orbital = vcamGo.AddComponent<CinemachineOrbitalFollow>();
                orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.ThreeRing;
                orbital.TrackerSettings.BindingMode = BindingMode.WorldSpace;
                orbital.TrackerSettings.PositionDamping = Vector3.zero;
                orbital.HorizontalAxis.Value = 0f;
                orbital.VerticalAxis.Range = new Vector2(0f, 100f);
                orbital.Orbits = new Cinemachine3OrbitRig.Settings
                {
                    Top = new Cinemachine3OrbitRig.Orbit { Height = 4.5f, Radius = 3.0f },
                    Center = new Cinemachine3OrbitRig.Orbit { Height = 2.5f, Radius = 6.0f },
                    Bottom = new Cinemachine3OrbitRig.Orbit { Height = 0.4f, Radius = 1.3f },
                    SplineCurvature = 0f,
                };

                var cam = camGo.AddComponent<Camera>();
                var brain = camGo.AddComponent<CinemachineBrain>();
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;

                int frame = 1;
                void Sample(float verticalNormalized, out float radius, out float height)
                {
                    orbital.VerticalAxis.Value = verticalNormalized * 100f;
                    brain.ManualUpdate(frame++, -1f);
                    Vector3 p = cam.transform.position;
                    radius = -p.z;
                    height = p.y;
                }

                // Control: SplineCurvature = 0 is exact piecewise linear.
                Sample(0.25f, out float rLinLow, out float hLinLow);
                Sample(0.75f, out float rLinHigh, out float hLinHigh);
                Assert.AreEqual(3.65f, rLinLow, 1e-4f);
                Assert.AreEqual(1.45f, hLinLow, 1e-4f);
                Assert.AreEqual(4.50f, rLinHigh, 1e-4f);
                Assert.AreEqual(3.50f, hLinHigh, 1e-4f);

                // For any curvature in (0, 1], endpoints and center pass through exact rings,
                // and curvature smoothly bulges outward relative to the sharp linear chord.
                float[] curvatures = { 0.2f, 0.5f, 1.0f };
                float prevBulge = 0f;
                for (int i = 0; i < curvatures.Length; i++)
                {
                    orbital.Orbits.SplineCurvature = curvatures[i];
                    Sample(0f, out float r0, out float h0);
                    Sample(0.5f, out float r1, out float h1);
                    Sample(1f, out float r2, out float h2);
                    Assert.AreEqual(orbital.Orbits.Bottom.Radius, r0, 1e-4f);
                    Assert.AreEqual(orbital.Orbits.Bottom.Height, h0, 1e-4f);
                    Assert.AreEqual(orbital.Orbits.Center.Radius, r1, 1e-4f);
                    Assert.AreEqual(orbital.Orbits.Center.Height, h1, 1e-4f);
                    Assert.AreEqual(orbital.Orbits.Top.Radius, r2, 1e-4f);
                    Assert.AreEqual(orbital.Orbits.Top.Height, h2, 1e-4f);

                    Sample(0.25f, out float rQ1, out _);
                    float bulge = rQ1 - rLinLow;
                    Assert.Greater(bulge, prevBulge);
                    prevBulge = bulge;
                }

                // At SplineCurvature = 1, the spline is C1-continuous across t = 0.5 (no kink).
                orbital.Orbits.SplineCurvature = 1f;
                const float eps = 1e-3f;
                Sample(0.5f - eps, out float rMinus, out float hMinus);
                Sample(0.5f, out float rMid, out float hMid);
                Sample(0.5f + eps, out float rPlus, out float hPlus);
                float leftSlopeR = (rMid - rMinus) / eps;
                float rightSlopeR = (rPlus - rMid) / eps;
                float leftSlopeH = (hMid - hMinus) / eps;
                float rightSlopeH = (hPlus - hMid) / eps;
                Assert.AreEqual(leftSlopeR, rightSlopeR, 0.05f);
                Assert.AreEqual(leftSlopeH, rightSlopeH, 0.05f);
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(vcamGo);
                Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void DefaultInputAxisDriverHandlesMomentaryResetAndClampWallVelocity()
        {
            const float dt = 1f / 60f;

            // 1. Momentary axis springs toward Center + input and returns to Center when released.
            var momentary = InputAxis.DefaultMomentary;
            var driver = new DefaultInputAxisDriver { AccelTime = 0.05f, DecelTime = 0.05f };
            for (int i = 0; i < 30; i++)
                driver.ProcessInput(ref momentary, 1f, dt);
            Assert.Greater(momentary.Value, 0.9f);
            for (int i = 0; i < 30; i++)
                driver.ProcessInput(ref momentary, 0f, dt);
            Assert.Less(Mathf.Abs(momentary.Value), 0.05f);

            // 2. Non-wrapping axis hitting its upper clamp clears trapped outward velocity so
            // reversing input moves off the clamp immediately.
            var pitch = new InputAxis
            {
                Value = 44f,
                Center = 17.5f,
                Range = new Vector2(-10f, 45f),
                Wrap = false,
            };
            var pitchDriver = new DefaultInputAxisDriver { AccelTime = 0f, DecelTime = 0.2f };
            pitchDriver.ProcessInput(ref pitch, 200f, dt);
            Assert.AreEqual(45f, pitch.Value, 1e-5f);
            // Reverse input on the very next frame: must move downward immediately.
            pitchDriver.ProcessInput(ref pitch, -60f, dt);
            Assert.Less(pitch.Value, 45f, "Velocity should clear at clamp wall so reversing responds immediately.");

            // 3. Negative deltaTime resets velocity without moving axis.
            var resetAxis = new InputAxis { Value = 10f, Range = new Vector2(-180f, 180f), Wrap = true };
            var resetDriver = new DefaultInputAxisDriver { AccelTime = 0f, DecelTime = 0.5f };
            resetDriver.ProcessInput(ref resetAxis, 120f, dt);
            float valueBeforeReset = resetAxis.Value;
            resetDriver.ProcessInput(ref resetAxis, 0f, -1f);
            Assert.AreEqual(valueBeforeReset, resetAxis.Value, 1e-5f);
            resetDriver.ProcessInput(ref resetAxis, 0f, dt);
            Assert.AreEqual(valueBeforeReset, resetAxis.Value, 1e-5f);
        }

#if CINEMACHINE_PHYSICS
        [Test]
        public void DeoccluderRotatesPreviousDisplacementWithOrbitBypass()
        {
            var target = new GameObject("Target");
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var vcamGo = new GameObject("OrbitalCam");
            var camGo = new GameObject("OutputCam");
            try
            {
                target.transform.position = Vector3.zero;
                // Place a thin wall at z = -3 directly between target (0,0,0) and initial camera (0,0,-6).
                wall.transform.position = new Vector3(0f, 0f, -3f);
                wall.transform.localScale = new Vector3(1f, 4f, 0.2f);
                Physics.SyncTransforms();

                var vcam = vcamGo.AddComponent<CinemachineCamera>();
                vcam.Follow = target.transform;
                vcam.LookAt = target.transform;

                var orbital = vcamGo.AddComponent<CinemachineOrbitalFollow>();
                orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
                orbital.Radius = 6f;
                orbital.TrackerSettings.BindingMode = BindingMode.WorldSpace;
                orbital.TrackerSettings.PositionDamping = Vector3.zero;
                orbital.HorizontalAxis.Value = 0f;
                orbital.VerticalAxis.Value = 0f;

                var deoccluder = vcamGo.AddComponent<CinemachineDeoccluder>();
                deoccluder.CollideAgainst = ~0;
                deoccluder.AvoidObstacles.Enabled = true;
                deoccluder.AvoidObstacles.Damping = 1f;
                deoccluder.AvoidObstacles.DampingWhenOccluded = 0f;
                deoccluder.AvoidObstacles.CameraRadius = 0.1f;

                var cam = camGo.AddComponent<Camera>();
                var brain = camGo.AddComponent<CinemachineBrain>();
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;

                // Frame 1: occluded by wall at z = -3 -> pulled forward along +Z.
                brain.ManualUpdate(1, -1f);
                Assert.IsTrue(deoccluder.IsTargetObscured(vcam));
                Assert.Greater(cam.transform.position.z, -3.5f);

                // Frame 2: orbit 90 degrees so camera is at (-6, 0, 0), clear of wall, while Damping = 1
                // decays the previous displacement. With RotationDampingBypass applied, the decaying
                // displacement stays along +X (toward target) instead of pushing sideways along +Z.
                orbital.HorizontalAxis.Value = 90f;
                brain.ManualUpdate(2, 1f / 60f);
                Assert.IsFalse(deoccluder.IsTargetObscured(vcam));
                Assert.AreEqual(0f, cam.transform.position.z, 1e-2f,
                    "Previous deoccluder displacement should rotate with orbital bypass instead of pushing sideways.");
                Assert.Greater(cam.transform.position.x, -5.5f);
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(vcamGo);
                Object.DestroyImmediate(wall);
                Object.DestroyImmediate(target);
            }
        }
#endif

        [Test]
        public void LazyFollowDoesNotOvershootUnderHighRotationDamping()
        {
            var target = new GameObject("Target");
            var vcamGo = new GameObject("OrbitalCam");
            var camGo = new GameObject("OutputCam");
            try
            {
                var vcam = vcamGo.AddComponent<CinemachineCamera>();
                vcam.Follow = target.transform;
                vcam.LookAt = target.transform;

                var orbital = vcamGo.AddComponent<CinemachineOrbitalFollow>();
                orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
                orbital.Radius = 3f;
                orbital.TrackerSettings.BindingMode = BindingMode.LazyFollow;
                orbital.TrackerSettings.PositionDamping = Vector3.zero;
                orbital.TrackerSettings.RotationDamping = new Vector3(0f, 3f, 0f);
                orbital.HorizontalAxis.Value = 0f;
                orbital.VerticalAxis.Value = 0f;

                var composer = vcamGo.AddComponent<CinemachineRotationComposer>();
                composer.Damping = Vector2.zero;

                var cam = camGo.AddComponent<Camera>();
                var brain = camGo.AddComponent<CinemachineBrain>();
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;

                brain.ManualUpdate(1, -1f);
                float dt = 1f / 60f;
                // Move rapidly along +X (90 degrees right of initial +Z facing) under high rotation damping.
                for (int i = 2; i <= 121; i++)
                {
                    target.transform.position += Vector3.right * (15f * dt);
                    brain.ManualUpdate(i, dt);
                    float yaw = Vector3.SignedAngle(Vector3.forward, cam.transform.forward, Vector3.up);
                    Assert.LessOrEqual(yaw, 91f, "LazyFollow must not overshoot past the travel direction (+90 deg).");
                }

                // After stopping, camera continues settling toward +90 deg without overshooting past it.
                for (int i = 122; i <= 300; i++)
                {
                    brain.ManualUpdate(i, dt);
                    float yaw = Vector3.SignedAngle(Vector3.forward, cam.transform.forward, Vector3.up);
                    Assert.LessOrEqual(yaw, 91f, "LazyFollow must not overshoot after stopping.");
                }
                float finalYaw = Vector3.SignedAngle(Vector3.forward, cam.transform.forward, Vector3.up);
                Assert.Greater(finalYaw, 70f, "LazyFollow should still align behind lateral travel.");
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(vcamGo);
                Object.DestroyImmediate(target);
            }
        }

        [UnityTest]
        public IEnumerator BrainRunsAfterDefaultOrderLateUpdateTarget()
        {
            yield return new WaitForEndOfFrame();

            var targetGo = new GameObject("LateUpdateTarget");
            var target = targetGo.AddComponent<DefaultOrderLateUpdateTarget>();
            var vcamGo = new GameObject("FollowCam");
            var camGo = new GameObject("OutputCam");
            try
            {
                var vcam = vcamGo.AddComponent<CinemachineCamera>();
                vcam.Follow = target.transform;
                vcamGo.AddComponent<CinemachineHardLockToTarget>();

                var cam = camGo.AddComponent<Camera>();
                var brain = camGo.AddComponent<CinemachineBrain>();
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
                brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;

                for (int i = 0; i < 4; i++)
                {
                    yield return new WaitForEndOfFrame();
                    Assert.Greater(target.Moves, 0);
                    Assert.AreEqual(target.transform.position.x, cam.transform.position.x, 1e-4f,
                        "CinemachineBrain (executionOrder 100) must run after default-order LateUpdate scripts with zero 1-frame lag.");
                }
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(vcamGo);
                Object.DestroyImmediate(targetGo);
            }
        }
    }
}
