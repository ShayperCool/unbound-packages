// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using UnityEngine.InputSystem.Controls;

namespace UnityEngine.InputSystem
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "Magnetic Field")]
    public unsafe partial class MagneticFieldSensor : global::UnityEngine.InputSystem.Sensor
    {
        public static global::UnityEngine.InputSystem.MagneticFieldSensor current { get; private set; }
        public global::UnityEngine.InputSystem.Controls.Vector3Control magneticField { get; protected set; }
        public MagneticFieldSensor() { }
        protected override void FinishSetup()
        {
            base.FinishSetup();
            magneticField = TryGetChildControl<Vector3Control>("magneticField");
        }
        public override void MakeCurrent() { base.MakeCurrent(); current = this; }
        protected override void OnRemoved() { base.OnRemoved(); if (current == this) current = InputSystem.GetDevice<MagneticFieldSensor>(); }
    }
}
