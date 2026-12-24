// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.LowLevel
{
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Explicit, Size = 1040)]
    public unsafe partial struct QueryPairedUserAccountCommand : global::UnityEngine.InputSystem.LowLevel.IInputDeviceCommandInfo
    {
        [global::System.Runtime.InteropServices.FieldOffset(0)]
        public global::UnityEngine.InputSystem.LowLevel.InputDeviceCommand baseCommand;
        [global::System.Runtime.InteropServices.FieldOffset(8)]
        public ulong handle;
        [global::System.Runtime.InteropServices.FieldOffset(16)]
        internal fixed byte nameBuffer[512];
        [global::System.Runtime.InteropServices.FieldOffset(528)]
        internal fixed byte idBuffer[512];

        public static global::UnityEngine.InputSystem.Utilities.FourCC Type => new global::UnityEngine.InputSystem.Utilities.FourCC('P', 'A', 'C', 'C');
        public string id
        {
            get
            {
                fixed (byte* ptr = idBuffer)
                    return ReadFixedUtf16(ptr, 256);
            }
            set
            {
                fixed (byte* ptr = idBuffer)
                    WriteFixedUtf16(ptr, 256, value);
            }
        }
        public string name
        {
            get
            {
                fixed (byte* ptr = nameBuffer)
                    return ReadFixedUtf16(ptr, 256);
            }
            set
            {
                fixed (byte* ptr = nameBuffer)
                    WriteFixedUtf16(ptr, 256, value);
            }
        }
        public global::UnityEngine.InputSystem.Utilities.FourCC typeStatic => Type;
        public static global::UnityEngine.InputSystem.LowLevel.QueryPairedUserAccountCommand Create()
        {
            return new QueryPairedUserAccountCommand { baseCommand = new InputDeviceCommand(Type, 1040) };
        }
        private static string ReadFixedUtf16(byte* ptr, int maxChars)
        {
            char* c = (char*)ptr;
            int len = 0;
            while (len < maxChars && c[len] != '\0') len++;
            return len > 0 ? new string(c, 0, len) : string.Empty;
        }
        private static void WriteFixedUtf16(byte* ptr, int maxChars, string value)
        {
            char* c = (char*)ptr;
            int n = value != null ? global::System.Math.Min(value.Length, maxChars - 1) : 0;
            for (int i = 0; i < n; i++) c[i] = value[i];
            c[n] = '\0';
        }
        [global::System.Flags]
        public enum Result : long
        {
            DevicePairedToUserAccount = 2,
            UserAccountSelectionInProgress = 4,
            UserAccountSelectionComplete = 8,
            UserAccountSelectionCanceled = 16,
        }
    }
}
