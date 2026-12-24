// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Processors
{
    public unsafe partial class NormalizeVector2Processor : InputProcessor<Vector2>
    {
        public NormalizeVector2Processor() { }
        public override Vector2 Process(Vector2 value, InputControl control) => value.sqrMagnitude > 0f ? value.normalized : Vector2.zero;
        public override string ToString() => "NormalizeVector2()";
    }
}
