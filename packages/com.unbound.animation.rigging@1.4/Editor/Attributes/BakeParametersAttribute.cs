using System;

namespace UnityEditor.Animations.Rigging
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class BakeParametersAttribute : Attribute
    {
        public Type constraintType { get; }

        public BakeParametersAttribute(Type constraintType)
        {
            this.constraintType = constraintType;
        }
    }
}
