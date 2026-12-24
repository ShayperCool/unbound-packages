// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem
{
    public static unsafe partial class InputExtensions
    {
        public static bool IsActive(this global::UnityEngine.InputSystem.TouchPhase phase)
        {
            return phase == TouchPhase.Began || phase == TouchPhase.Moved || phase == TouchPhase.Stationary;
        }

        public static bool IsEndedOrCanceled(this global::UnityEngine.InputSystem.TouchPhase phase)
        {
            return phase == TouchPhase.Ended || phase == TouchPhase.Canceled;
        }

        public static bool IsInProgress(this global::UnityEngine.InputSystem.InputActionPhase phase)
        {
            return phase == InputActionPhase.Started || phase == InputActionPhase.Performed;
        }

        public static bool IsModifierKey(this global::UnityEngine.InputSystem.Key key)
        {
            return key >= Key.LeftShift && key <= Key.RightMeta;
        }

        public static bool IsTextInputKey(this global::UnityEngine.InputSystem.Key key)
        {
            return key == Key.Space
                || (key >= Key.Backquote && key <= Key.Digit0)
                || (key >= Key.NumpadDivide && key <= Key.Numpad9)
                || (key >= Key.OEM1 && key <= Key.OEM5);
        }
    }
}
