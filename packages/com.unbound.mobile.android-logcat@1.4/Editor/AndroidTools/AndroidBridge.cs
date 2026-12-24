// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Reflection;
using UnityEditor;

namespace Unity.Android.Logcat
{
    internal static class AndroidBridge
    {
        internal enum ExtensionState
        {
            Undefined = 0,
            Unavalaible = 1,
            Available = 2
        }

        private const string kWarningIssuedKey = "kAndroidLogcatWarningIssued";
        private const string kAndroidExtensionsAssemblyName = "UnityEditor.Android.Extensions";

        private static ExtensionState s_ExtensionState = ExtensionState.Undefined;
        private static Assembly s_AndroidExtensionsAssembly;

        internal static bool AndroidExtensionsInstalled
        {
            get
            {
                if (s_ExtensionState == ExtensionState.Undefined)
                    ResolveAndroidExtensions();
                return s_ExtensionState == ExtensionState.Available;
            }
        }

        internal static void ResetCacheForTesting()
        {
            s_ExtensionState = ExtensionState.Undefined;
            s_AndroidExtensionsAssembly = null;
        }

        private static void ResolveAndroidExtensions()
        {
            Assembly[] assemblies;
#if UNITY_6000_5_OR_NEWER
            assemblies = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies();
#else
            assemblies = AppDomain.CurrentDomain.GetAssemblies();
#endif

            for (int i = 0; i < assemblies.Length; i++)
            {
                var asm = assemblies[i];
                if (asm == null)
                    continue;
                var name = asm.GetName().Name;
                if (string.Equals(name, kAndroidExtensionsAssemblyName, StringComparison.Ordinal))
                {
                    s_AndroidExtensionsAssembly = asm;
                    s_ExtensionState = ExtensionState.Available;
                    return;
                }
            }

            s_ExtensionState = ExtensionState.Unavalaible;
            if (!SessionState.GetBool(kWarningIssuedKey, false))
            {
                SessionState.SetBool(kWarningIssuedKey, true);
                AndroidLogcatInternalLog.Log("Android extensions assembly ('UnityEditor.Android.Extensions') is not loaded.");
            }
        }

        private static Type GetExtensionType(string fullName)
        {
            if (!AndroidExtensionsInstalled || s_AndroidExtensionsAssembly == null)
                return null;
            return s_AndroidExtensionsAssembly.GetType(fullName, throwOnError: false);
        }

        internal class ADB
        {
            private readonly object m_Instance;
            private readonly MethodInfo m_GetADBPathMethod;
            private readonly MethodInfo m_RunMethod;
            private readonly string m_FallbackAdbPath;

            internal ADB(object nativeInstance, Type adbType)
            {
                m_Instance = nativeInstance;
                if (adbType != null)
                {
                    m_GetADBPathMethod = adbType.GetMethod("GetADBPath", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    m_RunMethod = adbType.GetMethod("Run", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(string[]), typeof(string) }, null);
                }
            }

            internal ADB(string fallbackAdbPath)
            {
                m_FallbackAdbPath = fallbackAdbPath;
            }

            internal static ADB GetInstance()
            {
                var adbType = GetExtensionType("UnityEditor.Android.ADB");
                if (adbType != null)
                {
                    var getInstance = adbType.GetMethod("GetInstance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    if (getInstance != null)
                    {
                        var nativeInstance = getInstance.Invoke(null, null);
                        if (nativeInstance != null)
                            return new ADB(nativeInstance, adbType);
                    }
                }

                var sdkRoot = AndroidExternalToolsSettings.sdkRootPath;
                if (!string.IsNullOrEmpty(sdkRoot))
                {
                    var exeName = Environment.OSVersion.Platform == PlatformID.Win32NT ? "adb.exe" : "adb";
                    var candidate = Paths.Combine(sdkRoot, "platform-tools", exeName);
                    if (System.IO.File.Exists(candidate))
                        return new ADB(candidate);
                }

                return null;
            }

            internal virtual string GetADBPath()
            {
                if (m_Instance != null && m_GetADBPathMethod != null)
                {
                    var path = m_GetADBPathMethod.Invoke(m_Instance, null) as string;
                    if (!string.IsNullOrEmpty(path))
                        return path;
                }

                return m_FallbackAdbPath ?? string.Empty;
            }

            internal virtual string Run(string[] command, string errorMsg)
            {
                if (m_Instance != null && m_RunMethod != null)
                {
                    return m_RunMethod.Invoke(m_Instance, new object[] { command, errorMsg }) as string ?? string.Empty;
                }

                var adbPath = GetADBPath();
                if (string.IsNullOrEmpty(adbPath))
                    return string.Empty;

                var args = BuildCommandLine(command);
                var result = Shell.RunProcess(adbPath, args);
                if (!result.Succeeded && !string.IsNullOrEmpty(errorMsg))
                    AndroidLogcatInternalLog.Log($"{errorMsg}: {result.StdErr}");
                return string.IsNullOrEmpty(result.StdOut) ? result.StdErr : result.StdOut;
            }

            internal object RawInstance => m_Instance;

            private static string BuildCommandLine(string[] args)
            {
                if (args == null || args.Length == 0)
                    return string.Empty;

                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < args.Length; i++)
                {
                    if (i > 0)
                        sb.Append(' ');
                    var arg = args[i] ?? string.Empty;
                    if (arg.IndexOf(' ') >= 0 || arg.IndexOf('\t') >= 0 || arg.Length == 0)
                        sb.Append('"').Append(arg.Replace("\"", "\\\"")).Append('"');
                    else
                        sb.Append(arg);
                }

                return sb.ToString();
            }
        }

