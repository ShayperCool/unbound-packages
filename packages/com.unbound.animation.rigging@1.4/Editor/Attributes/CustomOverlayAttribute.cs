using System;

namespace UnityEditor.Animations.Rigging
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    internal sealed class CustomOverlayAttribute : Attribute
    {
        public string name { get; }

        public CustomOverlayAttribute(string name)
        {
            this.name = name;
        }
    }
}
