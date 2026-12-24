// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem
{
#if UNITY_EDITOR
    [global::System.Serializable]
    internal partial class InputSystemState
    {
        [global::UnityEngine.SerializeField]
        public global::UnityEngine.InputSystem.RemoteInputPlayerConnection remoteConnection;
        [global::UnityEngine.SerializeField]
        public global::UnityEngine.InputSystem.InputManager.SerializedState managerState;
        [global::UnityEngine.SerializeField]
        public global::UnityEngine.InputSystem.InputRemoting.SerializedState remotingState;
        [global::UnityEngine.SerializeField]
        public global::UnityEngine.InputSystem.InputEditorUserSettings.SerializedState userSettings;
        [global::UnityEngine.SerializeField]
        public string systemObject;
    }
#endif
}
