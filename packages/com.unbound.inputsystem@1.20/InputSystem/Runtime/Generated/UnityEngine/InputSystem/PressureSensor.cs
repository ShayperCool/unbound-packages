// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using UnityEngine.InputSystem.Controls;

namespace UnityEngine.InputSystem
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "Pressure")]
    public unsafe partial class PressureSensor : global::UnityEngine.InputSystem.Sensor
    {
        public global::UnityEngine.InputSystem.Controls.AxisControl atmosphericPressure { get; protected set; }
        public static global::UnityEngine.InputSystem.PressureSensor current { get; private set; }
        public PressureSensor() { }
        protected override void FinishSetup()
        {
            base.FinishSetup();
            atmosphericPressure = TryGetChildControl<AxisControl>("atmosphericPressure");
        }
        public override void MakeCurrent() { base.MakeCurrent(); current = this; }
        protected override void OnRemoved() { base.OnRemoved(); if (current == this) current = InputSystem.GetDevice<PressureSensor>(); }
    }
}
