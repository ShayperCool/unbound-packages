#if CINEMACHINE_UNITY_INPUTSYSTEM
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Unity.Cinemachine
{
    /// <summary>
    /// Input System processor that divides a Vector2 input (such as pointer delta)
    /// by <see cref="Time.unscaledDeltaTime"/> so frame-based deltas become framerate-independent
    /// rates compatible with <see cref="DefaultInputAxisDriver"/>.
    /// </summary>
#if UNITY_EDITOR
    [InitializeOnLoad]
#endif
    public sealed class DeltaTimeScaleProcessor : InputProcessor<Vector2>
    {
        private const float k_MinDeltaTime = 0.0001f;

        static DeltaTimeScaleProcessor()
        {
            Initialize();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            InputSystem.RegisterProcessor<DeltaTimeScaleProcessor>("DeltaTimeScale");
        }

        public override CachingPolicy cachingPolicy => CachingPolicy.EvaluateOnEveryRead;

        public override Vector2 Process(Vector2 value, InputControl control)
        {
            float dt = Time.unscaledDeltaTime;
            return dt > k_MinDeltaTime ? value / dt : Vector2.zero;
        }
    }
}
#endif
