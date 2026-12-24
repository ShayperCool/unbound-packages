// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    /// <summary>
    /// Reusable toolbar device selector widget shared across Console, Screen Capture, and Layout Viewer windows.
    /// </summary>
    internal class AndroidLogcatDeviceSelection
    {
        private readonly AndroidLogcatRuntimeBase m_Runtime;
        private readonly Action<IAndroidLogcatDevice> m_OnSelected;
        private readonly bool m_IncludeIpOption;

        internal AndroidLogcatDeviceSelection(
            AndroidLogcatRuntimeBase runtime,
            Action<IAndroidLogcatDevice> onSelected,
            bool includeIpOption = true)
        {
            m_Runtime = runtime;
            m_OnSelected = onSelected;
            m_IncludeIpOption = includeIpOption;
        }

        internal void OnGUI(IAndroidLogcatDevice currentDevice, params GUILayoutOption[] options)
        {
            var label = currentDevice != null
                ? currentDevice.ShortDisplayName
                : "No Device";

            var rect = GUILayoutUtility.GetRect(new GUIContent(label), EditorStyles.toolbarDropDown, options);
            if (GUI.Button(rect, new GUIContent(label, currentDevice?.DisplayName ?? "Select an Android device"), EditorStyles.toolbarDropDown))
            {
                ShowMenu(rect, currentDevice);
            }
        }

        internal void ShowMenu(Rect rect, IAndroidLogcatDevice currentDevice)
        {
            var menu = new GenericMenu();
            var deviceQuery = m_Runtime != null && m_Runtime.IsInitialized ? m_Runtime.DeviceQuery : null;

            if (deviceQuery != null)
            {
                deviceQuery.UpdateConnectedDevicesList(synchronous: false);
                bool hasAny = false;
                foreach (var kv in deviceQuery.Devices)
                {
                    var dev = kv.Value;
                    if (dev == null)
                        continue;

                    hasAny = true;
                    bool isSelected = currentDevice != null && string.Equals(currentDevice.Id, dev.Id, StringComparison.Ordinal);
                    var display = AndroidLogcatUtilities.FixSlashesForIMGUI(dev.DisplayName);
                    if (dev.State == IAndroidLogcatDevice.DeviceState.Connected)
                    {
                        menu.AddItem(new GUIContent(display), isSelected, () => SelectDevice(dev));
                    }
                    else
                    {
                        menu.AddDisabledItem(new GUIContent(display));
                    }
                }

                if (!hasAny)
                    menu.AddDisabledItem(new GUIContent("No connected devices"));
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("Device query unavailable"));
            }

            if (m_IncludeIpOption)
            {
                menu.AddSeparator(string.Empty);
                menu.AddItem(new GUIContent("Other connection options..."), false, () =>
                {
                    AndroidLogcatIPWindow.ShowWindow(m_Runtime);
                });
            }

            menu.DropDown(rect);
        }

        private void SelectDevice(IAndroidLogcatDevice device)
        {
            if (m_OnSelected != null)
                m_OnSelected(device);
            else if (m_Runtime != null && m_Runtime.IsInitialized)
                m_Runtime.DeviceQuery.SelectDevice(device);
        }
    }
}
