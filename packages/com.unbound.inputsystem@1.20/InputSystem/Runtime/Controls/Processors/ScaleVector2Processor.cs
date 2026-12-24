// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Processors
{
    public unsafe partial class ScaleVector2Processor : InputProcessor<Vector2>
    {
        public float x = 1f;
        public float y = 1f;

        public ScaleVector2Processor() { }

        public override Vector2 Process(Vector2 value, InputControl control) => new Vector2(value.x * x, value.y * y);

        public override string ToString() => $"ScaleVector2(x={x},y={y})";
    }
}
