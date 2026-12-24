// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;

namespace UnityEngine.InputSystem
{
    public unsafe partial class InputValue
    {
        internal InputAction.CallbackContext? m_Context;

        public InputValue() { }

        public bool isPressed
        {
            get
            {
                if (!m_Context.HasValue)
                    return false;
                return m_Context.Value.ReadValueAsButton();
            }
        }

        public object Get()
        {
            if (!m_Context.HasValue)
                return null;
            return m_Context.Value.ReadValueAsObject();
        }

        public TValue Get<TValue>() where TValue : struct
        {
            if (!m_Context.HasValue)
                return default;
            return m_Context.Value.ReadValue<TValue>();
        }
    }
}
