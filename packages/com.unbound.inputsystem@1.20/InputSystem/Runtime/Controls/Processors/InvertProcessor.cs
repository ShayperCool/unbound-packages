// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Processors
{
    public unsafe partial class InvertProcessor : InputProcessor<float>
    {
        public InvertProcessor() { }
        public override float Process(float value, InputControl control) => -value;
        public override string ToString() => "Invert()";
    }
}
