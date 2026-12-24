// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;

namespace UnityEditor.Recorder.Encoder
{
    internal static class EncoderTypeUtilities
    {
        private static List<Type> s_EncoderSettingsTypes;

        public static IReadOnlyList<Type> GetEncoderSettingsTypes()
        {
            if (s_EncoderSettingsTypes != null)
                return s_EncoderSettingsTypes;

            s_EncoderSettingsTypes = new List<Type>();
            var types = TypeCache.GetTypesDerivedFrom<IEncoderSettings>();
            for (int i = 0; i < types.Count; i++)
            {
                var t = types[i];
                if (t == null || t.IsAbstract || t.IsInterface)
                    continue;
                if (t.GetCustomAttribute<EncoderSettingsAttribute>(false) != null)
                    s_EncoderSettingsTypes.Add(t);
            }
            return s_EncoderSettingsTypes;
        }

        public static IEncoder CreateEncoder(IEncoderSettings settings)
        {
            if (settings == null)
                return null;

            var attr = settings.GetType().GetCustomAttribute<EncoderSettingsAttribute>(false);
            if (attr == null || attr.encoderType == null)
                return null;

            return Activator.CreateInstance(attr.encoderType) as IEncoder;
        }

        public static string GetDisplayName(Type encoderSettingsType)
        {
            if (encoderSettingsType == null)
                return string.Empty;

            var attr = encoderSettingsType.GetCustomAttribute<DisplayNameAttribute>(false);
            return attr != null && !string.IsNullOrEmpty(attr.DisplayName) ? attr.DisplayName : encoderSettingsType.Name;
        }
    }
}
