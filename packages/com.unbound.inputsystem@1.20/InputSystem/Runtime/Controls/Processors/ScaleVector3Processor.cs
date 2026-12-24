// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Processors
{
    public unsafe partial class ScaleVector3Processor : InputProcessor<Vector3>
    {
        public float x = 1f;
        public float y = 1f;
        public float z = 1f;

        public ScaleVector3Processor() { }

        public override Vector3 Process(Vector3 value, InputControl control) => new Vector3(value.x * x, value.y * y, value.z * z);

        public override string ToString() => $"ScaleVector3(x={x},y={y},z={z})";
    }
}
