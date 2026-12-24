// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem
{
    [InputControlLayout(isGenericTypeOfDevice = true, stateType = typeof(PenState))]
    public unsafe partial class Pen : Pointer
    {
        public static new Pen current { get; internal set; }

        public ButtonControl tip { get; protected set; }
        public ButtonControl eraser { get; protected set; }
        public ButtonControl firstBarrelButton { get; protected set; }
        public ButtonControl secondBarrelButton { get; protected set; }
        public ButtonControl thirdBarrelButton { get; protected set; }
        public ButtonControl fourthBarrelButton { get; protected set; }
        public ButtonControl inRange { get; protected set; }
        public Vector2Control tilt { get; protected set; }
        public AxisControl twist { get; protected set; }

        public ButtonControl this[PenButton button]
        {
            get
            {
                switch (button)
                {
                    case PenButton.Tip: return tip;
                    case PenButton.Eraser: return eraser;
                    case PenButton.BarrelFirst: return firstBarrelButton;
                    case PenButton.BarrelSecond: return secondBarrelButton;
                    case PenButton.BarrelThird: return thirdBarrelButton;
                    case PenButton.BarrelFourth: return fourthBarrelButton;
                    case PenButton.InRange: return inRange;
                    default: throw new InvalidOperationException($"Unknown pen button {button}");
                }
            }
        }

        public Pen() { }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            tip = TryGetChildControl<ButtonControl>("tip");
            eraser = TryGetChildControl<ButtonControl>("eraser");
            firstBarrelButton = TryGetChildControl<ButtonControl>("barrel1");
            secondBarrelButton = TryGetChildControl<ButtonControl>("barrel2");
            thirdBarrelButton = TryGetChildControl<ButtonControl>("barrel3");
            fourthBarrelButton = TryGetChildControl<ButtonControl>("barrel4");
            inRange = TryGetChildControl<ButtonControl>("inRange");
            tilt = TryGetChildControl<Vector2Control>("tilt");
            twist = TryGetChildControl<AxisControl>("twist");
        }

        public override void MakeCurrent()
        {
            base.MakeCurrent();
            current = this;
        }

        protected override void OnRemoved()
        {
            base.OnRemoved();
            if (current == this)
                current = InputSystem.GetDevice<Pen>();
        }
    }
}
