// Clean-room Unbound Input System implementation.
using System;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.InputSystem
{
    public abstract unsafe partial class InputBindingComposite
    {
        public abstract Type valueType { get; }
        public abstract int valueSizeInBytes { get; }

        public abstract void ReadValue(ref InputBindingCompositeContext context, void* buffer, int bufferSize);
        public abstract object ReadValueAsObject(ref InputBindingCompositeContext context);

        public virtual float EvaluateMagnitude(ref InputBindingCompositeContext context) => -1f;

        internal void CallFinishSetup(ref InputBindingCompositeContext context) => FinishSetup(ref context);
        protected virtual void FinishSetup(ref InputBindingCompositeContext context) { }

        public static string GetExpectedControlLayoutName(string composite, string part)
        {
            if (string.IsNullOrEmpty(composite) || string.IsNullOrEmpty(part))
                return null;
            var type = InputSystem.EnsureInitialized().TryFindComposite(composite);
            if (type == null)
                return null;
            var field = type.GetField(part, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.IgnoreCase);
            if (field == null)
                return null;
            var attr = (Layouts.InputControlAttribute)Attribute.GetCustomAttribute(field, typeof(Layouts.InputControlAttribute));
            return attr?.layout;
        }
    }
}
