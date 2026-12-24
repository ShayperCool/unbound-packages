// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem
{
    [InputControlLayout(stateType = typeof(GyroscopeState))]
    public unsafe partial class Gyroscope : Sensor
    {
        public static Gyroscope current { get; private set; }
        public Vector3Control angularVelocity { get; protected set; }

        public Gyroscope() { }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            angularVelocity = TryGetChildControl<Vector3Control>("angularVelocity");
        }

        public override void MakeCurrent() { base.MakeCurrent(); current = this; }
        protected override void OnRemoved() { base.OnRemoved(); if (current == this) current = InputSystem.GetDevice<Gyroscope>(); }
    }
}
