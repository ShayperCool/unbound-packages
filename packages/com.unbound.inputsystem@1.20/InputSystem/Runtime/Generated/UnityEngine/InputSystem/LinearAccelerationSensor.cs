// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem
{
    [InputControlLayout(stateType = typeof(LinearAccelerationState))]
    public unsafe partial class LinearAccelerationSensor : Sensor
    {
        public static LinearAccelerationSensor current { get; private set; }
        public Vector3Control acceleration { get; protected set; }

        public LinearAccelerationSensor() { }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            acceleration = TryGetChildControl<Vector3Control>("acceleration");
        }

        public override void MakeCurrent() { base.MakeCurrent(); current = this; }
        protected override void OnRemoved() { base.OnRemoved(); if (current == this) current = InputSystem.GetDevice<LinearAccelerationSensor>(); }
    }
}
