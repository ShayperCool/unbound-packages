// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Processors
{
    public unsafe partial class ScaleProcessor : InputProcessor<float>
    {
        public float factor = 1f;

        public ScaleProcessor() { }

        public override float Process(float value, InputControl control) => value * factor;

        public override string ToString() => $"Scale(factor={factor})";
    }
}
