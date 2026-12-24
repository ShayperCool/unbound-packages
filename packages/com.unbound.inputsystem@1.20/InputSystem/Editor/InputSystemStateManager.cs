// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem
{
#if UNITY_EDITOR
    internal partial class InputSystemStateManager : global::UnityEngine.ScriptableObject, global::UnityEngine.ISerializationCallbackReceiver
    {
        [global::UnityEngine.SerializeField]
        public global::UnityEngine.InputSystem.InputSystemState systemState;
        [global::UnityEngine.SerializeField]
        public bool newInputBackendsCheckedAsEnabled;
        [global::UnityEngine.SerializeField]
        public string settings;
        [global::UnityEngine.SerializeField]
        public double exitEditModeTime;
        [global::UnityEngine.SerializeField]
        public double enterPlayModeTime;
        void global::UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() { }
        void global::UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize() { }
    }
#endif
}
