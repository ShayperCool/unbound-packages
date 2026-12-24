// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEditor.Polybrush
{
    internal static class PolyDebug
    {
        internal static bool verboseLogging { get; set; }

        internal static void Log(string message)
        {
            if (verboseLogging)
                UnityEngine.Debug.Log($"[Polybrush] {message}");
        }

        internal static void LogWarning(string message)
        {
            UnityEngine.Debug.LogWarning($"[Polybrush] {message}");
        }

        internal static void LogError(string message)
        {
            UnityEngine.Debug.LogError($"[Polybrush] {message}");
        }
    }
}
