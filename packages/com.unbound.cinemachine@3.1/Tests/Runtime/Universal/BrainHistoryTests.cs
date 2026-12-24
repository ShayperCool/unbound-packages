using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Unity.Cinemachine.Tests
{
    public class BrainHistoryTests
    {
        [Test]
        public void CutRequestsHistoryBeforeOutputNotificationAndPanKeepsIt()
        {
            var camera = new GameObject("Output").AddComponent<Camera>();
            var data = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            var brain = camera.gameObject.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
            var events = camera.gameObject.AddComponent<CinemachineBrainEvents>();
            var a = new GameObject("Pan").AddComponent<CinemachineCamera>();
            var b = new GameObject("Reverse").AddComponent<CinemachineCamera>();
            a.Priority = 10;
            b.Priority = 0;
            int cuts = 0;
            bool resetAtPush = false;
            events.CameraCutEvent.AddListener((m, c) => ++cuts);
            events.BrainUpdatedEvent.AddListener(source => resetAtPush = data.resetHistory);
            const float dt = 1f / 60;
            try
            {
                brain.ManualUpdate(1, dt);
                Assert.AreEqual(1, cuts);
                Assert.IsTrue(resetAtPush, "The first shot must invalidate pre-existing history before rendering.");

                // A graphics-free runner won't consume a pending request. Start with
                // fresh camera data to model a rendered frame without clearing URP internals.
                Object.DestroyImmediate(data);
                data = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                for (int i = 1; i <= 60; ++i)
                {
                    a.transform.position = Vector3.right * (i * 1.8f);
                    a.Lens.FarClipPlane = Mathf.Lerp(1500, 500, i / 60f);
                    brain.ManualUpdate(1 + i, dt);
                    Assert.AreEqual(a.transform.position, camera.transform.position);
                    Assert.AreEqual(a.Lens.FarClipPlane, camera.farClipPlane);
                    Assert.IsFalse(resetAtPush, "A pan with a changing clip plane must keep history.");
                    Assert.AreEqual(1, cuts);
                }

                brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Linear, 0.5f);
                b.Priority = 20;
                b.Prioritize();
                brain.ManualUpdate(62, dt);
                Assert.IsTrue(brain.IsBlending);
                Assert.IsFalse(resetAtPush);
                Assert.AreEqual(1, cuts);
                brain.ManualUpdate(63, 1f);
                Assert.IsFalse(resetAtPush);

                brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
                a.Priority = 30;
                a.Prioritize();
                brain.ManualUpdate(64, dt);
                Assert.AreEqual(2, cuts);
                Assert.IsTrue(resetAtPush);
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(a.gameObject);
                Object.DestroyImmediate(b.gameObject);
            }
        }
    }
}
