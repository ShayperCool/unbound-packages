// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using UnityEngine.InputSystem.Controls;

namespace UnityEngine.InputSystem
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "Ambient Temperature")]
    public unsafe partial class AmbientTemperatureSensor : global::UnityEngine.InputSystem.Sensor
    {
        public global::UnityEngine.InputSystem.Controls.AxisControl ambientTemperature { get; protected set; }
        public static global::UnityEngine.InputSystem.AmbientTemperatureSensor current { get; private set; }
        public AmbientTemperatureSensor() { }
        protected override void FinishSetup()
        {
            base.FinishSetup();
            ambientTemperature = TryGetChildControl<AxisControl>("ambientTemperature");
        }
        public override void MakeCurrent() { base.MakeCurrent(); current = this; }
        protected override void OnRemoved() { base.OnRemoved(); if (current == this) current = InputSystem.GetDevice<AmbientTemperatureSensor>(); }
    }
}
