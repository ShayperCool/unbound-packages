using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Unity.Cinemachine.Tests
{
    public class InputAxisControllerRegressionTests
    {
        [UnityTest]
        public IEnumerator DeltaTimeScaleProcessorIsRegisteredAndScalesByUnscaledDeltaTime()
        {
            yield return null;

            var processorType = InputSystem.TryGetProcessor("DeltaTimeScale");
            Assert.AreEqual(typeof(DeltaTimeScaleProcessor), processorType,
                "DeltaTimeScaleProcessor must register itself under 'DeltaTimeScale'.");

            var processor = new DeltaTimeScaleProcessor();
            Assert.AreEqual(InputProcessor.CachingPolicy.EvaluateOnEveryRead, processor.cachingPolicy,
                "DeltaTimeScaleProcessor depends on Time.unscaledDeltaTime and must evaluate on every read.");

            float dt = Time.unscaledDeltaTime;
            Assert.Greater(dt, 0.0001f, "PlayMode frame step must produce positive Time.unscaledDeltaTime.");
            var raw = new Vector2(15f, -6f);
            Vector2 scaled = processor.Process(raw, null);
            Assert.AreEqual(raw.x / dt, scaled.x, 1e-2f);
            Assert.AreEqual(raw.y / dt, scaled.y, 1e-2f);
        }

        [UnityTest]
        public IEnumerator DefaultInputActionsChainAppliesDeltaTimeScaleAndScaleVector2EndToEnd()
        {
            yield return null;

            string json = LoadPackagedDefaultInputActionsJson();
            var mouse = InputSystem.AddDevice<Mouse>();
            var gamepad = InputSystem.AddDevice<Gamepad>();
            var asset = InputActionAsset.FromJson(json);
            try
            {
                var look = asset.FindAction("6b444451-8a00-4d00-a97e-f47457f736a8");
                var orbit = asset.FindAction("a3333333-3333-4333-8333-333333333333");
                var zoom = asset.FindAction("a4444444-4444-4444-8444-444444444444");
                Assert.IsNotNull(look);
                Assert.IsNotNull(orbit);
                Assert.IsNotNull(zoom);
                Assert.AreEqual("Look", look.name);
                Assert.AreEqual("Orbit", orbit.name);
                Assert.AreEqual("Zoom", zoom.name);

                look.Enable();
                orbit.Enable();
                InputState.Change(mouse.delta, new Vector2(15f, -10f));
                float dt = Time.unscaledDeltaTime;
                Assert.Greater(dt, 0.0001f, "PlayMode frame step must produce positive Time.unscaledDeltaTime.");
                Vector2 lookVal = look.ReadValue<Vector2>();
                Assert.AreEqual((15f / dt) * 0.1f, lookVal.x, 1e-1f,
                    "Chained 'DeltaTimeScale,ScaleVector2(x=0.1,y=0.1)' on Look must apply both processors.");
                Assert.AreEqual((-10f / dt) * 0.1f, lookVal.y, 1e-1f);

                Vector2 orbitVal = orbit.ReadValue<Vector2>();
                Assert.AreEqual((15f / dt) * 0.1f, orbitVal.x, 1e-1f,
                    "Chained 'DeltaTimeScale,ScaleVector2(x=0.1,y=0.1)' on Orbit must apply both processors.");
                Assert.AreEqual((-10f / dt) * 0.1f, orbitVal.y, 1e-1f);

                InputState.Change(mouse.delta, Vector2.zero);
                InputState.Change(gamepad.rightStick, new Vector2(0.5f, -0.25f));
                Vector2 stickRaw = gamepad.rightStick.ReadValue();
                Assert.Greater(stickRaw.x, 0.4f);
                Vector2 stickVal = look.ReadValue<Vector2>();
                Assert.AreEqual(stickRaw.x * 100f, stickVal.x, 1e-1f,
                    "Gamepad rightStick binding on Look must apply ScaleVector2(x=100,y=100).");
                Assert.AreEqual(stickRaw.y * 100f, stickVal.y, 1e-1f);
            }
            finally
            {
                Object.DestroyImmediate(asset);
                InputSystem.RemoveDevice(gamepad);
                InputSystem.RemoveDevice(mouse);
            }
        }

        private static string LoadPackagedDefaultInputActionsJson()
        {
            string[] candidates =
            {
                Path.Combine("Packages", "com.unbound.cinemachine", "Runtime", "Input", "CinemachineDefaultInputActions.inputactions"),
                Path.Combine("Packages", "com.unity.cinemachine", "Runtime", "Input", "CinemachineDefaultInputActions.inputactions"),
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                    return File.ReadAllText(candidates[i]);
            }
            Assert.Fail("Could not locate CinemachineDefaultInputActions.inputactions in Packages.");
            return null;
        }
    }
}
