// Clean-room Unbound Input System implementation.
using UnityEngine;

namespace UnityEngine.InputSystem.Processors
{
    public unsafe partial class EditorWindowSpaceProcessor : InputProcessor<Vector2>
    {
        public EditorWindowSpaceProcessor() { }
        public override Vector2 Process(Vector2 value, InputControl control) => value;
    }

    internal sealed class CompensateDirectionProcessor : InputProcessor<Vector3>
    {
        public override Vector3 Process(Vector3 value, InputControl control)
        {
            if (InputSystem.settings == null || !InputSystem.settings.compensateForScreenOrientation)
                return value;

            switch (Screen.orientation)
            {
                case ScreenOrientation.PortraitUpsideDown:
                    return new Vector3(-value.x, -value.y, value.z);
                case ScreenOrientation.LandscapeLeft:
                    return new Vector3(-value.y, value.x, value.z);
                case ScreenOrientation.LandscapeRight:
                    return new Vector3(value.y, -value.x, value.z);
                default:
                    return value;
            }
        }
    }

    internal sealed class CompensateRotationProcessor : InputProcessor<Quaternion>
    {
        private static readonly Quaternion kRot180 = Quaternion.Euler(0f, 0f, 180f);
        private static readonly Quaternion kRot90 = Quaternion.Euler(0f, 0f, 90f);
        private static readonly Quaternion kRotNeg90 = Quaternion.Euler(0f, 0f, -90f);

        public override Quaternion Process(Quaternion value, InputControl control)
        {
            if (InputSystem.settings == null || !InputSystem.settings.compensateForScreenOrientation)
                return value;

            switch (Screen.orientation)
            {
                case ScreenOrientation.PortraitUpsideDown:
                    return value * kRot180;
                case ScreenOrientation.LandscapeLeft:
                    return value * kRot90;
                case ScreenOrientation.LandscapeRight:
                    return value * kRotNeg90;
                default:
                    return value;
            }
        }
    }
}
