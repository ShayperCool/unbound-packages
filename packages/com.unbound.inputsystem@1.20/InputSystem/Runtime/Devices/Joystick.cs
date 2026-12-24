// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    [InputControlLayout(isGenericTypeOfDevice = true, stateType = typeof(JoystickState))]
    public unsafe partial class Joystick : InputDevice
    {
        private static Joystick[] s_All = Array.Empty<Joystick>();
        private static int s_AllCount;

        public static Joystick current { get; private set; }
        public static ReadOnlyArray<Joystick> all => new ReadOnlyArray<Joystick>(s_All, 0, s_AllCount);

        public ButtonControl trigger { get; protected set; }
        public StickControl stick { get; protected set; }
        public AxisControl twist { get; protected set; }
        public Vector2Control hatswitch { get; protected set; }

        public Joystick() { }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            trigger = TryGetChildControl<ButtonControl>("trigger");
            stick = TryGetChildControl<StickControl>("stick");
            twist = TryGetChildControl<AxisControl>("twist");
            hatswitch = TryGetChildControl<Vector2Control>("hatswitch");
        }

        public override void MakeCurrent()
        {
            base.MakeCurrent();
            current = this;
        }

        protected override void OnAdded()
        {
            base.OnAdded();
            if (s_AllCount >= s_All.Length)
                Array.Resize(ref s_All, Math.Max(4, s_All.Length * 2));
            s_All[s_AllCount++] = this;
        }

        protected override void OnRemoved()
        {
            base.OnRemoved();
            for (int i = 0; i < s_AllCount; i++)
            {
                if (s_All[i] == this)
                {
                    s_All[i] = s_All[--s_AllCount];
                    s_All[s_AllCount] = null;
                    break;
                }
            }
            if (current == this)
                current = s_AllCount > 0 ? s_All[s_AllCount - 1] : null;
        }
    }
}
