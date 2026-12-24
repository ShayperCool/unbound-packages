// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Processors
{
    public unsafe partial class NormalizeVector3Processor : InputProcessor<Vector3>
    {
        public NormalizeVector3Processor() { }
        public override Vector3 Process(Vector3 value, InputControl control) => value.sqrMagnitude > 0f ? value.normalized : Vector3.zero;
        public override string ToString() => "NormalizeVector3()";
    }
}
