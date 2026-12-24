// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem.Layouts
{
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true)]
    public sealed unsafe partial class InputControlAttribute : PropertyAttribute
    {
        public string alias { get; set; }
        public string[] aliases { get; set; }
        public int arraySize { get; set; }
        public uint bit { get; set; } = InputStateBlock.InvalidOffset;
        public object defaultState { get; set; }
        public string displayName { get; set; }
        public bool dontReset { get; set; }
        public string format { get; set; }
        public string layout { get; set; }
        public object maxValue { get; set; }
        public object minValue { get; set; }
        public string name { get; set; }
        public bool noisy { get; set; }
        public uint offset { get; set; } = InputStateBlock.InvalidOffset;
        public string parameters { get; set; }
        public string processors { get; set; }
        public string shortDisplayName { get; set; }
        public uint sizeInBits { get; set; }
        public bool synthetic { get; set; }
        public string usage { get; set; }
        public string[] usages { get; set; }
        public string useStateFrom { get; set; }
        public string variants { get; set; }

        public InputControlAttribute() { }
    }
}
