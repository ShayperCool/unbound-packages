// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem.Controls
{
    public unsafe partial class KeyControl : ButtonControl
    {
        private int m_ScanCode;

        public Key keyCode { get; set; }
        public int scanCode
        {
            get
            {
                RefreshConfigurationIfNeeded();
                return m_ScanCode;
            }
        }

        public KeyControl()
        {
            m_StateBlock.format = InputStateBlock.FormatBit;
            m_StateBlock.sizeInBits = 1;
        }

        protected override void RefreshConfiguration()
        {
            if (device != null && device.added)
            {
                var cmd = QueryKeyNameCommand.Create(keyCode);
                if (device.ExecuteCommand(ref cmd) >= 0)
                {
                    m_ScanCode = cmd.scanOrKeyCode;
                    var kn = cmd.ReadKeyName();
                    if (!string.IsNullOrEmpty(kn))
                        displayName = kn;
                }
            }
        }
    }
}
