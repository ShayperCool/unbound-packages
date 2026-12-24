// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem
{
    public sealed unsafe partial class InputRemoting : global::System.IObservable<global::UnityEngine.InputSystem.InputRemoting.Message>, global::System.IObserver<global::UnityEngine.InputSystem.InputRemoting.Message>
    {
        public bool sending { get => default; }
        public void RemoveRemoteDevices(int participantId) {  }
        public void StartSending() {  }
        public void StopSending() {  }
        public global::System.IDisposable Subscribe(global::System.IObserver<global::UnityEngine.InputSystem.InputRemoting.Message> observer) { return default; }
        void System.IObserver<UnityEngine.InputSystem.InputRemoting.Message>.OnCompleted() {  }
        void System.IObserver<UnityEngine.InputSystem.InputRemoting.Message>.OnError(global::System.Exception error) {  }
        void System.IObserver<UnityEngine.InputSystem.InputRemoting.Message>.OnNext(global::UnityEngine.InputSystem.InputRemoting.Message msg) {  }
        internal partial class ChangeUsageMsg
        {
            [global::System.Serializable]
            internal partial struct Data
            {
                public int deviceId;
                public string[] usages;
            }
        }
        public unsafe partial struct Message
        {
            public byte[] data;
            public int participantId;
            public global::UnityEngine.InputSystem.InputRemoting.MessageType type;
        }
        public enum MessageType
        {
            Connect = 0,
            Disconnect = 1,
            NewLayout = 2,
            NewDevice = 3,
            NewEvents = 4,
            RemoveDevice = 5,
            RemoveLayout = 6,
            ChangeUsages = 7,
            StartSending = 8,
            StopSending = 9,
        }
        internal partial class NewDeviceMsg
        {
            [global::System.Serializable]
            internal partial struct Data
            {
                public string name;
                public string layout;
                public int deviceId;
                public string[] usages;
                public global::UnityEngine.InputSystem.Layouts.InputDeviceDescription description;
            }
        }
        internal partial class NewLayoutMsg
        {
            [global::System.Serializable]
            internal partial struct Data
            {
                public string name;
                public string layoutJson;
                public bool isOverride;
            }
        }
        [global::System.Serializable]
        internal partial struct RemoteInputDevice
        {
            public int remoteId;
            public int localId;
            public global::UnityEngine.InputSystem.Layouts.InputDeviceDescription description;
        }
        [global::System.Serializable]
        internal partial class RemoteSender
        {
            public int senderId;
            public global::UnityEngine.InputSystem.InputRemoting.RemoteInputDevice[] devices;
        }
        [global::System.Serializable]
        internal partial struct SerializedState
        {
            public int senderId;
            public global::UnityEngine.InputSystem.InputRemoting.RemoteSender[] senders;
        }
    }
}
