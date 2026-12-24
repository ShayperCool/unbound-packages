// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using UnityEngine.InputSystem.Controls;

namespace UnityEngine.InputSystem
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "Step Counter")]
    public unsafe partial class StepCounter : global::UnityEngine.InputSystem.Sensor
    {
        public static global::UnityEngine.InputSystem.StepCounter current { get; private set; }
        public global::UnityEngine.InputSystem.Controls.IntegerControl stepCounter { get; protected set; }
        public StepCounter() { }
        protected override void FinishSetup()
        {
            base.FinishSetup();
            stepCounter = TryGetChildControl<IntegerControl>("stepCounter");
        }
        public override void MakeCurrent() { base.MakeCurrent(); current = this; }
        protected override void OnRemoved() { base.OnRemoved(); if (current == this) current = InputSystem.GetDevice<StepCounter>(); }
    }
}
