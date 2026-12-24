using System;

namespace UnityEditor.Animations.Rigging
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class InverseRigConstraintAttribute : Attribute
    {
        public Type baseConstraint { get; }

        public InverseRigConstraintAttribute(Type targetBinderType)
        {
            baseConstraint = targetBinderType;
        }
    }
}
