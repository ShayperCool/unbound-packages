// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
#if UNITY_INPUT_SYSTEM_ENABLE_UI
using UnityEngine.EventSystems;

namespace UnityEngine.InputSystem.UI
{
    public unsafe partial class ExtendedPointerEventData : PointerEventData
    {
        public InputControl control { get; set; }
        public InputDevice device { get; set; }
        public int touchId { get; set; }
        public UIPointerType pointerType { get; set; }
        public int uiToolkitPointerId { get; set; }
        public Vector3 trackedDevicePosition { get; set; }
        public Quaternion trackedDeviceOrientation { get; set; }

        public ExtendedPointerEventData(EventSystem eventSystem) : base(eventSystem) { }

        public override string ToString()
        {
            return $"{base.ToString()}\ndevice: {device}\npointerType: {pointerType}\ntouchId: {touchId}";
        }
    }
}
#endif
