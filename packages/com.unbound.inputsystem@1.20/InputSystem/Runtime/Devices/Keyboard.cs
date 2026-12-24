// Clean-room Unbound Input System implementation.
using System;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    [InputControlLayout(isGenericTypeOfDevice = true, stateType = typeof(KeyboardState))]
    public unsafe partial class Keyboard : InputDevice, ITextInputReceiver, IEventPreProcessor
    {
        public const int KeyCount = 110;

        public static Keyboard current { get; private set; }

        internal KeyControl[] m_KeysByCode = Array.Empty<KeyControl>();
        private Action<char> m_TextInputListeners;
        private Action<IMECompositionString> m_ImeCompositionListeners;
        private string m_KeyboardLayoutName;

        public event Action<char> onTextInput
        {
            add => m_TextInputListeners += value;
            remove => m_TextInputListeners -= value;
        }

        public event Action<IMECompositionString> onIMECompositionChange
        {
            add => m_ImeCompositionListeners += value;
            remove => m_ImeCompositionListeners -= value;
        }

        public string keyboardLayout
        {
            get
            {
                RefreshConfigurationIfNeeded();
                return m_KeyboardLayoutName;
            }
            protected set => m_KeyboardLayoutName = value;
        }

        public AnyKeyControl anyKey { get; protected set; }
        public ButtonControl shiftKey { get; protected set; }
        public ButtonControl ctrlKey { get; protected set; }
        public ButtonControl altKey { get; protected set; }
        public ButtonControl imeSelected { get; protected set; }

        protected KeyControl[] keys
        {
            get => m_KeysByCode;
            set => m_KeysByCode = value ?? Array.Empty<KeyControl>();
        }

        public ReadOnlyArray<KeyControl> allKeys => new ReadOnlyArray<KeyControl>(m_KeysByCode, 1, Math.Min(KeyCount, Math.Max(0, m_KeysByCode.Length - 1)));

        public KeyControl this[Key key]
        {
            get
            {
                int k = (int)key;
                if (k <= 0 || k >= m_KeysByCode.Length)
                    throw new ArgumentOutOfRangeException(nameof(key));
                return m_KeysByCode[k];
            }
        }

        private KeyControl KeyAt(Key k) => (int)k < m_KeysByCode.Length ? m_KeysByCode[(int)k] : null;

        public KeyControl spaceKey => KeyAt(Key.Space);
        public KeyControl enterKey => KeyAt(Key.Enter);
        public KeyControl tabKey => KeyAt(Key.Tab);
        public KeyControl backquoteKey => KeyAt(Key.Backquote);
        public KeyControl quoteKey => KeyAt(Key.Quote);
        public KeyControl semicolonKey => KeyAt(Key.Semicolon);
        public KeyControl commaKey => KeyAt(Key.Comma);
        public KeyControl periodKey => KeyAt(Key.Period);
        public KeyControl slashKey => KeyAt(Key.Slash);
        public KeyControl backslashKey => KeyAt(Key.Backslash);
        public KeyControl leftBracketKey => KeyAt(Key.LeftBracket);
        public KeyControl rightBracketKey => KeyAt(Key.RightBracket);
        public KeyControl minusKey => KeyAt(Key.Minus);
        public KeyControl equalsKey => KeyAt(Key.Equals);
        public KeyControl aKey => KeyAt(Key.A);
        public KeyControl bKey => KeyAt(Key.B);
        public KeyControl cKey => KeyAt(Key.C);
        public KeyControl dKey => KeyAt(Key.D);
        public KeyControl eKey => KeyAt(Key.E);
        public KeyControl fKey => KeyAt(Key.F);
        public KeyControl gKey => KeyAt(Key.G);
        public KeyControl hKey => KeyAt(Key.H);
        public KeyControl iKey => KeyAt(Key.I);
        public KeyControl jKey => KeyAt(Key.J);
        public KeyControl kKey => KeyAt(Key.K);
        public KeyControl lKey => KeyAt(Key.L);
        public KeyControl mKey => KeyAt(Key.M);
        public KeyControl nKey => KeyAt(Key.N);
        public KeyControl oKey => KeyAt(Key.O);
        public KeyControl pKey => KeyAt(Key.P);
        public KeyControl qKey => KeyAt(Key.Q);
        public KeyControl rKey => KeyAt(Key.R);
        public KeyControl sKey => KeyAt(Key.S);
        public KeyControl tKey => KeyAt(Key.T);
        public KeyControl uKey => KeyAt(Key.U);
        public KeyControl vKey => KeyAt(Key.V);
        public KeyControl wKey => KeyAt(Key.W);
        public KeyControl xKey => KeyAt(Key.X);
        public KeyControl yKey => KeyAt(Key.Y);
        public KeyControl zKey => KeyAt(Key.Z);
        public KeyControl digit1Key => KeyAt(Key.Digit1);
        public KeyControl digit2Key => KeyAt(Key.Digit2);
        public KeyControl digit3Key => KeyAt(Key.Digit3);
        public KeyControl digit4Key => KeyAt(Key.Digit4);
        public KeyControl digit5Key => KeyAt(Key.Digit5);
        public KeyControl digit6Key => KeyAt(Key.Digit6);
        public KeyControl digit7Key => KeyAt(Key.Digit7);
        public KeyControl digit8Key => KeyAt(Key.Digit8);
        public KeyControl digit9Key => KeyAt(Key.Digit9);
        public KeyControl digit0Key => KeyAt(Key.Digit0);
        public KeyControl leftShiftKey => KeyAt(Key.LeftShift);
        public KeyControl rightShiftKey => KeyAt(Key.RightShift);
        public KeyControl leftAltKey => KeyAt(Key.LeftAlt);
        public KeyControl rightAltKey => KeyAt(Key.RightAlt);
        public KeyControl leftCtrlKey => KeyAt(Key.LeftCtrl);
        public KeyControl rightCtrlKey => KeyAt(Key.RightCtrl);
        public KeyControl leftMetaKey => KeyAt(Key.LeftMeta);
        public KeyControl rightMetaKey => KeyAt(Key.RightMeta);
        public KeyControl leftWindowsKey => leftMetaKey;
        public KeyControl rightWindowsKey => rightMetaKey;
        public KeyControl leftAppleKey => leftMetaKey;
        public KeyControl rightAppleKey => rightMetaKey;
        public KeyControl leftCommandKey => leftMetaKey;
        public KeyControl rightCommandKey => rightMetaKey;
        public KeyControl contextMenuKey => KeyAt(Key.ContextMenu);
        public KeyControl escapeKey => KeyAt(Key.Escape);
        public KeyControl leftArrowKey => KeyAt(Key.LeftArrow);
        public KeyControl rightArrowKey => KeyAt(Key.RightArrow);
        public KeyControl upArrowKey => KeyAt(Key.UpArrow);
        public KeyControl downArrowKey => KeyAt(Key.DownArrow);
        public KeyControl backspaceKey => KeyAt(Key.Backspace);
        public KeyControl pageDownKey => KeyAt(Key.PageDown);
        public KeyControl pageUpKey => KeyAt(Key.PageUp);
        public KeyControl homeKey => KeyAt(Key.Home);
        public KeyControl endKey => KeyAt(Key.End);
        public KeyControl insertKey => KeyAt(Key.Insert);
        public KeyControl deleteKey => KeyAt(Key.Delete);
        public KeyControl capsLockKey => KeyAt(Key.CapsLock);
        public KeyControl numLockKey => KeyAt(Key.NumLock);
        public KeyControl printScreenKey => KeyAt(Key.PrintScreen);
        public KeyControl scrollLockKey => KeyAt(Key.ScrollLock);
        public KeyControl pauseKey => KeyAt(Key.Pause);
        public KeyControl numpadEnterKey => KeyAt(Key.NumpadEnter);
        public KeyControl numpadDivideKey => KeyAt(Key.NumpadDivide);
        public KeyControl numpadMultiplyKey => KeyAt(Key.NumpadMultiply);
        public KeyControl numpadPlusKey => KeyAt(Key.NumpadPlus);
        public KeyControl numpadMinusKey => KeyAt(Key.NumpadMinus);
        public KeyControl numpadPeriodKey => KeyAt(Key.NumpadPeriod);
        public KeyControl numpadEqualsKey => KeyAt(Key.NumpadEquals);
        public KeyControl numpad0Key => KeyAt(Key.Numpad0);
        public KeyControl numpad1Key => KeyAt(Key.Numpad1);
        public KeyControl numpad2Key => KeyAt(Key.Numpad2);
        public KeyControl numpad3Key => KeyAt(Key.Numpad3);
        public KeyControl numpad4Key => KeyAt(Key.Numpad4);
        public KeyControl numpad5Key => KeyAt(Key.Numpad5);
        public KeyControl numpad6Key => KeyAt(Key.Numpad6);
        public KeyControl numpad7Key => KeyAt(Key.Numpad7);
        public KeyControl numpad8Key => KeyAt(Key.Numpad8);
        public KeyControl numpad9Key => KeyAt(Key.Numpad9);
        public KeyControl f1Key => KeyAt(Key.F1);
        public KeyControl f2Key => KeyAt(Key.F2);
        public KeyControl f3Key => KeyAt(Key.F3);
        public KeyControl f4Key => KeyAt(Key.F4);
        public KeyControl f5Key => KeyAt(Key.F5);
        public KeyControl f6Key => KeyAt(Key.F6);
        public KeyControl f7Key => KeyAt(Key.F7);
        public KeyControl f8Key => KeyAt(Key.F8);
        public KeyControl f9Key => KeyAt(Key.F9);
        public KeyControl f10Key => KeyAt(Key.F10);
        public KeyControl f11Key => KeyAt(Key.F11);
        public KeyControl f12Key => KeyAt(Key.F12);
        public KeyControl f13Key => KeyAt(Key.F13);
        public KeyControl f14Key => KeyAt(Key.F14);
        public KeyControl f15Key => KeyAt(Key.F15);
        public KeyControl f16Key => KeyAt(Key.F16);
        public KeyControl f17Key => KeyAt(Key.F17);
        public KeyControl f18Key => KeyAt(Key.F18);
        public KeyControl f19Key => KeyAt(Key.F19);
        public KeyControl f20Key => KeyAt(Key.F20);
        public KeyControl f21Key => KeyAt(Key.F21);
        public KeyControl f22Key => KeyAt(Key.F22);
        public KeyControl f23Key => KeyAt(Key.F23);
        public KeyControl f24Key => KeyAt(Key.F24);
        public KeyControl oem1Key => KeyAt(Key.OEM1);
        public KeyControl oem2Key => KeyAt(Key.OEM2);
        public KeyControl oem3Key => KeyAt(Key.OEM3);
        public KeyControl oem4Key => KeyAt(Key.OEM4);
        public KeyControl oem5Key => KeyAt(Key.OEM5);
        public KeyControl mediaPlayPause => KeyAt(Key.MediaPlayPause);
        public KeyControl mediaRewind => KeyAt(Key.MediaRewind);
        public KeyControl mediaForward => KeyAt(Key.MediaForward);

        public Keyboard() { }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            anyKey = TryGetChildControl<AnyKeyControl>("anyKey");
            shiftKey = TryGetChildControl<ButtonControl>("shift");
            ctrlKey = TryGetChildControl<ButtonControl>("ctrl");
            altKey = TryGetChildControl<ButtonControl>("alt");
            imeSelected = KeyAt(Key.IMESelected);
        }

        public override void MakeCurrent()
        {
            base.MakeCurrent();
            current = this;
        }

        protected override void OnRemoved()
        {
            base.OnRemoved();
            if (current == this)
                current = InputSystem.GetDevice<Keyboard>();
        }

        protected override void RefreshConfiguration()
        {
            var cmd = QueryKeyboardLayoutCommand.Create();
            if (ExecuteCommand(ref cmd) >= 0)
                m_KeyboardLayoutName = cmd.ReadLayoutName();
        }

        public KeyControl FindKeyOnCurrentKeyboardLayout(string displayName)
        {
            if (string.IsNullOrEmpty(displayName)) return null;
            for (int i = 1; i < m_KeysByCode.Length; i++)
            {
                var k = m_KeysByCode[i];
                if (k != null && (string.Equals(k.displayName, displayName, StringComparison.OrdinalIgnoreCase) || string.Equals(k.name, displayName, StringComparison.OrdinalIgnoreCase)))
                    return k;
            }
            return null;
        }

        public void SetIMEEnabled(bool enabled)
        {
            var cmd = EnableIMECompositionCommand.Create(enabled);
            ExecuteCommand(ref cmd);
        }

        public void SetIMECursorPosition(Vector2 position)
        {
            var cmd = SetIMECursorPositionCommand.Create(position);
            ExecuteCommand(ref cmd);
        }

        public void OnTextInput(char character)
        {
            m_TextInputListeners?.Invoke(character);
        }

        public void OnIMECompositionChanged(IMECompositionString compositionString)
        {
            m_ImeCompositionListeners?.Invoke(compositionString);
        }

        bool UnityEngine.InputSystem.LowLevel.IEventPreProcessor.PreProcessEvent(InputEventPtr currentEventPtr) => true;
    }
}
