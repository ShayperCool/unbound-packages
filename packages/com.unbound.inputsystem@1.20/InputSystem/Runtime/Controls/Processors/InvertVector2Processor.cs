// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Processors
{
    public unsafe partial class InvertVector2Processor : InputProcessor<Vector2>
    {
        public bool invertX = true;
        public bool invertY = true;

        public InvertVector2Processor() { }

        public override Vector2 Process(Vector2 value, InputControl control)
        {
            if (invertX) value.x = -value.x;
            if (invertY) value.y = -value.y;
            return value;
        }

        public override string ToString() => $"InvertVector2(invertX={invertX},invertY={invertY})";
    }
}
