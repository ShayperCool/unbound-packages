// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem
{
#if UNITY_EDITOR
    internal partial class InputEditorUserSettings
    {
        [global::System.Serializable]
        internal partial struct SerializedState
        {
            public bool addDevicesNotSupportedByProject;
            public bool autoSaveInputActionAssets;
            public bool simulateTouch;
        }
    }
#endif
}
