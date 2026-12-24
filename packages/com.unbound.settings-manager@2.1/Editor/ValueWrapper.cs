// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using UnityEngine;

namespace UnityEditor.SettingsManagement
{
    /// <summary>
    /// Serializable wrapper used to round-trip arbitrary Unity-serializable values through <see cref="EditorJsonUtility"/>.
    /// </summary>
    [Serializable]
    internal sealed class ValueWrapper<T>
    {
        [SerializeField]
        T m_Value;

        static ValueWrapper<T> s_Scratch;
        static bool s_InUse;

        static ValueWrapper<T> Acquire(out bool isScratch)
        {
            if (!s_InUse)
            {
                s_InUse = true;
                isScratch = true;
                if (s_Scratch == null)
                    s_Scratch = new ValueWrapper<T>();
                return s_Scratch;
            }

            isScratch = false;
            return new ValueWrapper<T>();
        }

        static void Release(ValueWrapper<T> wrapper, bool isScratch)
        {
            wrapper.m_Value = default(T);
            if (isScratch)
                s_InUse = false;
        }

        public static string Serialize(T value, bool prettyPrint = false)
        {
            var wrapper = Acquire(out bool isScratch);
            try
            {
                wrapper.m_Value = value;
                return EditorJsonUtility.ToJson(wrapper, prettyPrint);
            }
            finally
            {
                Release(wrapper, isScratch);
            }
        }

        public static T Deserialize(string json)
        {
            var wrapper = Acquire(out bool isScratch);
            try
            {
                wrapper.m_Value = default(T);
                EditorJsonUtility.FromJsonOverwrite(json, wrapper);
                return wrapper.m_Value;
            }
            finally
            {
                Release(wrapper, isScratch);
            }
        }

        public static T DeepCopy(T value)
        {
            if (value == null || typeof(T).IsValueType || typeof(T) == typeof(string))
                return value;

            return Deserialize(Serialize(value));
        }
    }
}