        internal class AndroidDeviceProperties
        {
            private readonly object m_PropertiesInstance;
            private readonly PropertyInfo m_IndexerProperty;
            private readonly ADB m_FallbackAdb;
            private readonly string m_FallbackDeviceId;

            internal AndroidDeviceProperties(object propertiesInstance)
            {
                m_PropertiesInstance = propertiesInstance;
                if (propertiesInstance != null)
                {
                    m_IndexerProperty = propertiesInstance.GetType().GetProperty("Item", new[] { typeof(string) });
                }
            }

            internal AndroidDeviceProperties(ADB fallbackAdb, string deviceId)
            {
                m_FallbackAdb = fallbackAdb;
                m_FallbackDeviceId = deviceId;
            }

            internal string this[string key]
            {
                get
                {
                    if (string.IsNullOrEmpty(key))
                        return string.Empty;

                    if (m_PropertiesInstance != null && m_IndexerProperty != null)
                    {
                        try
                        {
                            return m_IndexerProperty.GetValue(m_PropertiesInstance, new object[] { key }) as string ?? string.Empty;
                        }
                        catch (Exception ex)
                        {
                            AndroidLogcatInternalLog.Log($"Failed to read device property '{key}': {ex.Message}");
                            return string.Empty;
                        }
                    }

                    if (m_FallbackAdb != null && !string.IsNullOrEmpty(m_FallbackDeviceId))
                    {
                        var output = m_FallbackAdb.Run(
                            new[] { "-s", m_FallbackDeviceId, "shell", "getprop", key },
                            $"Failed to query getprop {key}");
                        return output != null ? output.Trim() : string.Empty;
                    }

                    return string.Empty;
                }
            }
        }

        internal class AndroidDevice
        {
            private readonly object m_DeviceInstance;
            private readonly AndroidDeviceProperties m_Properties;

            internal AndroidDevice(ADB adb, string deviceId)
            {
                if (adb != null && adb.RawInstance != null)
                {
                    var deviceType = GetExtensionType("UnityEditor.Android.AndroidDevice");
                    if (deviceType != null)
                    {
                        var adbType = adb.RawInstance.GetType();
                        var ctor = deviceType.GetConstructor(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { adbType, typeof(string) }, null);
                        if (ctor != null)
                        {
                            m_DeviceInstance = ctor.Invoke(new object[] { adb.RawInstance, deviceId });
                            var propsProp = deviceType.GetProperty("Properties", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                            var propsObj = propsProp != null ? propsProp.GetValue(m_DeviceInstance) : null;
                            m_Properties = new AndroidDeviceProperties(propsObj);
                            return;
                        }
                    }
                }

                m_Properties = new AndroidDeviceProperties(adb, deviceId);
            }

            internal AndroidDeviceProperties Properties => m_Properties;
        }

        internal static class AndroidExternalToolsSettings
        {
            private static string s_FallbackNdkRoot = string.Empty;
            private static string s_FallbackSdkRoot = string.Empty;

            private static PropertyInfo GetStaticProperty(string name)
            {
                var settingsType = GetExtensionType("UnityEditor.Android.AndroidExternalToolsSettings");
                return settingsType?.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            }

            internal static string ndkRootPath
            {
                get
                {
                    var prop = GetStaticProperty("ndkRootPath");
                    if (prop != null)
                        return prop.GetValue(null) as string ?? string.Empty;
                    if (!string.IsNullOrEmpty(s_FallbackNdkRoot))
                        return s_FallbackNdkRoot;
                    return Environment.GetEnvironmentVariable("ANDROID_NDK_ROOT")
                        ?? Environment.GetEnvironmentVariable("ANDROID_NDK_HOME")
                        ?? string.Empty;
                }
                set
                {
                    var prop = GetStaticProperty("ndkRootPath");
                    if (prop != null && prop.CanWrite)
                        prop.SetValue(null, value);
                    else
                        s_FallbackNdkRoot = value ?? string.Empty;
                }
            }

            internal static string sdkRootPath
            {
                get
                {
                    var prop = GetStaticProperty("sdkRootPath");
                    if (prop != null)
                        return prop.GetValue(null) as string ?? string.Empty;
                    if (!string.IsNullOrEmpty(s_FallbackSdkRoot))
                        return s_FallbackSdkRoot;
                    return Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT")
                        ?? Environment.GetEnvironmentVariable("ANDROID_HOME")
                        ?? string.Empty;
                }
                set
                {
                    var prop = GetStaticProperty("sdkRootPath");
                    if (prop != null && prop.CanWrite)
                        prop.SetValue(null, value);
                    else
                        s_FallbackSdkRoot = value ?? string.Empty;
                }
            }
        }
    }
}
