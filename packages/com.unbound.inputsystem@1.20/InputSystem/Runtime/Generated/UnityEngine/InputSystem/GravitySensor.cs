// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem
{
    [InputControlLayout(stateType = typeof(GravityState))]
    public unsafe partial class GravitySensor : Sensor
    {
        public static GravitySensor current { get; private set; }
        public Vector3Control gravity { get; protected set; }

        public GravitySensor() { }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            gravity = TryGetChildControl<Vector3Control>("gravity");
        }

        public override void MakeCurrent() { base.MakeCurrent(); current = this; }
        protected override void OnRemoved() { base.OnRemoved(); if (current == this) current = InputSystem.GetDevice<GravitySensor>(); }
    }
}
