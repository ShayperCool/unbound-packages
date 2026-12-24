// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine
{
    public partial class InputManagerEntry
    {
        public string altBtnNegative;
        public string altBtnPositive;
        public global::UnityEngine.InputManagerEntry.Axis axis;
        public string btnNegative;
        public string btnPositive;
        public float deadZone;
        public string desc;
        public float gravity;
        public bool invert;
        public global::UnityEngine.InputManagerEntry.Joy joystick;
        public global::UnityEngine.InputManagerEntry.Kind kind;
        public string name;
        public float sensitivity;
        public bool snap;
        public InputManagerEntry() {  }
        public enum Axis
        {
            X = 0,
            Y = 1,
            Third = 2,
            Fourth = 3,
            Fifth = 4,
            Sixth = 5,
            Seventh = 6,
            Eigth = 7,
        }
        public enum Joy
        {
            All = 0,
            First = 1,
            Second = 2,
        }
        public enum Kind
        {
            KeyOrButton = 0,
            Mouse = 1,
            Axis = 2,
        }
    }
}
