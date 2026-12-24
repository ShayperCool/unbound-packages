// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEditor.Presets;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal static class PresetHelper
    {
        public static Preset CreatePreset(Object target)
        {
            return target != null ? new Preset(target) : null;
        }

        public static bool ApplyPreset(Preset preset, Object target)
        {
            return preset != null && target != null && preset.ApplyTo(target);
        }

        public static string GetTargetFullTypeName(Preset preset)
        {
            return preset != null ? preset.GetTargetFullTypeName() : string.Empty;
        }
    }
}
