// Clean-room Unbound Input System implementation.
using System;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Layouts;

namespace UnityEngine.InputSystem.Composites
{
    public unsafe partial class TwoModifiersComposite : InputBindingComposite
    {
        [InputControl(layout = "Button")] public int modifier1;
        [InputControl(layout = "Button")] public int modifier2;
        [InputControl] public int binding;

        [Obsolete("Use ModifiersOrder.Unordered with 'modifiersOrder' instead")]
        public bool overrideModifiersNeedToBePressedFirst;

        public ModifiersOrder modifiersOrder = ModifiersOrder.Default;

        private Type m_ValueType = typeof(float);
        private int m_ValueSizeInBytes = sizeof(float);

        public override Type valueType => m_ValueType;
        public override int valueSizeInBytes => m_ValueSizeInBytes;

        public TwoModifiersComposite() { }

        protected override void FinishSetup(ref InputBindingCompositeContext context)
        {
            if (modifiersOrder == ModifiersOrder.Default)
            {
                modifiersOrder = (overrideModifiersNeedToBePressedFirst || !InputSystem.settings.shortcutKeysConsumeInput)
                    ? ModifiersOrder.Unordered
                    : ModifiersOrder.Ordered;
            }
            foreach (var part in context.controls)
            {
                if (part.part == binding && part.control != null)
                {
                    m_ValueType = part.control.valueType;
                    m_ValueSizeInBytes = part.control.valueSizeInBytes;
                    break;
                }
            }
        }

        private bool ModifiersArePressed(ref InputBindingCompositeContext context)
        {
            if (!context.ReadValueAsButton(modifier1) || !context.ReadValueAsButton(modifier2))
                return false;
            if (modifiersOrder == ModifiersOrder.Ordered)
            {
                double btnTime = context.GetPressTime(binding);
                if (btnTime > 0 && (context.GetPressTime(modifier1) > btnTime || context.GetPressTime(modifier2) > btnTime))
                    return false;
            }
            return true;
        }

        public override float EvaluateMagnitude(ref InputBindingCompositeContext context)
        {
            return ModifiersArePressed(ref context) ? context.EvaluateMagnitude(binding) : 0f;
        }

        public override void ReadValue(ref InputBindingCompositeContext context, void* buffer, int bufferSize)
        {
            if (ModifiersArePressed(ref context))
                context.ReadValue(binding, buffer, bufferSize);
            else if (buffer != null && bufferSize > 0)
                UnsafeUtility.MemClear(buffer, bufferSize);
        }

        public override object ReadValueAsObject(ref InputBindingCompositeContext context)
        {
            return ModifiersArePressed(ref context) ? context.ReadValueAsObject(binding) : null;
        }

        public enum ModifiersOrder
        {
            Default = 0,
            Ordered = 1,
            Unordered = 2,
        }
    }
}
