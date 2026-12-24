// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using UnityEngine.InputSystem.Controls;

namespace UnityEngine.InputSystem
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "Humidity")]
    public unsafe partial class HumiditySensor : global::UnityEngine.InputSystem.Sensor
    {
        public static global::UnityEngine.InputSystem.HumiditySensor current { get; private set; }
        public global::UnityEngine.InputSystem.Controls.AxisControl relativeHumidity { get; protected set; }
        public HumiditySensor() { }
        protected override void FinishSetup()
        {
            base.FinishSetup();
            relativeHumidity = TryGetChildControl<AxisControl>("relativeHumidity");
        }
        public override void MakeCurrent() { base.MakeCurrent(); current = this; }
        protected override void OnRemoved() { base.OnRemoved(); if (current == this) current = InputSystem.GetDevice<HumiditySensor>(); }
    }
}
