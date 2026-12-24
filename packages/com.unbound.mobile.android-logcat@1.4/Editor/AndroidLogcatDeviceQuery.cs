// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatRetrieveDeviceIdsResult : IAndroidLogcatTaskResult
    {
        internal class DeviceInfo
        {
            public string id;
            public IAndroidLogcatDevice.DeviceState state;
        }

        public bool notifyListeners;
        public List<DeviceInfo> deviceInfo = new List<DeviceInfo>();
    }

    internal abstract class AndroidLogcatDeviceQueryBase
    {
        private static readonly Regex kDeviceLineRegex = new Regex(@"^(?<id>\S+)\s+(?<state>\S+)$", RegexOptions.Compiled);

        protected readonly AndroidLogcatRuntimeBase m_Runtime;
        protected readonly Dictionary<string, IAndroidLogcatDevice> m_Devices = new Dictionary<string, IAndroidLogcatDevice>(StringComparer.Ordinal);
        private IAndroidLogcatDevice m_SelectedDevice;

        internal event Action<IAndroidLogcatDevice> DeviceSelected;
        internal event Action DevicesUpdated;

        protected AndroidLogcatDeviceQueryBase(AndroidLogcatRuntimeBase runtime)
        {
            m_Runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        }

        internal IReadOnlyDictionary<string, IAndroidLogcatDevice> Devices => m_Devices;
        internal IAndroidLogcatDevice SelectedDevice => m_SelectedDevice;

        internal IAndroidLogcatDevice FirstConnectedDevice
        {
            get
            {
                foreach (var kv in m_Devices)
                {
                    if (kv.Value != null && kv.Value.State == IAndroidLogcatDevice.DeviceState.Connected)
                        return kv.Value;
                }
                return null;
            }
        }

        internal IAndroidLogcatDevice GetDevice(string deviceId)
        {
            if (string.IsNullOrEmpty(deviceId))
                return null;
            return m_Devices.TryGetValue(deviceId, out var dev) ? dev : null;
        }

        internal static bool ParseDeviceInfo(string input, out string id, out IAndroidLogcatDevice.DeviceState state)
        {
            id = input;
            state = IAndroidLogcatDevice.DeviceState.Unknown;

            if (string.IsNullOrWhiteSpace(input))
                return false;

            var trimmed = input.Trim();
            var match = kDeviceLineRegex.Match(trimmed);
            if (!match.Success)
                return false;

            id = match.Groups["id"].Value;
            var stateToken = match.Groups["state"].Value;

            if (string.Equals(stateToken, "device", StringComparison.OrdinalIgnoreCase))
                state = IAndroidLogcatDevice.DeviceState.Connected;
            else if (string.Equals(stateToken, "offline", StringComparison.OrdinalIgnoreCase))
                state = IAndroidLogcatDevice.DeviceState.Disconnected;
            else if (string.Equals(stateToken, "unauthorized", StringComparison.OrdinalIgnoreCase))
                state = IAndroidLogcatDevice.DeviceState.Unauthorized;
            else
                state = IAndroidLogcatDevice.DeviceState.Unknown;

            return true;
        }

        internal void SelectDevice(IAndroidLogcatDevice device, bool notifyListeners = true)
        {
            if (ReferenceEquals(device, m_SelectedDevice))
                return;

            if (device != null && device.State != IAndroidLogcatDevice.DeviceState.Connected)
            {
                AndroidLogcatInternalLog.Log($"Cannot select device '{device.Id}' in state {device.State}; clearing selection.");
                if (m_SelectedDevice == null)
                    return;
                device = null;
            }

            if (device != null && !m_Devices.ContainsKey(device.Id))
            {
                throw new Exception($"Device '{device.Id}' is not in the known devices list.");
            }

            m_SelectedDevice = device;
            if (m_Runtime != null && m_Runtime.IsInitialized)
            {
                m_Runtime.UserSettings.LastSelectedDeviceId = device != null ? device.Id : string.Empty;
            }

            if (notifyListeners)
                DeviceSelected?.Invoke(m_SelectedDevice);
        }

        protected void IntegrateQueryDevices(IAndroidLogcatTaskResult taskResult)
        {
            var result = taskResult as AndroidLogcatRetrieveDeviceIdsResult;
            if (result == null)
                return;

            foreach (var kv in m_Devices)
                kv.Value.UpdateState(IAndroidLogcatDevice.DeviceState.Disconnected);

            if (result.deviceInfo != null)
            {
                for (int i = 0; i < result.deviceInfo.Count; i++)
                {
                    var info = result.deviceInfo[i];
                    if (info == null || string.IsNullOrEmpty(info.id))
                        continue;

                    if (!m_Devices.TryGetValue(info.id, out var device))
                    {
                        device = CreateDevice(info.id);
                        m_Devices[info.id] = device;
                    }

                    device.UpdateState(info.state);
                }
            }

            if (m_SelectedDevice != null && m_SelectedDevice.State != IAndroidLogcatDevice.DeviceState.Connected)
            {
                SelectDevice(null, notifyListeners: result.notifyListeners);
            }

            if (result.notifyListeners)
                DevicesUpdated?.Invoke();
        }

        internal abstract void UpdateConnectedDevicesList(bool synchronous);
        protected abstract IAndroidLogcatDevice CreateDevice(string deviceId);
    }

    internal class AndroidLogcatDeviceQuery : AndroidLogcatDeviceQueryBase
    {
        private const double kPollIntervalMs = 1000.0;

        private readonly AndroidBridge.ADB m_ADB;
        private DateTime m_LastUpdateUtc = DateTime.MinValue;
        private bool m_QueryInFlight;

        internal AndroidLogcatDeviceQuery(AndroidLogcatRuntimeBase runtime)
            : base(runtime)
        {
            m_ADB = AndroidBridge.ADB.GetInstance();
        }

        internal override void UpdateConnectedDevicesList(bool synchronous)
        {
            if (m_Runtime == null || !m_Runtime.IsInitialized || !m_Runtime.Dispatcher.IsRunning)
                return;

            var now = DateTime.UtcNow;
            if (!synchronous)
            {
                if (m_QueryInFlight || (now - m_LastUpdateUtc).TotalMilliseconds < kPollIntervalMs)
                    return;
            }

            m_LastUpdateUtc = now;
            m_QueryInFlight = true;

            m_Runtime.Dispatcher.Schedule(
                new AndroidLogcatTaskInput<bool> { data = true },
                QueryDevicesAsync,
                res =>
                {
                    m_QueryInFlight = false;
                    IntegrateQueryDevices(res);
                },
                synchronous);
        }

        private IAndroidLogcatTaskResult QueryDevicesAsync(IAndroidLogcatTaskInput input)
        {
            var notify = input is AndroidLogcatTaskInput<bool> typed ? typed.data : true;
            var result = new AndroidLogcatRetrieveDeviceIdsResult { notifyListeners = notify };

            try
            {
                var adb = m_ADB ?? AndroidBridge.ADB.GetInstance();
                if (adb == null)
                    return result;

                var output = adb.Run(new[] { "devices" }, "Failed to query connected Android devices.");
                if (string.IsNullOrEmpty(output))
                    return result;

                var lines = output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (ParseDeviceInfo(lines[i], out var id, out var state))
                    {
                        result.deviceInfo.Add(new AndroidLogcatRetrieveDeviceIdsResult.DeviceInfo
                        {
                            id = id,
                            state = state
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                AndroidLogcatInternalLog.Log($"Error querying connected Android devices: {ex.Message}");
            }

            return result;
        }

        protected override IAndroidLogcatDevice CreateDevice(string deviceId)
        {
            var adb = m_ADB ?? AndroidBridge.ADB.GetInstance();
            return new AndroidLogcatDevice(adb, deviceId);
        }
    }
}
