// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Controls
{
    public unsafe partial class DeltaControl : Vector2Control
    {
        public AxisControl up { get; set; }
        public AxisControl down { get; set; }
        public AxisControl left { get; set; }
        public AxisControl right { get; set; }

        public DeltaControl()
        {
        }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            if (up == null) up = TryGetChildControl<AxisControl>("up");
            if (down == null) down = TryGetChildControl<AxisControl>("down");
            if (left == null) left = TryGetChildControl<AxisControl>("left");
            if (right == null) right = TryGetChildControl<AxisControl>("right");
        }
    }
}
