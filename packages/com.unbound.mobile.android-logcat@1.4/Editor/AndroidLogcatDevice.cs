// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal abstract class IAndroidLogcatDevice
    {
        internal enum DeviceConnectionType
        {
            USB = 0,
            Network = 1
        }

        internal enum DeviceState
        {
            Connected = 0,
            Disconnected = 1,
            Unauthorized = 2,
            Unknown = 3
        }

        internal static readonly Version kAndroidVersion70 = new Version(7, 0);

        private static readonly Regex kNetworkIdRegex = new Regex(@"^.*:\d{1,5}$", RegexOptions.Compiled);
        private static readonly Regex kPhysicalSizeRegex = new Regex(@"Physical size:\s*(?<w>\d+)x(?<h>\d+)", RegexOptions.Compiled);
        private static readonly Regex kOverrideSizeRegex = new Regex(@"Override size:\s*(?<w>\d+)x(?<h>\d+)", RegexOptions.Compiled);

        private DeviceState m_State = DeviceState.Unknown;
        private readonly IAndroidLogcatActivityManager m_ActivityManager;

        protected IAndroidLogcatDevice(IAndroidLogcatActivityManager activityManager)
        {
            m_ActivityManager = activityManager;
        }

        internal abstract int APILevel { get; }
        internal abstract string Manufacturer { get; }
        internal abstract string Model { get; }
        internal abstract Version OSVersion { get; }
        internal abstract string ABI { get; }
        internal abstract string Id { get; }
        internal abstract string DisplayName { get; }
        internal abstract string ShortDisplayName { get; }

        internal DeviceState State => m_State;
        internal IAndroidLogcatActivityManager ActivityManager => m_ActivityManager;

        internal DeviceConnectionType ConnectionType =>
            !string.IsNullOrEmpty(Id) && kNetworkIdRegex.IsMatch(Id)
                ? DeviceConnectionType.Network
                : DeviceConnectionType.USB;

        internal bool SupportsFilteringByPid => OSVersion >= kAndroidVersion70;
        internal bool SupportYearFormat => OSVersion >= kAndroidVersion70;

        internal virtual void UpdateState(DeviceState state)
        {
            m_State = state;
        }

        internal abstract void QueryDisplaySize(out Vector2 displaySize, out Vector2? overridenDisplaySize);

        protected abstract string GetTagPriorityAsString(string tag);
        protected abstract void SetTagPriorityAsString(string tag, string priority);

        internal Priority GetTagPriority(string tag)
        {
            if (string.IsNullOrEmpty(tag))
                return Priority.Verbose;

            var raw = GetTagPriorityAsString(tag);
            if (string.IsNullOrWhiteSpace(raw))
                return Priority.Verbose;

            var trimmed = raw.Trim();
            if (trimmed.Length == 1)
            {
                switch (char.ToUpperInvariant(trimmed[0]))
                {
                    case 'V': return Priority.Verbose;
                    case 'D': return Priority.Debug;
                    case 'I': return Priority.Info;
                    case 'W': return Priority.Warn;
                    case 'E': return Priority.Error;
                    case 'F': return Priority.Fatal;
                    default: return Priority.Verbose;
                }
            }

            if (Enum.TryParse(trimmed, ignoreCase: true, out Priority parsed))
                return parsed;

            if (string.Equals(trimmed, "ASSERT", StringComparison.OrdinalIgnoreCase))
                return Priority.Fatal;

            return Priority.Verbose;
        }

        internal void SetTagPriority(string tag, Priority priority)
        {
            if (string.IsNullOrEmpty(tag))
                return;

            string propValue;
            switch (priority)
            {
                case Priority.Verbose: propValue = "V"; break;
                case Priority.Debug: propValue = "D"; break;
                case Priority.Info: propValue = "I"; break;
                case Priority.Warn: propValue = "W"; break;
                case Priority.Error: propValue = "E"; break;
                case Priority.Fatal: propValue = "F"; break;
                default: propValue = "V"; break;
            }

            SetTagPriorityAsString(tag, propValue);
        }

        protected static void ParseDisplaySize(string input, out Vector2 displaySize, out Vector2? overridenDisplaySize)
        {
            displaySize = Vector2.zero;
            overridenDisplaySize = null;

            if (string.IsNullOrEmpty(input))
                return;

            var physMatch = kPhysicalSizeRegex.Match(input);
            if (physMatch.Success &&
                int.TryParse(physMatch.Groups["w"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int pw) &&
                int.TryParse(physMatch.Groups["h"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int ph))
            {
                displaySize = new Vector2(pw, ph);
            }

            var overMatch = kOverrideSizeRegex.Match(input);
            if (overMatch.Success &&
                int.TryParse(overMatch.Groups["w"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int ow) &&
                int.TryParse(overMatch.Groups["h"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int oh))
            {
                overridenDisplaySize = new Vector2(ow, oh);
            }
        }
    }

    internal class AndroidLogcatDevice : IAndroidLogcatDevice
    {
        private readonly AndroidBridge.ADB m_ADB;
        private readonly string m_Id;
        private int m_APILevel;
        private string m_Manufacturer = string.Empty;
        private string m_Model = string.Empty;
        private Version m_OSVersion = new Version(0, 0);
        private string m_ABI = string.Empty;
        private bool m_PropertiesLoaded;

        internal AndroidLogcatDevice(AndroidBridge.ADB adb, string deviceId)
            : base(new AndroidLogcatActivityManager(adb, deviceId))
        {
            m_ADB = adb;
            m_Id = deviceId ?? string.Empty;
        }

        internal override void UpdateState(DeviceState state)
        {
            base.UpdateState(state);
            if (state == DeviceState.Connected && !m_PropertiesLoaded)
                RefreshProperties();
        }

        internal void RefreshProperties()
        {
            if (m_ADB == null || string.IsNullOrEmpty(m_Id))
                return;

            try
            {
                var bridgeDevice = new AndroidBridge.AndroidDevice(m_ADB, m_Id);
                var props = bridgeDevice.Properties;
                if (props == null)
                    return;

                var sdkStr = props["ro.build.version.sdk"];
                int.TryParse(sdkStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out m_APILevel);
                m_Manufacturer = props["ro.product.manufacturer"] ?? string.Empty;
                m_Model = props["ro.product.model"] ?? string.Empty;
                m_OSVersion = AndroidLogcatUtilities.ParseVersion(props["ro.build.version.release"]);
                m_ABI = props["ro.product.cpu.abi"] ?? string.Empty;
                m_PropertiesLoaded =
                    m_APILevel > 0 ||
                    m_OSVersion.Major > 0 ||
                    !string.IsNullOrEmpty(m_Model) ||
                    !string.IsNullOrEmpty(m_Manufacturer);
            }
            catch (Exception ex)
            {
                AndroidLogcatInternalLog.Log($"Failed to query properties for device '{m_Id}': {ex.Message}");
            }
        }

        internal override int APILevel => m_APILevel;
        internal override string Manufacturer => m_Manufacturer;
        internal override string Model => m_Model;
        internal override Version OSVersion => m_OSVersion;
        internal override string ABI => m_ABI;
        internal override string Id => m_Id;

        internal override string DisplayName
        {
            get
            {
                if (State == DeviceState.Connected && m_PropertiesLoaded)
                    return $"{Manufacturer} {Model} (version: {OSVersion}, abi: {ABI}, sdk: {APILevel}, id: {Id})";
                return $"{Id} ({State})";
            }
        }

        internal override string ShortDisplayName
        {
            get
            {
                var baseName = Manufacturer.Length > 0 ? $"{Manufacturer} {Model} ({Id})" : Id;
                return State == DeviceState.Connected ? baseName : $"{baseName} ({State})";
            }
        }

        internal override void QueryDisplaySize(out Vector2 displaySize, out Vector2? overridenDisplaySize)
        {
            if (m_ADB == null || string.IsNullOrEmpty(m_Id))
            {
                displaySize = Vector2.zero;
                overridenDisplaySize = null;
                return;
            }

            var output = m_ADB.Run(
                new[] { "-s", m_Id, "shell", "wm", "size" },
                $"Failed to query display size for '{m_Id}'");
            ParseDisplaySize(output, out displaySize, out overridenDisplaySize);
        }

        protected override string GetTagPriorityAsString(string tag)
        {
            if (m_ADB == null || string.IsNullOrEmpty(m_Id))
                return string.Empty;

            return m_ADB.Run(
                new[] { "-s", m_Id, "shell", "getprop", "log.tag." + tag },
                $"Failed to read log.tag.{tag}") ?? string.Empty;
        }

        protected override void SetTagPriorityAsString(string tag, string priority)
        {
            if (m_ADB == null || string.IsNullOrEmpty(m_Id))
                return;

            m_ADB.Run(
                new[] { "-s", m_Id, "shell", "setprop", "log.tag." + tag, priority },
                $"Failed to set log.tag.{tag} to {priority}");
        }

        internal void SendKeyAsync(AndroidLogcatDispatcher dispatcher, AndroidKeyCode keyCode, bool longPress = false, bool synchronous = false)
        {
            if (dispatcher == null || m_ADB == null || string.IsNullOrEmpty(m_Id))
                return;

            dispatcher.Schedule(
                new AndroidLogcatTaskInput<AndroidKeyCode, bool> { data1 = keyCode, data2 = longPress },
                input =>
                {
                    var typed = (AndroidLogcatTaskInput<AndroidKeyCode, bool>)input;
                    SendKey(typed.data1, typed.data2);
                    return null;
                },
                synchronous);
        }

        internal void SendKey(AndroidKeyCode keyCode, bool longPress = false)
        {
            if (m_ADB == null || string.IsNullOrEmpty(m_Id))
                return;

            var codeStr = ((int)keyCode).ToString(CultureInfo.InvariantCulture);
            var args = longPress
                ? new[] { "-s", m_Id, "shell", "input", "keyevent", "--longpress", codeStr }
                : new[] { "-s", m_Id, "shell", "input", "keyevent", codeStr };
            m_ADB.Run(args, $"Failed to send keyevent {keyCode}");
        }

        internal void SendTextAsync(AndroidLogcatDispatcher dispatcher, string text, bool synchronous = false)
        {
            if (dispatcher == null || m_ADB == null || string.IsNullOrEmpty(m_Id) || string.IsNullOrEmpty(text))
                return;

            dispatcher.Schedule(
                new AndroidLogcatTaskInput<string> { data = text },
                input =>
                {
                    var typed = (AndroidLogcatTaskInput<string>)input;
                    SendText(typed.data);
                    return null;
                },
                synchronous);
        }

        internal void SendText(string text)
        {
            if (m_ADB == null || string.IsNullOrEmpty(m_Id) || string.IsNullOrEmpty(text))
                return;

            var normalized = text.Replace("\r\n", "\n");
            var chunks = SplitStringForSendText(normalized, new[] { "%s", "\n" });
            for (int i = 0; i < chunks.Length; i++)
            {
                var chunk = chunks[i];
                if (chunk == "\n")
                {
                    SendKey(AndroidKeyCode.ENTER, false);
                }
                else if (chunk == "%s")
                {
                    SendRawTextToken("%");
                    SendRawTextToken("s");
                }
                else if (chunk.Length > 0)
                {
                    SendRawTextToken(EscapeForAdbInputText(chunk));
                }
            }
        }

        private void SendRawTextToken(string escapedToken)
        {
            m_ADB.Run(
                new[] { "-s", m_Id, "shell", "input", "text", $"'{escapedToken}'" },
                "Failed to send text input");
        }

        internal static string EscapeForAdbInputText(string chunk)
        {
            if (string.IsNullOrEmpty(chunk))
                return string.Empty;

            var sb = new StringBuilder(chunk.Length + 8);
            for (int i = 0; i < chunk.Length; i++)
            {
                char c = chunk[i];
                if (c == ' ')
                    sb.Append("%s");
                else if (c == '\'')
                    sb.Append("'\\''");
                else if (c == '"')
                    sb.Append("\\\"");
                else
                    sb.Append(c);
            }

            return sb.ToString();
        }

        internal static string[] SplitStringForSendText(string input, string[] separators)
        {
            if (string.IsNullOrEmpty(input))
                return Array.Empty<string>();

            if (separators == null || separators.Length == 0)
                return new[] { input };

            var result = new List<string>();
            int pos = 0;
            int len = input.Length;

            while (pos < len)
            {
                int bestIdx = -1;
                string bestSep = null;

                for (int s = 0; s < separators.Length; s++)
                {
                    var sep = separators[s];
                    if (string.IsNullOrEmpty(sep))
                        continue;

                    int idx = input.IndexOf(sep, pos, StringComparison.Ordinal);
                    if (idx >= 0 && (bestIdx < 0 || idx < bestIdx))
                    {
                        bestIdx = idx;
                        bestSep = sep;
                    }
                }

                if (bestIdx < 0)
                {
                    result.Add(input.Substring(pos));
                    break;
                }

                if (bestIdx > pos)
                    result.Add(input.Substring(pos, bestIdx - pos));

                result.Add(bestSep);
                pos = bestIdx + bestSep.Length;
            }

            return result.ToArray();
        }

        internal string UninstallPackage(string packageName)
        {
            if (m_ADB == null || string.IsNullOrEmpty(m_Id) || string.IsNullOrEmpty(packageName))
                return string.Empty;

            return m_ADB.Run(
                new[] { "-s", m_Id, "uninstall", packageName },
                $"Failed to uninstall package '{packageName}'");
        }

        internal string KillProcess(string packageName, int processId, PosixSignal signal = PosixSignal.None)
        {
            if (m_ADB == null || string.IsNullOrEmpty(m_Id) || string.IsNullOrEmpty(packageName) || processId <= 0)
                return string.Empty;

            var pidStr = processId.ToString(CultureInfo.InvariantCulture);
            if (signal == PosixSignal.None)
            {
                return m_ADB.Run(
                    new[] { "-s", m_Id, "shell", "run-as", packageName, "kill", pidStr },
                    $"Failed to kill process {processId}");
            }

            return m_ADB.Run(
                new[] { "-s", m_Id, "shell", "run-as", packageName, "kill", "-s", signal.ToString(), pidStr },
                $"Failed to kill process {processId} with {signal}");
        }
    }
}
