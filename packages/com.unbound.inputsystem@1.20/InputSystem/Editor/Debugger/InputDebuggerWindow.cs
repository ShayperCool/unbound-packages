// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Editor
{
#if UNITY_EDITOR
    internal partial class InputDebuggerWindow : global::UnityEditor.EditorWindow, global::UnityEngine.ISerializationCallbackReceiver
    {
        void global::UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() { }
        void global::UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize() { }
    }
#endif
}
