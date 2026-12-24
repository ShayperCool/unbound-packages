using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEditor;

internal static class JobsMenu
{
    private const string k_MenuLeakDisabled = "Jobs/Leak Detection/Off";
    private const string k_MenuLeakEnabled = "Jobs/Leak Detection/Enabled";
    private const string k_MenuLeakFull = "Jobs/Leak Detection/Enabled With Stack Trace";

    [MenuItem(k_MenuLeakDisabled, false)]
    private static void DisableLeakDetection() => UnsafeUtility.SetLeakDetectionMode(NativeLeakDetectionMode.Disabled);

    [MenuItem(k_MenuLeakDisabled, true)]
    private static bool ValidateDisableLeakDetection()
    {
        Menu.SetChecked(k_MenuLeakDisabled, UnsafeUtility.GetLeakDetectionMode() == NativeLeakDetectionMode.Disabled);
        return true;
    }

    [MenuItem(k_MenuLeakEnabled, false)]
    private static void EnableLeakDetection() => UnsafeUtility.SetLeakDetectionMode(NativeLeakDetectionMode.Enabled);

    [MenuItem(k_MenuLeakEnabled, true)]
    private static bool ValidateEnableLeakDetection()
    {
        Menu.SetChecked(k_MenuLeakEnabled, UnsafeUtility.GetLeakDetectionMode() == NativeLeakDetectionMode.Enabled);
        return true;
    }

    [MenuItem(k_MenuLeakFull, false)]
    private static void EnableLeakDetectionWithStackTrace() => UnsafeUtility.SetLeakDetectionMode(NativeLeakDetectionMode.EnabledWithStackTrace);

    [MenuItem(k_MenuLeakFull, true)]
    private static bool ValidateEnableLeakDetectionWithStackTrace()
    {
        Menu.SetChecked(k_MenuLeakFull, UnsafeUtility.GetLeakDetectionMode() == NativeLeakDetectionMode.EnabledWithStackTrace);
        return true;
    }
}
