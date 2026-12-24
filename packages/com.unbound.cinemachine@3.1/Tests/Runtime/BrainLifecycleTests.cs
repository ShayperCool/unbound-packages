using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Unity.Cinemachine.Tests
{
    public class BrainLifecycleTests
    {
        [DefaultExecutionOrder(-100)]
        private sealed class MovingTarget : MonoBehaviour
        {
            public bool Fixed;
            public int Moves;

            private void Move()
            {
                ++Moves;
                transform.position += Vector3.right;
            }

            private void Update()
            {
                if (!Fixed)
                    Move();
            }

            private void FixedUpdate()
            {
                if (Fixed)
                    Move();
            }
        }

        [Test]
        public void PositionComposerTurnsAroundTrackedPointWhileDampingDepth()
        {
            var target = new GameObject("Pivot");
            var shot = new GameObject("Orbit").AddComponent<CinemachineCamera>();
            var camera = new GameObject("Output").AddComponent<Camera>();
            var brain = camera.gameObject.AddComponent<CinemachineBrain>();
            try
            {
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
                target.transform.position = new Vector3(3, 2, 8);
                shot.Follow = target.transform;
                var body = shot.gameObject.AddComponent<CinemachinePositionComposer>();
                body.CameraDistance = 12;
                body.Damping = Vector3.one;
                body.Composition.ScreenPosition = Vector2.zero;
                body.Composition.DeadZone.Enabled = false;
                brain.ManualUpdate(100, -1);
                const float dt = 1f / 60;
                shot.transform.rotation = Quaternion.Euler(0, 90, 0);
                brain.ManualUpdate(101, dt);
                Assert.Less(Vector3.Distance(camera.transform.position, new Vector3(-9, 2, 8)), 0.0001f);

                // Translate along the optical axis, then turn while depth is still settling.
                target.transform.position += Vector3.right * 4;
                brain.ManualUpdate(102, dt);
                float remaining = 4 - Damper.Damp(4, 1, dt);
                Assert.AreEqual(-5 - remaining, camera.transform.position.x, 0.0001f);
                shot.transform.rotation = Quaternion.Euler(0, 180, 0);
                brain.ManualUpdate(103, dt);
                remaining -= Damper.Damp(remaining, 1, dt);
                Assert.Less(Vector3.Distance(camera.transform.position, new Vector3(7, 2, 20 + remaining)), 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(shot.gameObject);
                Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void PositionComposerProjectsBoundsAtRequestedDepthWhileReceding()
        {
            var target = new GameObject("Target");
            var shot = new GameObject("Perspective").AddComponent<CinemachineCamera>();
            var camera = new GameObject("Output").AddComponent<Camera>();
            var brain = camera.gameObject.AddComponent<CinemachineBrain>();
            try
            {
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
                camera.aspect = 1;
                shot.Lens.FieldOfView = 90;
                shot.Follow = target.transform;
                var body = shot.gameObject.AddComponent<CinemachinePositionComposer>();
                body.CameraDistance = 10;
                body.Damping = Vector3.one;
                body.Composition.ScreenPosition = Vector2.zero;
                body.Composition.DeadZone.Enabled = false;
                body.Composition.HardLimits.Enabled = true;
                body.Composition.HardLimits.Size = new Vector2(0.5f, 0.5f);
                brain.ManualUpdate(1, -1);

                target.transform.position = new Vector3(12, 0, 6);
                const float dt = 1f / 60;
                brain.ManualUpdate(2, dt);
                // At 90 degrees and aspect 1, half the viewport spans 10 units
                // at the requested depth. The right boundary is 5 from center.
                Assert.AreEqual(7, camera.transform.position.x, 0.0001f);
                Assert.AreEqual(-10 + Damper.Damp(6, 1, dt), camera.transform.position.z, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(shot.gameObject);
                Object.DestroyImmediate(target.gameObject);
            }
        }

        private sealed class SoloShot : ICinemachineCamera
        {
            public string Name => "Solo";
            public string Description => Name;
            public ICinemachineMixer ParentCamera => null;
            public bool IsValid => true;
            public CameraState State { get; private set; }
            public int Samples;
            public int Snaps;
            public bool Activated;

            public void OnCameraActivated(ICinemachineCamera.ActivationEventParams evt) => Activated = true;

            public void UpdateCameraState(Vector3 worldUp, float deltaTime)
            {
                if (deltaTime < 0)
                    ++Snaps;
                var state = CameraState.Default;
                state.RawPosition = Vector3.right * ++Samples;
                State = state;
            }
        }

        [UnityTest]
        public IEnumerator SoloOutsideRegistrySamplesOnStartupAndEachLateUpdate()
        {
            yield return new WaitForEndOfFrame();
            var previous = CinemachineCore.SoloCamera;
            var camera = new GameObject("Output").AddComponent<Camera>();
            var brain = camera.gameObject.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
            var shot = new SoloShot();
            try
            {
                CinemachineCore.SoloCamera = shot;
                for (int frame = 1; frame <= 4; ++frame)
                {
                    yield return new WaitForEndOfFrame();
                    Assert.AreSame(shot, brain.ActiveVirtualCamera);
                    Assert.IsTrue(shot.Activated);
                    Assert.AreEqual(1, shot.Snaps);
                    Assert.AreEqual(frame + 1, shot.Samples);
                    Assert.AreEqual(shot.Samples, camera.transform.position.x);
                }
            }
            finally
            {
                CinemachineCore.SoloCamera = previous;
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator SoloWithDifferentChannelTracksEveryFrame()
        {
            yield return new WaitForEndOfFrame();
            var previous = CinemachineCore.SoloCamera;
            var camera = new GameObject("Output").AddComponent<Camera>();
            var brain = camera.gameObject.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
            brain.ChannelMask = OutputChannels.Default;
            var shot = new GameObject("Solo").AddComponent<CinemachineCamera>();
            var target = new GameObject("Target");
            try
            {
                shot.OutputChannel = OutputChannels.Channel01;
                shot.StandbyUpdate = CinemachineVirtualCameraBase.StandbyUpdateMode.Never;
                shot.Follow = target.transform;
                shot.gameObject.AddComponent<CinemachineHardLockToTarget>();
                shot.UpdateCameraState(Vector3.up, -1);
                CinemachineCore.SoloCamera = shot;
                for (int frame = 1; frame <= 4; ++frame)
                {
                    target.transform.position = Vector3.right * frame;
                    yield return new WaitForEndOfFrame();
                    Assert.AreSame(shot, brain.ActiveVirtualCamera);
                    Assert.AreEqual(target.transform.position, camera.transform.position);
                }
            }
            finally
            {
                CinemachineCore.SoloCamera = previous;
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(shot.gameObject);
                Object.DestroyImmediate(target);
            }
        }

        [UnityTest]
        public IEnumerator LateOutputFollowsUpdate() => CheckClock(CinemachineBrain.UpdateMethods.LateUpdate);

        [UnityTest]
        public IEnumerator SmartOutputFollowsNonPhysicsTarget() => CheckClock(CinemachineBrain.UpdateMethods.SmartUpdate);

        [UnityTest]
        public IEnumerator FixedOutputFollowsPhysicsClock() => CheckClock(CinemachineBrain.UpdateMethods.FixedUpdate);

        private static IEnumerator CheckClock(CinemachineBrain.UpdateMethods method)
        {
            // Start with a complete PlayerLoop iteration even when this test resumes after Update.
            yield return new WaitForEndOfFrame();
            var target = new GameObject("Moving target").AddComponent<MovingTarget>();
            target.Fixed = method == CinemachineBrain.UpdateMethods.FixedUpdate;
            var shot = new GameObject("Tracking shot").AddComponent<CinemachineCamera>();
            shot.StandbyUpdate = CinemachineVirtualCameraBase.StandbyUpdateMode.Never;
            shot.Follow = target.transform;
            shot.gameObject.AddComponent<CinemachineHardLockToTarget>();
            var camera = new GameObject("Output").AddComponent<Camera>();
            var brain = camera.gameObject.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = method;
            brain.BlendUpdateMethod = target.Fixed ? CinemachineBrain.BrainUpdateMethods.FixedUpdate
                                                   : CinemachineBrain.BrainUpdateMethods.LateUpdate;
            int pushes = 0, cuts = 0, firstCutOnMove = -1;
            bool synchronized = true;
            void OnActivate(ICinemachineCamera.ActivationEventParams evt)
            {
                if (!ReferenceEquals(evt.Origin, brain) || !evt.IsCut)
                    return;
                if (++cuts == 1)
                    firstCutOnMove = target.Moves;
            }
            void OnPush(CinemachineBrain source)
            {
                if (source != brain)
                    return;
                ++pushes;
                synchronized &= Time.inFixedTimeStep == target.Fixed && pushes == target.Moves;
                if (brain.ActiveVirtualCamera != null)
                    synchronized &= camera.transform.position == target.transform.position;
            }

            CinemachineCore.CameraActivatedEvent.AddListener(OnActivate);
            CinemachineCore.CameraUpdatedEvent.AddListener(OnPush);
            try
            {
                for (int i = 0; i < 120 && pushes < 3; ++i)
                    yield return null;

                // A fixed step may run before a newly enabled shot enters the queue.
                // Neither clock may cut during Start, before its target has moved.
                Assert.Greater(firstCutOnMove, 0);
                if (!target.Fixed)
                    Assert.AreEqual(1, firstCutOnMove);
                Assert.AreEqual(1, cuts);
                Assert.GreaterOrEqual(pushes, 3);
                Assert.IsTrue(synchronized, "Expected exactly one output with the current target on each selected clock.");
                int previous = pushes;
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
                brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;
                yield return null;
                Assert.AreEqual(previous, pushes);
                brain.ManualUpdate();
                Assert.AreEqual(previous + 1, pushes);
                Assert.AreEqual(target.transform.position, camera.transform.position);
            }
            finally
            {
                CinemachineCore.CameraActivatedEvent.RemoveListener(OnActivate);
                CinemachineCore.CameraUpdatedEvent.RemoveListener(OnPush);
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(shot.gameObject);
                Object.DestroyImmediate(target.gameObject);
            }
        }
    }
}
