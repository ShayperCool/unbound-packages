// Clean-room Unbound Input System implementation.
using System;
using UnityEngine.InputSystem.Layouts;

namespace UnityEngine.InputSystem.Composites
{
    public unsafe partial class ButtonWithOneModifier : InputBindingComposite<float>
    {
        [InputControl(layout = "Button")] public int modifier;
        [InputControl(layout = "Button")] public int button;

        [Obsolete("Use ModifiersOrder.Unordered with 'modifiersOrder' instead")]
        public bool overrideModifiersNeedToBePressedFirst;

        public ModifiersOrder modifiersOrder = ModifiersOrder.Default;

        public ButtonWithOneModifier() { }

        protected override void FinishSetup(ref InputBindingCompositeContext context)
        {
            if (modifiersOrder == ModifiersOrder.Default)
            {
                modifiersOrder = (overrideModifiersNeedToBePressedFirst || !InputSystem.settings.shortcutKeysConsumeInput)
                    ? ModifiersOrder.Unordered
                    : ModifiersOrder.Ordered;
            }
        }

        private bool ModifierIsPressed(ref InputBindingCompositeContext context)
        {
            if (!context.ReadValueAsButton(modifier))
                return false;
            if (modifiersOrder == ModifiersOrder.Ordered)
            {
                double modTime = context.GetPressTime(modifier);
                double btnTime = context.GetPressTime(button);
                if (btnTime > 0 && modTime > btnTime)
                    return false;
            }
            return true;
        }

        public override float ReadValue(ref InputBindingCompositeContext context)
        {
            return ModifierIsPressed(ref context) ? context.ReadValue<float>(button) : 0f;
        }

        public override float EvaluateMagnitude(ref InputBindingCompositeContext context)
        {
            return ReadValue(ref context);
        }

        public enum ModifiersOrder
        {
            Default = 0,
            Ordered = 1,
            Unordered = 2,
        }
    }
}
