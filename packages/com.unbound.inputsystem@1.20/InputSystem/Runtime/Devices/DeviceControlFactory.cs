// Clean-room Unbound Input System implementation.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Processors;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    internal static unsafe class DeviceControlFactory
    {
        internal static TControl AddChild<TControl>(
            InputControl parent,
            string name,
            string layout,
            FourCC format,
            uint byteOffset,
            uint bitOffset,
            uint sizeInBits,
            string[] aliases = null,
            string[] usages = null,
            string displayName = null,
            bool dontReset = false,
            bool synthetic = false) where TControl : InputControl, new()
        {
            var ctrl = new TControl();
            AttachChild(parent, ctrl, name, layout, format, byteOffset, bitOffset, sizeInBits, aliases, usages, displayName, dontReset, synthetic);
            return ctrl;
        }

        internal static void AttachChild(
            InputControl parent,
            InputControl ctrl,
            string name,
            string layout,
            FourCC format,
            uint byteOffset,
            uint bitOffset,
            uint sizeInBits,
            string[] aliases = null,
            string[] usages = null,
            string displayName = null,
            bool dontReset = false,
            bool synthetic = false)
        {
            ctrl.m_Name = new InternedString(name);
            ctrl.m_Layout = new InternedString(layout);
            ctrl.m_Parent = parent;
            ctrl.m_Device = parent.m_Device ?? (parent as InputDevice);
            ctrl.m_StateBlock.format = format;
            ctrl.m_StateBlock.byteOffset = byteOffset;
            ctrl.m_StateBlock.bitOffset = bitOffset;
            ctrl.m_StateBlock.sizeInBits = sizeInBits;
            ctrl.m_DontReset = dontReset;
            ctrl.m_Synthetic = synthetic;
            if (displayName != null) ctrl.m_DisplayName = displayName;

            if (aliases != null && aliases.Length > 0)
            {
                ctrl.m_Aliases = new InternedString[aliases.Length];
                for (int i = 0; i < aliases.Length; i++)
                    ctrl.m_Aliases[i] = new InternedString(aliases[i]);
            }
            if (usages != null && usages.Length > 0)
            {
                ctrl.m_Usages = new InternedString[usages.Length];
                for (int i = 0; i < usages.Length; i++)
                    ctrl.m_Usages[i] = new InternedString(usages[i]);
            }

            AppendChild(parent, ctrl);
        }

        internal static void AppendChild(InputControl parent, InputControl child)
        {
            var old = parent.m_Children;
            var next = new InputControl[old.Length + 1];
            if (old.Length > 0) Array.Copy(old, next, old.Length);
            next[old.Length] = child;
            parent.m_Children = next;
        }

        internal static Vector2Control AddVector2(InputControl parent, string name, uint byteOffset, string[] aliases = null, string[] usages = null, bool dontReset = false)
        {
            var v2 = AddChild<Vector2Control>(parent, name, "Vector2", InputStateBlock.FormatVector2, byteOffset, 0, 64, aliases, usages, dontReset: dontReset);
            v2.x = AddChild<AxisControl>(v2, "x", "Axis", InputStateBlock.FormatFloat, byteOffset, 0, 32, dontReset: dontReset);
            v2.y = AddChild<AxisControl>(v2, "y", "Axis", InputStateBlock.FormatFloat, byteOffset + 4, 0, 32, dontReset: dontReset);
            return v2;
        }

        internal static DeltaControl AddDelta(InputControl parent, string name, uint byteOffset, string[] aliases = null, string[] usages = null)
        {
            var dc = AddChild<DeltaControl>(parent, name, "Delta", InputStateBlock.FormatVector2, byteOffset, 0, 64, aliases, usages, dontReset: false);
            dc.x = AddChild<AxisControl>(dc, "x", "Axis", InputStateBlock.FormatFloat, byteOffset, 0, 32, dontReset: false);
            dc.y = AddChild<AxisControl>(dc, "y", "Axis", InputStateBlock.FormatFloat, byteOffset + 4, 0, 32, dontReset: false);
            dc.up = AddChild<AxisControl>(dc, "up", "Axis", InputStateBlock.FormatFloat, byteOffset + 4, 0, 32, dontReset: false);
            dc.up.clamp = AxisControl.Clamp.BeforeNormalize; dc.up.clampMin = 0f; dc.up.clampMax = float.MaxValue;
            dc.down = AddChild<AxisControl>(dc, "down", "Axis", InputStateBlock.FormatFloat, byteOffset + 4, 0, 32, dontReset: false);
            dc.down.clamp = AxisControl.Clamp.BeforeNormalize; dc.down.clampMin = float.MinValue; dc.down.clampMax = 0f; dc.down.invert = true;
            dc.left = AddChild<AxisControl>(dc, "left", "Axis", InputStateBlock.FormatFloat, byteOffset, 0, 32, dontReset: false);
            dc.left.clamp = AxisControl.Clamp.BeforeNormalize; dc.left.clampMin = float.MinValue; dc.left.clampMax = 0f; dc.left.invert = true;
            dc.right = AddChild<AxisControl>(dc, "right", "Axis", InputStateBlock.FormatFloat, byteOffset, 0, 32, dontReset: false);
            dc.right.clamp = AxisControl.Clamp.BeforeNormalize; dc.right.clampMin = 0f; dc.right.clampMax = float.MaxValue;
            return dc;
        }

        internal static StickControl AddStick(InputControl parent, string name, uint byteOffset, bool withDefaultDeadzone, string[] aliases = null, string[] usages = null)
        {
            var sc = AddChild<StickControl>(parent, name, "Stick", InputStateBlock.FormatVector2, byteOffset, 0, 64, aliases, usages, dontReset: false);
            sc.x = AddChild<AxisControl>(sc, "x", "Axis", InputStateBlock.FormatFloat, byteOffset, 0, 32);
            sc.y = AddChild<AxisControl>(sc, "y", "Axis", InputStateBlock.FormatFloat, byteOffset + 4, 0, 32);
            sc.up = AddChild<ButtonControl>(sc, "up", "Button", InputStateBlock.FormatFloat, byteOffset + 4, 0, 32);
            sc.up.clamp = AxisControl.Clamp.BeforeNormalize; sc.up.clampMin = 0f; sc.up.clampMax = 1f;
            sc.down = AddChild<ButtonControl>(sc, "down", "Button", InputStateBlock.FormatFloat, byteOffset + 4, 0, 32);
            sc.down.clamp = AxisControl.Clamp.BeforeNormalize; sc.down.clampMin = -1f; sc.down.clampMax = 0f; sc.down.invert = true;
            sc.left = AddChild<ButtonControl>(sc, "left", "Button", InputStateBlock.FormatFloat, byteOffset, 0, 32);
            sc.left.clamp = AxisControl.Clamp.BeforeNormalize; sc.left.clampMin = -1f; sc.left.clampMax = 0f; sc.left.invert = true;
            sc.right = AddChild<ButtonControl>(sc, "right", "Button", InputStateBlock.FormatFloat, byteOffset, 0, 32);
            sc.right.clamp = AxisControl.Clamp.BeforeNormalize; sc.right.clampMin = 0f; sc.right.clampMax = 1f;
            if (withDefaultDeadzone)
            {
                sc.m_ProcessorStack = new InputProcessor<Vector2>[] { new StickDeadzoneProcessor() };
            }
            return sc;
        }

        internal static Vector3Control AddVector3(InputControl parent, string name, uint byteOffset, string[] aliases = null, string[] usages = null)
        {
            var v3 = AddChild<Vector3Control>(parent, name, "Vector3", InputStateBlock.FormatVector3, byteOffset, 0, 96, aliases, usages);
            v3.x = AddChild<AxisControl>(v3, "x", "Axis", InputStateBlock.FormatFloat, byteOffset, 0, 32);
            v3.y = AddChild<AxisControl>(v3, "y", "Axis", InputStateBlock.FormatFloat, byteOffset + 4, 0, 32);
            v3.z = AddChild<AxisControl>(v3, "z", "Axis", InputStateBlock.FormatFloat, byteOffset + 8, 0, 32);
            return v3;
        }

        internal static QuaternionControl AddQuaternion(InputControl parent, string name, uint byteOffset, string[] aliases = null, string[] usages = null)
        {
            var q = AddChild<QuaternionControl>(parent, name, "Quaternion", InputStateBlock.FormatQuaternion, byteOffset, 0, 128, aliases, usages);
            q.x = AddChild<AxisControl>(q, "x", "Axis", InputStateBlock.FormatFloat, byteOffset, 0, 32);
            q.y = AddChild<AxisControl>(q, "y", "Axis", InputStateBlock.FormatFloat, byteOffset + 4, 0, 32);
            q.z = AddChild<AxisControl>(q, "z", "Axis", InputStateBlock.FormatFloat, byteOffset + 8, 0, 32);
            q.w = AddChild<AxisControl>(q, "w", "Axis", InputStateBlock.FormatFloat, byteOffset + 12, 0, 32);
            return q;
        }

        internal static DpadControl AddDpad(InputControl parent, string name, uint byteOffset, uint bitOffset, string[] aliases = null, string[] usages = null)
        {
            var dpad = AddChild<DpadControl>(parent, name, "Dpad", InputStateBlock.FormatBit, byteOffset, bitOffset, 4, aliases, usages);
            dpad.up = AddChild<ButtonControl>(dpad, "up", "Button", InputStateBlock.FormatBit, byteOffset, bitOffset + 0, 1);
            dpad.down = AddChild<ButtonControl>(dpad, "down", "Button", InputStateBlock.FormatBit, byteOffset, bitOffset + 1, 1);
            dpad.left = AddChild<ButtonControl>(dpad, "left", "Button", InputStateBlock.FormatBit, byteOffset, bitOffset + 2, 1);
            dpad.right = AddChild<ButtonControl>(dpad, "right", "Button", InputStateBlock.FormatBit, byteOffset, bitOffset + 3, 1);
            var dx = AddChild<DpadControl.DpadAxisControl>(dpad, "x", "DpadAxis", InputStateBlock.FormatBit, byteOffset, bitOffset, 4, synthetic: true);
            dx.component = 0;
            dpad.x = dx;
            var dy = AddChild<DpadControl.DpadAxisControl>(dpad, "y", "DpadAxis", InputStateBlock.FormatBit, byteOffset, bitOffset, 4, synthetic: true);
            dy.component = 1;
            dpad.y = dy;
            return dpad;
        }

        internal static XR.PoseControl AddPose(InputControl parent, string name, uint byteOffset, string[] aliases = null, string[] usages = null)
        {
            var pose = AddChild<XR.PoseControl>(parent, name, "Pose", InputStateBlock.FormatPose, byteOffset, 0, 480, aliases, usages);
            pose.isTracked = AddChild<ButtonControl>(pose, "isTracked", "Button", InputStateBlock.FormatBit, byteOffset + 0, 0, 1);
            pose.trackingState = AddChild<IntegerControl>(pose, "trackingState", "Integer", InputStateBlock.FormatInt, byteOffset + 4, 0, 32);
            pose.position = AddVector3(pose, "position", byteOffset + 8);
            pose.rotation = AddQuaternion(pose, "rotation", byteOffset + 20);
            pose.velocity = AddVector3(pose, "velocity", byteOffset + 36);
            pose.angularVelocity = AddVector3(pose, "angularVelocity", byteOffset + 48);
            return pose;
        }

        internal static TouchControl AddTouch(InputControl parent, string name, uint byteOffset)
        {
            var tc = AddChild<TouchControl>(parent, name, "Touch", TouchState.Format, byteOffset, 0, 56 * 8, dontReset: true);
            tc.touchId = AddChild<IntegerControl>(tc, "touchId", "Integer", InputStateBlock.FormatInt, byteOffset + 0, 0, 32);
            tc.position = AddVector2(tc, "position", byteOffset + 4);
            tc.delta = AddDelta(tc, "delta", byteOffset + 12);
            tc.pressure = AddChild<AxisControl>(tc, "pressure", "Axis", InputStateBlock.FormatFloat, byteOffset + 20, 0, 32);
            tc.radius = AddVector2(tc, "radius", byteOffset + 24);
            tc.phase = AddChild<TouchPhaseControl>(tc, "phase", "TouchPhase", InputStateBlock.FormatByte, byteOffset + 32, 0, 8);
            tc.press = AddChild<TouchPressControl>(tc, "press", "TouchPress", InputStateBlock.FormatByte, byteOffset + 32, 0, 8);
            tc.tapCount = AddChild<IntegerControl>(tc, "tapCount", "Integer", InputStateBlock.FormatByte, byteOffset + 33, 0, 8);
            tc.displayIndex = AddChild<IntegerControl>(tc, "displayIndex", "Integer", InputStateBlock.FormatByte, byteOffset + 34, 0, 8);
            tc.indirectTouch = AddChild<ButtonControl>(tc, "indirectTouch", "Button", InputStateBlock.FormatBit, byteOffset + 35, 0, 1);
            tc.tap = AddChild<ButtonControl>(tc, "tap", "Button", InputStateBlock.FormatBit, byteOffset + 35, 5, 1);
            tc.startTime = AddChild<DoubleControl>(tc, "startTime", "Double", InputStateBlock.FormatDouble, byteOffset + 40, 0, 64);
            tc.startPosition = AddVector2(tc, "startPosition", byteOffset + 48);
            return tc;
        }

        internal static void BuildDevice(InputDevice device, string layoutName, InputControlLayout resolvedLayout = null)
        {
            device.m_Device = device;
            device.m_Name = new InternedString(layoutName);
            device.m_Layout = new InternedString(layoutName);
            device.m_DisplayName = !string.IsNullOrEmpty(resolvedLayout?.displayName) ? resolvedLayout.displayName : layoutName;

            if (resolvedLayout != null)
            {
                if (resolvedLayout.updateBeforeRender)
                    device.m_DeviceFlags |= InputDevice.DeviceFlags.UpdateBeforeRender;
                if (resolvedLayout.canRunInBackground == true)
                    device.m_DeviceFlags |= InputDevice.DeviceFlags.CanRunInBackground;
            }
            else
            {
                var typeAttr = (InputControlLayoutAttribute)Attribute.GetCustomAttribute(device.GetType(), typeof(InputControlLayoutAttribute), inherit: true);
                if (typeAttr != null)
                {
                    if (typeAttr.updateBeforeRenderInternal == true)
                        device.m_DeviceFlags |= InputDevice.DeviceFlags.UpdateBeforeRender;
                    if (typeAttr.canRunInBackgroundInternal == true)
                        device.m_DeviceFlags |= InputDevice.DeviceFlags.CanRunInBackground;
                }
            }

            if (device is Keyboard kb)
                BuildKeyboard(kb);
            else if (device is Mouse mouse)
                BuildMouse(mouse);
            else if (device is Touchscreen ts)
                BuildTouchscreen(ts);
            else if (device is Pen pen)
                BuildPen(pen);
            else if (device is Pointer ptr)
                BuildPointer(ptr);
            else if (device is Gamepad pad)
                BuildGamepad(pad);
            else if (device is Joystick joy)
                BuildJoystick(joy);
            else if (device is Sensor sensor)
                BuildSensor(sensor);
            else
                BuildGenericDevice(device, resolvedLayout);

            if (resolvedLayout != null && resolvedLayout.m_Controls != null && resolvedLayout.m_Controls.Length > 0)
            {
                if (resolvedLayout.stateFormat != default && device.m_StateBlock.format == default)
                    device.m_StateBlock.format = resolvedLayout.stateFormat;
                if (resolvedLayout.stateSizeInBytes > device.m_StateSizeInBytes)
                    device.AllocateStateBuffers(resolvedLayout.stateSizeInBytes);
                ApplyLayoutControls(device, resolvedLayout);
            }

            device.RebuildAllControlsCache();
            device.CallFinishSetupRecursive();
        }

        private static readonly (Key key, string name, string[] aliases, string[] usages)[] s_KeySpecs = new[]
        {
            (Key.Space, "space", null, new[] { "Submit" }),
            (Key.Enter, "enter", new[] { "return" }, new[] { "Submit" }),
            (Key.Tab, "tab", null, null),
            (Key.Backquote, "backquote", new[] { "grave" }, null),
            (Key.Quote, "quote", null, null),
            (Key.Semicolon, "semicolon", null, null),
            (Key.Comma, "comma", null, null),
            (Key.Period, "period", null, null),
            (Key.Slash, "slash", null, null),
            (Key.Backslash, "backslash", null, null),
            (Key.LeftBracket, "leftBracket", null, null),
            (Key.RightBracket, "rightBracket", null, null),
            (Key.Minus, "minus", null, null),
            (Key.Equals, "equals", null, null),
            (Key.A, "a", null, null), (Key.B, "b", null, null), (Key.C, "c", null, null), (Key.D, "d", null, null),
            (Key.E, "e", null, null), (Key.F, "f", null, null), (Key.G, "g", null, null), (Key.H, "h", null, null),
            (Key.I, "i", null, null), (Key.J, "j", null, null), (Key.K, "k", null, null), (Key.L, "l", null, null),
            (Key.M, "m", null, null), (Key.N, "n", null, null), (Key.O, "o", null, null), (Key.P, "p", null, null),
            (Key.Q, "q", null, null), (Key.R, "r", null, null), (Key.S, "s", null, null), (Key.T, "t", null, null),
            (Key.U, "u", null, null), (Key.V, "v", null, null), (Key.W, "w", null, null), (Key.X, "x", null, null),
            (Key.Y, "y", null, null), (Key.Z, "z", null, null),
            (Key.Digit1, "1", new[] { "digit1" }, null), (Key.Digit2, "2", new[] { "digit2" }, null),
            (Key.Digit3, "3", new[] { "digit3" }, null), (Key.Digit4, "4", new[] { "digit4" }, null),
            (Key.Digit5, "5", new[] { "digit5" }, null), (Key.Digit6, "6", new[] { "digit6" }, null),
            (Key.Digit7, "7", new[] { "digit7" }, null), (Key.Digit8, "8", new[] { "digit8" }, null),
            (Key.Digit9, "9", new[] { "digit9" }, null), (Key.Digit0, "0", new[] { "digit0" }, null),
            (Key.LeftShift, "leftShift", null, new[] { "Modifier" }),
            (Key.RightShift, "rightShift", null, new[] { "Modifier" }),
            (Key.LeftAlt, "leftAlt", null, new[] { "Modifier" }),
            (Key.RightAlt, "rightAlt", new[] { "altGr" }, new[] { "Modifier" }),
            (Key.LeftCtrl, "leftCtrl", null, new[] { "Modifier" }),
            (Key.RightCtrl, "rightCtrl", null, new[] { "Modifier" }),
            (Key.LeftMeta, "leftMeta", new[] { "leftWindows", "leftApple", "leftCommand", "leftSystem" }, new[] { "Modifier" }),
            (Key.RightMeta, "rightMeta", new[] { "rightWindows", "rightApple", "rightCommand", "rightSystem" }, new[] { "Modifier" }),
            (Key.ContextMenu, "contextMenu", null, null),
            (Key.Escape, "escape", null, new[] { "Cancel", "Back" }),
            (Key.LeftArrow, "leftArrow", null, null),
            (Key.RightArrow, "rightArrow", null, null),
            (Key.UpArrow, "upArrow", null, null),
            (Key.DownArrow, "downArrow", null, null),
            (Key.Backspace, "backspace", null, null),
            (Key.PageDown, "pageDown", null, null),
            (Key.PageUp, "pageUp", null, null),
            (Key.Home, "home", null, null),
            (Key.End, "end", null, null),
            (Key.Insert, "insert", null, null),
            (Key.Delete, "delete", null, null),
            (Key.CapsLock, "capsLock", null, null),
            (Key.NumLock, "numLock", null, null),
            (Key.PrintScreen, "printScreen", null, null),
            (Key.ScrollLock, "scrollLock", null, null),
            (Key.Pause, "pause", null, null),
            (Key.NumpadEnter, "numpadEnter", null, new[] { "Submit" }),
            (Key.NumpadDivide, "numpadDivide", null, null),
            (Key.NumpadMultiply, "numpadMultiply", null, null),
            (Key.NumpadPlus, "numpadPlus", null, null),
            (Key.NumpadMinus, "numpadMinus", null, null),
            (Key.NumpadPeriod, "numpadPeriod", null, null),
            (Key.NumpadEquals, "numpadEquals", null, null),
            (Key.Numpad0, "numpad0", null, null), (Key.Numpad1, "numpad1", null, null),
            (Key.Numpad2, "numpad2", null, null), (Key.Numpad3, "numpad3", null, null),
            (Key.Numpad4, "numpad4", null, null), (Key.Numpad5, "numpad5", null, null),
            (Key.Numpad6, "numpad6", null, null), (Key.Numpad7, "numpad7", null, null),
            (Key.Numpad8, "numpad8", null, null), (Key.Numpad9, "numpad9", null, null),
            (Key.F1, "f1", null, null), (Key.F2, "f2", null, null), (Key.F3, "f3", null, null), (Key.F4, "f4", null, null),
            (Key.F5, "f5", null, null), (Key.F6, "f6", null, null), (Key.F7, "f7", null, null), (Key.F8, "f8", null, null),
            (Key.F9, "f9", null, null), (Key.F10, "f10", null, null), (Key.F11, "f11", null, null), (Key.F12, "f12", null, null),
            (Key.OEM1, "oem1", null, null), (Key.OEM2, "oem2", null, null), (Key.OEM3, "oem3", null, null),
            (Key.OEM4, "oem4", null, null), (Key.OEM5, "oem5", null, null),
            (Key.IMESelected, "imeSelected", null, null),
            (Key.F13, "f13", null, null), (Key.F14, "f14", null, null), (Key.F15, "f15", null, null), (Key.F16, "f16", null, null),
            (Key.F17, "f17", null, null), (Key.F18, "f18", null, null), (Key.F19, "f19", null, null), (Key.F20, "f20", null, null),
            (Key.F21, "f21", null, null), (Key.F22, "f22", null, null), (Key.F23, "f23", null, null), (Key.F24, "f24", null, null),
            (Key.MediaPlayPause, "mediaPlayPause", null, null),
            (Key.MediaRewind, "mediaRewind", null, null),
            (Key.MediaForward, "mediaForward", null, null),
        };

        private static void BuildKeyboard(Keyboard kb)
        {
            kb.m_StateBlock.format = KeyboardState.Format;
            kb.AllocateStateBuffers(KeyboardState.kSizeInBytes);

            var keyArray = new KeyControl[128];
            for (int i = 0; i < s_KeySpecs.Length; i++)
            {
                var spec = s_KeySpecs[i];
                uint kbit = (uint)spec.key;
                var kc = AddChild<KeyControl>(kb, spec.name, "Key", InputStateBlock.FormatBit, kbit >> 3, kbit & 7u, 1, spec.aliases, spec.usages, spec.name);
                kc.keyCode = spec.key;
                if (kbit < (uint)keyArray.Length)
                    keyArray[kbit] = kc;
            }
            kb.m_KeysByCode = keyArray;

            AddChild<AnyKeyControl>(kb, "anyKey", "AnyKey", InputStateBlock.FormatBit, 0, 0, KeyboardState.kSizeInBits, synthetic: true);
            var shift = AddChild<DiscreteButtonControl>(kb, "shift", "DiscreteButton", InputStateBlock.FormatBit, (uint)Key.LeftShift >> 3, (uint)Key.LeftShift & 7u, 2, usages: new[] { "Modifier" }, synthetic: true);
            shift.minValue = 1; shift.maxValue = 3;
            var ctrl = AddChild<DiscreteButtonControl>(kb, "ctrl", "DiscreteButton", InputStateBlock.FormatBit, (uint)Key.LeftCtrl >> 3, (uint)Key.LeftCtrl & 7u, 2, usages: new[] { "Modifier" }, synthetic: true);
            ctrl.minValue = 1; ctrl.maxValue = 3;
            var alt = AddChild<DiscreteButtonControl>(kb, "alt", "DiscreteButton", InputStateBlock.FormatBit, (uint)Key.LeftAlt >> 3, (uint)Key.LeftAlt & 7u, 2, usages: new[] { "Modifier" }, synthetic: true);
            alt.minValue = 1; alt.maxValue = 3;
        }

        private static void BuildPointer(Pointer ptr)
        {
            ptr.m_StateBlock.format = PointerState.Format;
            ptr.AllocateStateBuffers(36);
            AddVector2(ptr, "position", 4, dontReset: true);
            AddDelta(ptr, "delta", 12);
            AddChild<AxisControl>(ptr, "pressure", "Axis", InputStateBlock.FormatFloat, 20, 0, 32);
            AddVector2(ptr, "radius", 24, dontReset: true);
            AddChild<ButtonControl>(ptr, "press", "Button", InputStateBlock.FormatBit, 32, 0, 1);
            AddChild<IntegerControl>(ptr, "displayIndex", "Integer", InputStateBlock.FormatUShort, 34, 0, 16, dontReset: true);
        }

        private static void BuildMouse(Mouse mouse)
        {
            mouse.m_StateBlock.format = MouseState.Format;
            mouse.AllocateStateBuffers(32);
            AddVector2(mouse, "position", 0, dontReset: true);
            AddDelta(mouse, "delta", 8);
            AddDelta(mouse, "scroll", 16);
            AddChild<ButtonControl>(mouse, "leftButton", "Button", InputStateBlock.FormatBit, 24, 0, 1, aliases: new[] { "press" }, usages: new[] { "PrimaryAction", "PrimaryTrigger" });
            AddChild<ButtonControl>(mouse, "rightButton", "Button", InputStateBlock.FormatBit, 24, 1, 1, usages: new[] { "SecondaryAction" });
            AddChild<ButtonControl>(mouse, "middleButton", "Button", InputStateBlock.FormatBit, 24, 2, 1);
            AddChild<ButtonControl>(mouse, "forwardButton", "Button", InputStateBlock.FormatBit, 24, 3, 1, usages: new[] { "Forward" });
            AddChild<ButtonControl>(mouse, "backButton", "Button", InputStateBlock.FormatBit, 24, 4, 1, usages: new[] { "Back" });
            AddChild<IntegerControl>(mouse, "displayIndex", "Integer", InputStateBlock.FormatUShort, 26, 0, 16, dontReset: true);
            AddChild<IntegerControl>(mouse, "clickCount", "Integer", InputStateBlock.FormatUShort, 28, 0, 16);
            AddChild<AxisControl>(mouse, "pressure", "Axis", InputStateBlock.FormatFloat, 0, 0, 0, synthetic: true);
            var radius = AddChild<Vector2Control>(mouse, "radius", "Vector2", InputStateBlock.FormatVector2, 0, 0, 0, dontReset: true, synthetic: true);
            radius.x = AddChild<AxisControl>(radius, "x", "Axis", InputStateBlock.FormatFloat, 0, 0, 0, dontReset: true, synthetic: true);
            radius.y = AddChild<AxisControl>(radius, "y", "Axis", InputStateBlock.FormatFloat, 0, 0, 0, dontReset: true, synthetic: true);
        }

        private static void BuildTouchscreen(Touchscreen ts)
        {
            ts.m_StateBlock.format = TouchscreenState.Format;
            ts.AllocateStateBuffers(sizeof(TouchscreenState));
            AddTouch(ts, "primaryTouch", 0);
            var arr = new TouchControl[TouchscreenState.MaxTouches];
            for (int i = 0; i < TouchscreenState.MaxTouches; i++)
            {
                arr[i] = AddTouch(ts, "touch" + i, (uint)(56 + i * 56));
            }
            ts.m_TouchControls = arr;
        }

        private static void BuildPen(Pen pen)
        {
            pen.m_StateBlock.format = PenState.Format;
            pen.AllocateStateBuffers(36);
            AddVector2(pen, "position", 0, dontReset: true);
            AddDelta(pen, "delta", 8);
            AddVector2(pen, "tilt", 16);
            AddChild<AxisControl>(pen, "pressure", "Axis", InputStateBlock.FormatFloat, 24, 0, 32);
            AddChild<AxisControl>(pen, "twist", "Axis", InputStateBlock.FormatFloat, 28, 0, 32);
            AddChild<ButtonControl>(pen, "tip", "Button", InputStateBlock.FormatBit, 32, 0, 1, aliases: new[] { "press" });
            AddChild<ButtonControl>(pen, "eraser", "Button", InputStateBlock.FormatBit, 32, 1, 1);
            AddChild<ButtonControl>(pen, "barrel1", "Button", InputStateBlock.FormatBit, 32, 2, 1);
            AddChild<ButtonControl>(pen, "barrel2", "Button", InputStateBlock.FormatBit, 32, 3, 1);
            AddChild<ButtonControl>(pen, "inRange", "Button", InputStateBlock.FormatBit, 32, 4, 1);
            AddChild<ButtonControl>(pen, "barrel3", "Button", InputStateBlock.FormatBit, 32, 5, 1);
            AddChild<ButtonControl>(pen, "barrel4", "Button", InputStateBlock.FormatBit, 32, 6, 1);
            AddChild<IntegerControl>(pen, "displayIndex", "Integer", InputStateBlock.FormatUShort, 34, 0, 16, dontReset: true);
        }

        private static void AddGamepadBit(InputControl parent, string name, GamepadButton btn, string[] aliases = null, string[] usages = null)
        {
            uint bit = (uint)btn;
            AddChild<ButtonControl>(parent, name, "Button", InputStateBlock.FormatBit, bit >> 3, bit & 7u, 1, aliases: aliases, usages: usages);
        }

        private static void BuildGamepad(Gamepad pad)
        {
            pad.m_StateBlock.format = GamepadState.Format;
            pad.AllocateStateBuffers(28);

            AddDpad(pad, "dpad", 0, (uint)GamepadButton.DpadUp, usages: new[] { "Hatswitch" });

            AddGamepadBit(pad, "buttonNorth", GamepadButton.North, aliases: new[] { "y", "triangle" });
            AddGamepadBit(pad, "buttonEast", GamepadButton.East, aliases: new[] { "b", "circle" }, usages: new[] { "Back", "Cancel" });
            AddGamepadBit(pad, "buttonSouth", GamepadButton.South, aliases: new[] { "a", "cross" }, usages: new[] { "PrimaryAction", "Submit" });
            AddGamepadBit(pad, "buttonWest", GamepadButton.West, aliases: new[] { "x", "square" });
            AddGamepadBit(pad, "leftStickPress", GamepadButton.LeftStick, aliases: new[] { "leftStickButton", "l3" });
            AddGamepadBit(pad, "rightStickPress", GamepadButton.RightStick, aliases: new[] { "rightStickButton", "r3" });
            AddGamepadBit(pad, "leftShoulder", GamepadButton.LeftShoulder, aliases: new[] { "l1", "leftBumper" });
            AddGamepadBit(pad, "rightShoulder", GamepadButton.RightShoulder, aliases: new[] { "r1", "rightBumper" });
            AddGamepadBit(pad, "start", GamepadButton.Start, aliases: new[] { "menu", "options" }, usages: new[] { "Menu" });
            AddGamepadBit(pad, "select", GamepadButton.Select, aliases: new[] { "share", "view", "back" });

            AddStick(pad, "leftStick", 4, withDefaultDeadzone: true, usages: new[] { "Primary2DMotion" });
            AddStick(pad, "rightStick", 12, withDefaultDeadzone: true, usages: new[] { "Secondary2DMotion" });

            AddChild<ButtonControl>(pad, "leftTrigger", "Button", InputStateBlock.FormatFloat, 20, 0, 32, aliases: new[] { "l2" }, usages: new[] { "SecondaryTrigger" });
            AddChild<ButtonControl>(pad, "rightTrigger", "Button", InputStateBlock.FormatFloat, 24, 0, 32, aliases: new[] { "r2" }, usages: new[] { "PrimaryTrigger" });
        }

        private static void BuildJoystick(Joystick joy)
        {
            joy.m_StateBlock.format = JoystickState.Format;
            joy.AllocateStateBuffers(16);
            AddChild<ButtonControl>(joy, "trigger", "Button", InputStateBlock.FormatBit, 0, 0, 1, usages: new[] { "PrimaryTrigger", "PrimaryAction", "Submit" });
            AddStick(joy, "stick", 4, withDefaultDeadzone: false, usages: new[] { "Primary2DMotion" });
        }

        private static void BuildSensor(Sensor sensor)
        {
            sensor.AllocateStateBuffers(16);
            if (sensor is Accelerometer acc)
            {
                acc.m_StateBlock.format = AccelerometerState.Format;
                AddVector3(acc, "acceleration", 0);
            }
            else if (sensor is Gyroscope gyro)
            {
                gyro.m_StateBlock.format = GyroscopeState.Format;
                AddVector3(gyro, "angularVelocity", 0);
            }
            else if (sensor is GravitySensor grav)
            {
                grav.m_StateBlock.format = GravityState.Format;
                AddVector3(grav, "gravity", 0);
            }
            else if (sensor is AttitudeSensor att)
            {
                att.m_StateBlock.format = AttitudeState.Format;
                AddQuaternion(att, "attitude", 0);
            }
            else if (sensor is LinearAccelerationSensor la)
            {
                la.m_StateBlock.format = LinearAccelerationState.Format;
                AddVector3(la, "acceleration", 0);
            }
            else if (sensor is MagneticFieldSensor mag)
            {
                mag.m_StateBlock.format = new FourCC('M', 'A', 'G', 'N');
                AddVector3(mag, "magneticField", 0);
            }
            else if (sensor is LightSensor light)
            {
                light.m_StateBlock.format = new FourCC('L', 'G', 'H', 'T');
                AddChild<AxisControl>(light, "lightLevel", "Axis", InputStateBlock.FormatFloat, 0, 0, 32);
            }
            else if (sensor is PressureSensor pres)
            {
                pres.m_StateBlock.format = new FourCC('P', 'R', 'E', 'S');
                AddChild<AxisControl>(pres, "atmosphericPressure", "Axis", InputStateBlock.FormatFloat, 0, 0, 32);
            }
            else if (sensor is ProximitySensor prox)
            {
                prox.m_StateBlock.format = new FourCC('P', 'R', 'O', 'X');
                AddChild<AxisControl>(prox, "distance", "Axis", InputStateBlock.FormatFloat, 0, 0, 32);
            }
            else if (sensor is HumiditySensor hum)
            {
                hum.m_StateBlock.format = new FourCC('H', 'U', 'M', 'I');
                AddChild<AxisControl>(hum, "relativeHumidity", "Axis", InputStateBlock.FormatFloat, 0, 0, 32);
            }
            else if (sensor is AmbientTemperatureSensor temp)
            {
                temp.m_StateBlock.format = new FourCC('T', 'E', 'M', 'P');
                AddChild<AxisControl>(temp, "ambientTemperature", "Axis", InputStateBlock.FormatFloat, 0, 0, 32);
            }
            else if (sensor is StepCounter step)
            {
                step.m_StateBlock.format = new FourCC('S', 'T', 'E', 'P');
                AddChild<IntegerControl>(step, "stepCounter", "Integer", InputStateBlock.FormatInt, 0, 0, 32);
            }
            else if (sensor is HingeAngle hinge)
            {
                hinge.m_StateBlock.format = new FourCC('H', 'N', 'G', 'E');
                AddChild<AxisControl>(hinge, "angle", "Axis", InputStateBlock.FormatFloat, 0, 0, 32);
            }
        }

        private static void BuildGenericDevice(InputDevice device, InputControlLayout resolvedLayout)
        {
            int size = resolvedLayout != null && resolvedLayout.stateSizeInBytes > 0 ? resolvedLayout.stateSizeInBytes : 64;
            device.AllocateStateBuffers(size);
            if (resolvedLayout != null && resolvedLayout.stateFormat != default)
                device.m_StateBlock.format = resolvedLayout.stateFormat;

            if (device is TrackedDevice td)
            {
                AddChild<IntegerControl>(td, "trackingState", "Integer", InputStateBlock.FormatInt, 0, 0, 32);
                AddChild<ButtonControl>(td, "isTracked", "Button", InputStateBlock.FormatBit, 4, 0, 1);
                AddVector3(td, "devicePosition", 8);
                AddQuaternion(td, "deviceRotation", 20);
            }
            else if (resolvedLayout == null)
            {
                var attrLayout = InputControlLayout.FromType(device.GetType().Name, device.GetType());
                if (attrLayout.stateFormat != default)
                    device.m_StateBlock.format = attrLayout.stateFormat;
                if (attrLayout.stateSizeInBytes > device.m_StateSizeInBytes)
                    device.AllocateStateBuffers(attrLayout.stateSizeInBytes);
                ApplyLayoutControls(device, attrLayout);
            }
        }

        private static void ApplyLayoutControls(InputDevice device, InputControlLayout layout)
        {
            if (layout == null || layout.m_Controls == null || layout.m_Controls.Length == 0)
                return;

            uint autoOffset = 0;
            for (int i = 0; i < layout.m_Controls.Length; i++)
            {
                var ci = layout.m_Controls[i];
                string cname = ci.name.ToString();
                if (string.IsNullOrEmpty(cname)) continue;

                // Skip if child already built by built-in fast path (apply metadata/parameter/processor overrides only)
                var existing = device.TryGetChildControl(cname);
                if (existing != null)
                {
                    if (!string.IsNullOrEmpty(ci.displayName)) existing.m_DisplayName = ci.displayName;
                    if (!string.IsNullOrEmpty(ci.shortDisplayName)) existing.m_ShortDisplayName = ci.shortDisplayName;
                    if (ci.isNoisy) existing.m_Noisy = true;
                    if (ci.dontReset) existing.m_DontReset = true;
                    if (ci.isSynthetic) existing.m_Synthetic = true;
                    ApplyControlItemExtras(existing, ci);
                    continue;
                }

                uint byteOff = (ci.offset != InputStateBlock.AutomaticOffset && ci.offset != InputStateBlock.InvalidOffset) ? ci.offset : autoOffset;
                uint bitOff = (ci.bit != InputStateBlock.AutomaticOffset && ci.bit != InputStateBlock.InvalidOffset) ? ci.bit : 0u;
                string clayout = ci.layout.ToString();
                FourCC fmt = ci.format != default ? ci.format : InputStateBlock.FormatBit;
                uint sizeBits = ci.sizeInBits;

                string[] aliases = null;
                if (ci.aliases.Count > 0)
                {
                    aliases = new string[ci.aliases.Count];
                    for (int k = 0; k < aliases.Length; k++) aliases[k] = ci.aliases[k].ToString();
                }
                string[] usages = null;
                if (ci.usages.Count > 0)
                {
                    usages = new string[ci.usages.Count];
                    for (int k = 0; k < usages.Length; k++) usages[k] = ci.usages[k].ToString();
                }

                InputControl created = null;
                if (string.Equals(clayout, "Vector2", StringComparison.OrdinalIgnoreCase))
                {
                    created = AddVector2(device, cname, byteOff, aliases, usages, dontReset: ci.dontReset);
                    autoOffset = Math.Max(autoOffset, byteOff + 8);
                }
                else if (string.Equals(clayout, "Stick", StringComparison.OrdinalIgnoreCase))
                {
                    created = AddStick(device, cname, byteOff, withDefaultDeadzone: false, aliases, usages);
                    autoOffset = Math.Max(autoOffset, byteOff + 8);
                }
                else if (string.Equals(clayout, "Delta", StringComparison.OrdinalIgnoreCase))
                {
                    created = AddDelta(device, cname, byteOff, aliases, usages);
                    autoOffset = Math.Max(autoOffset, byteOff + 8);
                }
                else if (string.Equals(clayout, "Vector3", StringComparison.OrdinalIgnoreCase))
                {
                    created = AddVector3(device, cname, byteOff, aliases, usages);
                    autoOffset = Math.Max(autoOffset, byteOff + 12);
                }
                else if (string.Equals(clayout, "Quaternion", StringComparison.OrdinalIgnoreCase))
                {
                    created = AddQuaternion(device, cname, byteOff, aliases, usages);
                    autoOffset = Math.Max(autoOffset, byteOff + 16);
                }
                else if (string.Equals(clayout, "Pose", StringComparison.OrdinalIgnoreCase))
                {
                    created = AddPose(device, cname, byteOff, aliases, usages);
                    autoOffset = Math.Max(autoOffset, byteOff + 60);
                }
                else if (string.Equals(clayout, "Dpad", StringComparison.OrdinalIgnoreCase))
                {
                    created = AddDpad(device, cname, byteOff, bitOff, aliases, usages);
                    autoOffset = Math.Max(autoOffset, byteOff + ((bitOff + 4u + 7u) / 8u));
                }
                else if (string.Equals(clayout, "Touch", StringComparison.OrdinalIgnoreCase))
                {
                    created = AddTouch(device, cname, byteOff);
                    autoOffset = Math.Max(autoOffset, byteOff + 56);
                }
                else if (string.Equals(clayout, "Double", StringComparison.OrdinalIgnoreCase))
                {
                    if (sizeBits == 0) sizeBits = 64;
                    if (ci.format == default) fmt = InputStateBlock.FormatDouble;
                    created = AddChild<DoubleControl>(device, cname, "Double", fmt, byteOff, bitOff, sizeBits, aliases, usages, ci.displayName, ci.dontReset, ci.isSynthetic);
                    autoOffset = Math.Max(autoOffset, byteOff + ((bitOff + sizeBits + 7u) / 8u));
                }
                else if (string.Equals(clayout, "Axis", StringComparison.OrdinalIgnoreCase))
                {
                    if (sizeBits == 0) sizeBits = 32;
                    if (ci.format == default) fmt = InputStateBlock.FormatFloat;
                    created = AddChild<AxisControl>(device, cname, "Axis", fmt, byteOff, bitOff, sizeBits, aliases, usages, ci.displayName, ci.dontReset, ci.isSynthetic);
                    autoOffset = Math.Max(autoOffset, byteOff + ((bitOff + sizeBits + 7u) / 8u));
                }
                else if (string.Equals(clayout, "Integer", StringComparison.OrdinalIgnoreCase))
                {
                    if (sizeBits == 0) sizeBits = 32;
                    if (ci.format == default) fmt = InputStateBlock.FormatInt;
                    created = AddChild<IntegerControl>(device, cname, "Integer", fmt, byteOff, bitOff, sizeBits, aliases, usages, ci.displayName, ci.dontReset, ci.isSynthetic);
                    autoOffset = Math.Max(autoOffset, byteOff + ((bitOff + sizeBits + 7u) / 8u));
                }
                else if (string.Equals(clayout, "Key", StringComparison.OrdinalIgnoreCase))
                {
                    if (sizeBits == 0) sizeBits = 1;
                    created = AddChild<KeyControl>(device, cname, "Key", fmt, byteOff, bitOff, sizeBits, aliases, usages, ci.displayName, ci.dontReset, ci.isSynthetic);
                    autoOffset = Math.Max(autoOffset, byteOff + ((bitOff + sizeBits + 7u) / 8u));
                }
                else if (string.Equals(clayout, "DiscreteButton", StringComparison.OrdinalIgnoreCase))
                {
                    if (sizeBits == 0) sizeBits = 1;
                    created = AddChild<DiscreteButtonControl>(device, cname, "DiscreteButton", fmt, byteOff, bitOff, sizeBits, aliases, usages, ci.displayName, ci.dontReset, ci.isSynthetic);
                    autoOffset = Math.Max(autoOffset, byteOff + ((bitOff + sizeBits + 7u) / 8u));
                }
                else if (string.Equals(clayout, "AnyKey", StringComparison.OrdinalIgnoreCase))
                {
                    if (sizeBits == 0) sizeBits = 1;
                    created = AddChild<AnyKeyControl>(device, cname, "AnyKey", fmt, byteOff, bitOff, sizeBits, aliases, usages, ci.displayName, ci.dontReset, ci.isSynthetic);
                    autoOffset = Math.Max(autoOffset, byteOff + ((bitOff + sizeBits + 7u) / 8u));
                }
                else if (string.Equals(clayout, "TouchPhase", StringComparison.OrdinalIgnoreCase))
                {
                    if (sizeBits == 0) sizeBits = 8;
                    if (ci.format == default) fmt = InputStateBlock.FormatByte;
                    created = AddChild<TouchPhaseControl>(device, cname, "TouchPhase", fmt, byteOff, bitOff, sizeBits, aliases, usages, ci.displayName, ci.dontReset, ci.isSynthetic);
                    autoOffset = Math.Max(autoOffset, byteOff + ((bitOff + sizeBits + 7u) / 8u));
                }
                else if (string.Equals(clayout, "TouchPress", StringComparison.OrdinalIgnoreCase))
                {
                    if (sizeBits == 0) sizeBits = 8;
                    if (ci.format == default) fmt = InputStateBlock.FormatByte;
                    created = AddChild<TouchPressControl>(device, cname, "TouchPress", fmt, byteOff, bitOff, sizeBits, aliases, usages, ci.displayName, ci.dontReset, ci.isSynthetic);
                    autoOffset = Math.Max(autoOffset, byteOff + ((bitOff + sizeBits + 7u) / 8u));
                }
                else
                {
                    Type registeredType = !string.IsNullOrEmpty(clayout) ? InputSystem.s_Manager?.TryFindLayoutType(clayout) : null;
                    if (registeredType != null && typeof(InputControl).IsAssignableFrom(registeredType) && !typeof(InputDevice).IsAssignableFrom(registeredType) && !registeredType.IsAbstract)
                    {
                        try
                        {
                            created = (InputControl)Activator.CreateInstance(registeredType);
                        }
                        catch
                        {
                            created = null;
                        }
                    }

                    if (created != null)
                    {
                        FourCC resolvedFmt = ci.format != default ? ci.format : (created.m_StateBlock.format != default ? created.m_StateBlock.format : fmt);
                        uint resolvedBits = sizeBits != 0 ? sizeBits : (created.m_StateBlock.sizeInBits != 0 ? created.m_StateBlock.sizeInBits : (uint)Math.Max(1, InputStateBlock.GetSizeOfPrimitiveFormatInBits(resolvedFmt)));
                        AttachChild(device, created, cname, clayout, resolvedFmt, byteOff, bitOff, resolvedBits, aliases, usages, ci.displayName, ci.dontReset, ci.isSynthetic);
                        autoOffset = Math.Max(autoOffset, byteOff + ((bitOff + resolvedBits + 7u) / 8u));
                    }
                    else
                    {
                        if (sizeBits == 0) sizeBits = fmt == InputStateBlock.FormatFloat ? 32u : 1u;
                        created = AddChild<ButtonControl>(device, cname, string.IsNullOrEmpty(clayout) ? "Button" : clayout, fmt, byteOff, bitOff, sizeBits, aliases, usages, ci.displayName, ci.dontReset, ci.isSynthetic);
                        autoOffset = Math.Max(autoOffset, byteOff + ((bitOff + sizeBits + 7u) / 8u));
                    }
                }

                if (created != null)
                {
                    created.m_Noisy = ci.isNoisy;
                    if (ci.dontReset) created.m_DontReset = true;
                    if (!string.IsNullOrEmpty(ci.displayName)) created.m_DisplayName = ci.displayName;
                    if (!string.IsNullOrEmpty(ci.shortDisplayName)) created.m_ShortDisplayName = ci.shortDisplayName;
                    ApplyControlItemExtras(created, ci);
                }
            }

            if ((int)autoOffset > device.m_StateSizeInBytes)
                device.AllocateStateBuffers((int)autoOffset);

            // Apply defaultState values after state buffers are finalized
            if (device.m_DefaultStatePtr != null && device.m_StateSizeInBytes > 0)
            {
                for (int i = 0; i < layout.m_Controls.Length; i++)
                {
                    var ci = layout.m_Controls[i];
                    if (ci.defaultState.isEmpty) continue;
                    string cname = ci.name.ToString();
                    if (string.IsNullOrEmpty(cname)) continue;
                    var ctrl = device.TryGetChildControl(cname);
                    if (ctrl == null || ctrl.m_StateBlock.sizeInBits == 0) continue;
                    uint endByte = ctrl.m_StateBlock.effectiveByteOffset + ((ctrl.m_StateBlock.effectiveBitOffset + ctrl.m_StateBlock.sizeInBits + 7u) >> 3);
                    if (endByte > (uint)device.m_StateSizeInBytes) continue;
                    ctrl.m_StateBlock.Write(device.m_DefaultStatePtr, ci.defaultState);
                    if (device.m_CurrentStatePtr != null)
                        ctrl.m_StateBlock.Write(device.m_CurrentStatePtr, ci.defaultState);
                    if (device.m_PreviousStatePtr != null)
                        ctrl.m_StateBlock.Write(device.m_PreviousStatePtr, ci.defaultState);
                }
            }
        }

        private static void ApplyControlItemExtras(InputControl ctrl, InputControlLayout.ControlItem ci)
        {
            if (ctrl == null) return;
            if (ci.parameters.Count > 0)
            {
                NamedValue.ApplyAllToObject(ctrl, ci.parameters);
            }
            if (!ci.minValue.isEmpty && ctrl is AxisControl axisMin)
            {
                axisMin.clampMin = ci.minValue.ToSingle();
                if (axisMin.clamp == AxisControl.Clamp.None && !ci.maxValue.isEmpty)
                    axisMin.clamp = AxisControl.Clamp.BeforeNormalize;
            }
            if (!ci.maxValue.isEmpty && ctrl is AxisControl axisMax)
            {
                axisMax.clampMax = ci.maxValue.ToSingle();
            }
            if (ci.processors.Count > 0)
            {
                var mgr = InputSystem.s_Manager;
                if (mgr != null)
                {
                    var procs = new List<InputProcessor>(ci.processors.Count);
                    for (int k = 0; k < ci.processors.Count; k++)
                    {
                        var spec = ci.processors[k];
                        var pType = mgr.TryFindProcessor(spec.name);
                        if (pType != null)
                        {
                            try
                            {
                                var inst = Activator.CreateInstance(pType) as InputProcessor;
                                if (inst != null)
                                {
                                    NamedValue.ApplyAllToObject(inst, spec.parameters);
                                    procs.Add(inst);
                                }
                            }
                            catch { }
                        }
                    }
                    if (procs.Count > 0)
                        ctrl.AssignProcessorsInternal(procs.ToArray());
                }
            }
        }
    }
}
