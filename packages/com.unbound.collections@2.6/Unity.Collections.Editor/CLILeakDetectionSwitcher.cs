using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

internal static class CLILeakDetectionSwitcher
{
    internal static void ApplyFromCommandLine()
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], "-native-leak-detection", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                if (Enum.TryParse<NativeLeakDetectionMode>(args[i + 1], true, out var mode))
                    UnsafeUtility.SetLeakDetectionMode(mode);
            }
        }
    }
}
