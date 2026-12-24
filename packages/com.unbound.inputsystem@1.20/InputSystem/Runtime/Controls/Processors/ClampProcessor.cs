// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Processors
{
    public unsafe partial class ClampProcessor : InputProcessor<float>
    {
        public float min;
        public float max;

        public ClampProcessor() { }

        public override float Process(float value, InputControl control) => Mathf.Clamp(value, min, max);

        public override string ToString() => $"Clamp(min={min},max={max})";
    }
}
