using System;
using UnityEngine;
#if CINEMACHINE_UNITY_INPUTSYSTEM
using UnityEngine.InputSystem;
#endif

namespace Unity.Cinemachine
{
    [ExecuteAlways]
    public partial class CinemachineInputAxisController : InputAxisControllerBase<CinemachineInputAxisController.Reader>
    {
        public int PlayerIndex = -1;
        public bool AutoEnableInputs = true;

#if CINEMACHINE_UNITY_INPUTSYSTEM
        [NonSerialized]
        public Reader.ControlValueReader ReadControlValueOverride;
#endif

        [Serializable]
        public sealed partial class Reader : IInputAxisReader
        {
#if CINEMACHINE_UNITY_INPUTSYSTEM
            public InputActionReference InputAction;

            public delegate float ControlValueReader(
                InputAction action,
                IInputAxisOwner.AxisDescriptor.Hints hint,
                UnityEngine.Object context,
                ControlValueReader defaultReader);
#endif
            public float Gain = 1f;
            public bool CancelDeltaTime = false;

            public Reader() { }

            public float GetValue(UnityEngine.Object context, IInputAxisOwner.AxisDescriptor.Hints hint)
            {
                float val = 0f;
                var ctrl = context as CinemachineInputAxisController;
#if CINEMACHINE_UNITY_INPUTSYSTEM
                if (InputAction != null && InputAction.action != null)
                {
                    var act = InputAction.action;
                    if (ctrl != null && ctrl.AutoEnableInputs && !act.enabled)
                        act.Enable();

                    if (ctrl != null && ctrl.ReadControlValueOverride != null)
                        val = ctrl.ReadControlValueOverride(act, hint, context, DefaultReadValue);
                    else
                        val = DefaultReadValue(act, hint, context, null);
                }
#else
                string axisName = (hint & IInputAxisOwner.AxisDescriptor.Hints.Y) != 0 ? "Mouse Y" : "Mouse X";
                val = CinemachineCore.GetInputAxis != null ? CinemachineCore.GetInputAxis(axisName) : 0f;
#endif
                if (CancelDeltaTime)
                {
                    float dt = (ctrl != null && ctrl.IgnoreTimeScale) ? Time.unscaledDeltaTime : Time.deltaTime;
                    if (dt > 0.0001f)
                        val /= dt;
                }
                return val * Gain;
            }

#if CINEMACHINE_UNITY_INPUTSYSTEM
            private static float DefaultReadValue(
                InputAction action,
                IInputAxisOwner.AxisDescriptor.Hints hint,
                UnityEngine.Object context,
                ControlValueReader defaultReader)
            {
                if (action == null || !action.enabled)
                    return 0f;

                var activeCtrl = action.activeControl;
                Type valType = activeCtrl != null ? activeCtrl.valueType : null;
                if (valType == typeof(Vector2))
                {
                    Vector2 v2 = action.ReadValue<Vector2>();
                    return (hint & IInputAxisOwner.AxisDescriptor.Hints.Y) != 0 ? v2.y : v2.x;
                }
                if (valType == typeof(float))
                {
                    return action.ReadValue<float>();
                }
                if (valType == typeof(double))
                {
                    return (float)action.ReadValue<double>();
                }

                string expected = action.expectedControlType;
                if (expected == "Vector2" || expected == "Stick" || expected == "Dpad" || expected == "Delta")
                {
                    Vector2 v2 = action.ReadValue<Vector2>();
                    return (hint & IInputAxisOwner.AxisDescriptor.Hints.Y) != 0 ? v2.y : v2.x;
                }
                if (expected == "Axis" || expected == "Analog" || expected == "Button" || string.IsNullOrEmpty(expected))
                {
                    return action.ReadValue<float>();
                }
                return 0f;
            }
#endif
        }

        public CinemachineInputAxisController() { }

        protected override void Reset()
        {
            PlayerIndex = -1;
            AutoEnableInputs = true;
            base.Reset();
        }

        protected override void InitializeControllerDefaultsForAxis(
            in IInputAxisOwner.AxisDescriptor axis, Controller controller)
        {
            if (controller != null && controller.Input != null)
                controller.Input.Gain = (axis.Hint & IInputAxisOwner.AxisDescriptor.Hints.Y) != 0 ? -1f : 1f;
        }

        private void Update()
        {
            if (Application.isPlaying)
                UpdateControllers();
        }
    }
}
