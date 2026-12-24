// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal static class EnumHelper
    {
        public static int GetMaskedIndexFromEnumValue<T>(int enumValue, int mask) where T : Enum
        {
            var values = (int[])Enum.GetValues(typeof(T));
            int maskedIndex = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if ((values[i] & mask) == 0)
                    continue;
                if (values[i] == enumValue)
                    return maskedIndex;
                maskedIndex++;
            }
            return 0;
        }

        public static int GetEnumValueFromMaskedIndex<T>(int maskedIndex, int mask) where T : Enum
        {
            var values = (int[])Enum.GetValues(typeof(T));
            int current = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if ((values[i] & mask) == 0)
                    continue;
                if (current == maskedIndex)
                    return values[i];
                current++;
            }
            return values.Length > 0 ? values[0] : 0;
        }

        public static string[] MaskOutEnumNames<T>(int mask) where T : Enum
        {
            var values = (int[])Enum.GetValues(typeof(T));
            var names = Enum.GetNames(typeof(T));
            int count = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if ((values[i] & mask) != 0)
                    count++;
            }
            var result = new string[count];
            int idx = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if ((values[i] & mask) != 0)
                    result[idx++] = ObjectNames.NicifyVariableName(names[i]);
            }
            return result;
        }
    }
}
