using System.Collections;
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

            var json = @"{
                ""name"": ""CM Default"",
                ""maps"": [{
                    ""name"": ""Camera"",
                    ""id"": ""a1111111-1111-4111-8111-111111111111"",
                    ""actions"": [
                        { ""name"": ""Look"", ""type"": ""Value"", ""id"": ""6b444451-8a00-4d00-a97e-f47457f736a8"", ""expectedControlType"": ""Vector2"" },
                        { ""name"": ""Zoom"", ""type"": ""Value"", ""id"": ""a4444444-4444-4444-8444-444444444444"", ""expectedControlType"": ""Axis"" }
                    ],
                    ""bindings"": [
                        { ""path"": ""<Pointer>/delta"", ""processors"": ""DeltaTimeScale,ScaleVector2(x=0.1,y=0.1)"", ""action"": ""Look"" }
                    ]
                }]
            }";

            var mouse = InputSystem.AddDevice<Mouse>();
            var asset = InputActionAsset.FromJson(json);
            try
            {
                var look = asset.FindAction("6b444451-8a00-4d00-a97e-f47457f736a8");
                var zoom = asset.FindAction("a4444444-4444-4444-8444-444444444444");
                Assert.IsNotNull(look);
                Assert.IsNotNull(zoom);
                Assert.AreEqual("Look", look.name);
                Assert.AreEqual("Zoom", zoom.name);

                look.Enable();
                InputState.Change(mouse.delta, new Vector2(15f, -10f));
                float dt = Time.unscaledDeltaTime;
                Assert.Greater(dt, 0.0001f, "PlayMode frame step must produce positive Time.unscaledDeltaTime.");
                Vector2 val = look.ReadValue<Vector2>();
                Assert.AreEqual((15f / dt) * 0.1f, val.x, 1e-1f,
                    "Chained 'DeltaTimeScale,ScaleVector2(x=0.1,y=0.1)' must apply both processors.");
                Assert.AreEqual((-10f / dt) * 0.1f, val.y, 1e-1f);
            }
            finally
            {
                Object.DestroyImmediate(asset);
                InputSystem.RemoveDevice(mouse);
            }
        }
    }
}
