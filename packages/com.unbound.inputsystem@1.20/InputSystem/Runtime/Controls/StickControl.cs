// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Controls
{
    public unsafe partial class StickControl : Vector2Control
    {
        public ButtonControl up { get; set; }
        public ButtonControl down { get; set; }
        public ButtonControl left { get; set; }
        public ButtonControl right { get; set; }

        public StickControl()
        {
        }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            if (up == null) up = TryGetChildControl<ButtonControl>("up");
            if (down == null) down = TryGetChildControl<ButtonControl>("down");
            if (left == null) left = TryGetChildControl<ButtonControl>("left");
            if (right == null) right = TryGetChildControl<ButtonControl>("right");
        }
    }
}
