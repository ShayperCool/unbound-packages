// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;

namespace Unity.Burst.Editor
{
    internal static class BurstMenu
    {
        private const string EnableCompilationMenu = "Jobs/Burst/Enable Compilation";
        private const string SafetyChecksMenu = "Jobs/Burst/Safety Checks/On";
        private const string SyncCompilationMenu = "Jobs/Burst/Synchronous Compilation";
        private const string NativeDebugMenu = "Jobs/Burst/Native Debug Mode Compilation";
        private const string OpenInspectorMenu = "Jobs/Burst/Open Inspector...";

        [MenuItem(EnableCompilationMenu)]
        private static void ToggleEnableCompilation()
        {
            BurstCompiler.Options.EnableBurstCompilation = !BurstCompiler.Options.EnableBurstCompilation;
        }

        [MenuItem(SafetyChecksMenu)]
        private static void ToggleSafetyChecks()
        {
            BurstCompiler.Options.EnableBurstSafetyChecks = !BurstCompiler.Options.EnableBurstSafetyChecks;
        }

        [MenuItem(SyncCompilationMenu)]
        private static void ToggleSyncCompilation()
        {
            BurstCompiler.Options.EnableBurstCompileSynchronously = !BurstCompiler.Options.EnableBurstCompileSynchronously;
        }

        [MenuItem(NativeDebugMenu)]
        private static void ToggleNativeDebug()
        {
            BurstCompiler.Options.EnableBurstDebug = !BurstCompiler.Options.EnableBurstDebug;
        }

        [MenuItem(OpenInspectorMenu)]
        private static void OpenInspector()
        {
            BurstInspectorGUI.OpenWindow();
        }
    }
}
