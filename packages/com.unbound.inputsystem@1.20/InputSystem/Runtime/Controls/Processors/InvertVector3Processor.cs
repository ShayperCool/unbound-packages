// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Processors
{
    public unsafe partial class InvertVector3Processor : InputProcessor<Vector3>
    {
        public bool invertX = true;
        public bool invertY = true;
        public bool invertZ = true;

        public InvertVector3Processor() { }

        public override Vector3 Process(Vector3 value, InputControl control)
        {
            if (invertX) value.x = -value.x;
            if (invertY) value.y = -value.y;
            if (invertZ) value.z = -value.z;
            return value;
        }

        public override string ToString() => $"InvertVector3(invertX={invertX},invertY={invertY},invertZ={invertZ})";
    }
}
