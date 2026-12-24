// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.HID.Editor
{
#if UNITY_EDITOR
    internal partial class HIDDescriptorWindow : global::UnityEditor.EditorWindow, global::UnityEngine.ISerializationCallbackReceiver
    {
        [global::UnityEngine.SerializeField]
        internal int m_DeviceId;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.InputSystem.Layouts.InputDeviceDescription m_DeviceDescription;
        void global::UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() { }
        void global::UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize() { }
    }
#endif
}
