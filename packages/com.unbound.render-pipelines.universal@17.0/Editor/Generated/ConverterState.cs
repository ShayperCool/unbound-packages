// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEditor.Rendering.Universal
{
    [global::System.Serializable]
    internal partial class ConverterState
    {
        public bool isEnabled;
        public bool isActive;
        public bool isLoading;
        public bool isInitialized;
        public global::System.Collections.Generic.List<global::UnityEditor.Rendering.Universal.ConverterItemState> items;
        public int pending;
        public int warnings;
        public int errors;
        public int success;
    }

}
