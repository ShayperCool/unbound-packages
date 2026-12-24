using System;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Utilities
{
    public static class BuildLogger
    {
        public static void Log(object msg)
        {
            Debug.Log(msg);
        }

        public static void Log(string msg)
        {
            Debug.Log(msg);
        }

        public static void Log(string msg, params object[] attrs)
        {
            Debug.LogFormat(msg, attrs);
        }

        public static void LogWarning(object msg)
        {
            Debug.LogWarning(msg);
        }

        public static void LogWarning(string msg)
        {
            Debug.LogWarning(msg);
        }

        public static void LogWarning(string msg, params object[] attrs)
        {
            Debug.LogWarningFormat(msg, attrs);
        }

        public static void LogError(object msg)
        {
            Debug.LogError(msg);
        }

        public static void LogError(string msg)
        {
            Debug.LogError(msg);
        }

        public static void LogError(string msg, params object[] attrs)
        {
            Debug.LogErrorFormat(msg, attrs);
        }

        public static void LogException(Exception e)
        {
            Debug.LogException(e);
        }

        public static void LogCache(string msg, params object[] attrs)
        {
            if (ScriptableBuildPipeline.logCacheMiss)
                Debug.LogFormat(msg, attrs);
        }

        public static void LogCacheWarning(string msg, params object[] attrs)
        {
            if (ScriptableBuildPipeline.logCacheMiss)
                Debug.LogWarningFormat(msg, attrs);
        }
    }
}
