// Clean-room Unbound Input System implementation.
using System;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Haptics;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    [InputControlLayout(isGenericTypeOfDevice = true, stateType = typeof(GamepadState))]
    public unsafe partial class Gamepad : InputDevice, IDualMotorRumble
    {
        private static Gamepad[] s_Gamepads = Array.Empty<Gamepad>();
        private static int s_GamepadCount;

        public static Gamepad current { get; private set; }
        public static new ReadOnlyArray<Gamepad> all => new ReadOnlyArray<Gamepad>(s_Gamepads, 0, s_GamepadCount);

        public ButtonControl buttonWest { get; protected set; }
        public ButtonControl buttonNorth { get; protected set; }
        public ButtonControl buttonSouth { get; protected set; }
        public ButtonControl buttonEast { get; protected set; }
        public ButtonControl leftStickButton { get; protected set; }
        public ButtonControl rightStickButton { get; protected set; }
        public ButtonControl startButton { get; protected set; }
        public ButtonControl selectButton { get; protected set; }
        public DpadControl dpad { get; protected set; }
        public ButtonControl leftShoulder { get; protected set; }
        public ButtonControl rightShoulder { get; protected set; }
        public StickControl leftStick { get; protected set; }
        public StickControl rightStick { get; protected set; }
        public ButtonControl leftTrigger { get; protected set; }
        public ButtonControl rightTrigger { get; protected set; }

        public ButtonControl aButton => buttonSouth;
        public ButtonControl bButton => buttonEast;
        public ButtonControl xButton => buttonWest;
        public ButtonControl yButton => buttonNorth;
        public ButtonControl triangleButton => buttonNorth;
        public ButtonControl squareButton => buttonWest;
        public ButtonControl circleButton => buttonEast;
        public ButtonControl crossButton => buttonSouth;

        public ButtonControl this[GamepadButton button]
        {
            get
            {
                switch (button)
                {
                    case GamepadButton.North: return buttonNorth;
                    case GamepadButton.South: return buttonSouth;
                    case GamepadButton.East: return buttonEast;
                    case GamepadButton.West: return buttonWest;
                    case GamepadButton.Start: return startButton;
                    case GamepadButton.Select: return selectButton;
                    case GamepadButton.LeftShoulder: return leftShoulder;
                    case GamepadButton.RightShoulder: return rightShoulder;
                    case GamepadButton.LeftTrigger: return leftTrigger;
                    case GamepadButton.RightTrigger: return rightTrigger;
                    case GamepadButton.LeftStick: return leftStickButton;
                    case GamepadButton.RightStick: return rightStickButton;
                    case GamepadButton.DpadUp: return dpad?.up;
                    case GamepadButton.DpadDown: return dpad?.down;
                    case GamepadButton.DpadLeft: return dpad?.left;
                    case GamepadButton.DpadRight: return dpad?.right;
                    default: throw new InvalidOperationException($"Unknown GamepadButton: {button}");
                }
            }
        }

        private float m_LowFreqMotor;
        private float m_HighFreqMotor;

        public Gamepad() { }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            dpad = TryGetChildControl<DpadControl>("dpad");
            buttonNorth = TryGetChildControl<ButtonControl>("buttonNorth");
            buttonEast = TryGetChildControl<ButtonControl>("buttonEast");
            buttonSouth = TryGetChildControl<ButtonControl>("buttonSouth");
            buttonWest = TryGetChildControl<ButtonControl>("buttonWest");
            leftStickButton = TryGetChildControl<ButtonControl>("leftStickPress");
            rightStickButton = TryGetChildControl<ButtonControl>("rightStickPress");
            leftShoulder = TryGetChildControl<ButtonControl>("leftShoulder");
            rightShoulder = TryGetChildControl<ButtonControl>("rightShoulder");
            startButton = TryGetChildControl<ButtonControl>("start");
            selectButton = TryGetChildControl<ButtonControl>("select");
            leftStick = TryGetChildControl<StickControl>("leftStick");
            rightStick = TryGetChildControl<StickControl>("rightStick");
            leftTrigger = TryGetChildControl<ButtonControl>("leftTrigger");
            rightTrigger = TryGetChildControl<ButtonControl>("rightTrigger");
        }

        public override void MakeCurrent()
        {
            base.MakeCurrent();
            current = this;
        }

        protected override void OnAdded()
        {
            base.OnAdded();
            if (s_GamepadCount >= s_Gamepads.Length)
                Array.Resize(ref s_Gamepads, Math.Max(4, s_Gamepads.Length * 2));
            s_Gamepads[s_GamepadCount++] = this;
        }

        protected override void OnRemoved()
        {
            base.OnRemoved();
            for (int i = 0; i < s_GamepadCount; i++)
            {
                if (s_Gamepads[i] == this)
                {
                    for (int j = i; j < s_GamepadCount - 1; j++)
                        s_Gamepads[j] = s_Gamepads[j + 1];
                    s_Gamepads[--s_GamepadCount] = null;
                    break;
                }
            }
            if (current == this)
                current = s_GamepadCount > 0 ? s_Gamepads[s_GamepadCount - 1] : null;
        }

        public virtual void SetMotorSpeeds(float lowFrequency, float highFrequency)
        {
            m_LowFreqMotor = Mathf.Clamp01(lowFrequency);
            m_HighFreqMotor = Mathf.Clamp01(highFrequency);
            var cmd = DualMotorRumbleCommand.Create(m_LowFreqMotor, m_HighFreqMotor);
            ExecuteCommand(ref cmd);
        }

        public virtual void PauseHaptics()
        {
            var cmd = DualMotorRumbleCommand.Create(0f, 0f);
            ExecuteCommand(ref cmd);
        }

        public virtual void ResumeHaptics()
        {
            var cmd = DualMotorRumbleCommand.Create(m_LowFreqMotor, m_HighFreqMotor);
            ExecuteCommand(ref cmd);
        }

        public virtual void ResetHaptics()
        {
            m_LowFreqMotor = 0f;
            m_HighFreqMotor = 0f;
            var cmd = DualMotorRumbleCommand.Create(0f, 0f);
            ExecuteCommand(ref cmd);
        }
    }
}
