// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Utilities
{
    [global::System.AttributeUsage((global::System.AttributeTargets)4, Inherited = true)]
    public unsafe partial class DisplayStringFormatAttribute : global::System.Attribute
    {
        public string formatString { get; set; }
        public DisplayStringFormatAttribute(string formatString)
        {
            this.formatString = formatString;
        }
    }
}
