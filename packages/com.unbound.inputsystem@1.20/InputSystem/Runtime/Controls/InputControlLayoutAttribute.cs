// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;

namespace UnityEngine.InputSystem.Layouts
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed unsafe partial class InputControlLayoutAttribute : Attribute
    {
        internal bool? updateBeforeRenderInternal;
        internal bool? canRunInBackgroundInternal;

        public bool canRunInBackground
        {
            get => canRunInBackgroundInternal ?? false;
            set => canRunInBackgroundInternal = value;
        }
        public string[] commonUsages { get; set; }
        public string description { get; set; }
        public string displayName { get; set; }
        public bool hideInUI { get; set; }
        public bool isGenericTypeOfDevice { get; set; }
        public bool isNoisy { get; set; }
        public string stateFormat { get; set; }
        public Type stateType { get; set; }
        public bool updateBeforeRender
        {
            get => updateBeforeRenderInternal ?? false;
            set => updateBeforeRenderInternal = value;
        }
        public string variants { get; set; }

        public InputControlLayoutAttribute() { }
    }
}
