using System;
using UnityEditor.Build.Pipeline.Utilities;

internal static class HashingHelpers
{
    public static RawHash HashString(string value)
    {
        return HashingMethods.Calculate(value ?? string.Empty);
    }
}
