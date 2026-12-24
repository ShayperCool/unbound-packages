// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.LowLevel
{
    internal partial class InputUpdate
    {
        [global::System.Serializable]
        internal partial struct SerializedState
        {
            public global::UnityEngine.InputSystem.LowLevel.InputUpdateType lastUpdateType;
            public global::UnityEngine.InputSystem.LowLevel.InputUpdate.UpdateStepCount playerUpdateStepCount;
            public global::UnityEngine.InputSystem.LowLevel.InputUpdateType lastNonEditorUpdateType;
            public global::UnityEngine.InputSystem.LowLevel.InputUpdate.UpdateStepCount editorUpdateStepCount;
        }
        [global::System.Serializable]
        internal partial struct UpdateStepCount
        {
        }
    }
}
