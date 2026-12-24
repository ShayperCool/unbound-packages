// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using Unity.Profiling.Memory;
using UnityEditor;
using UnityEngine;

namespace Unity.MemoryProfiler.Editor
{
    internal enum CopySelectedItemTitleOption
    {
        FullTitle = 0,
        NameOnly = 1,
        TypeOnly = 2
    }

    /// <summary>
    /// Centralized EditorPrefs and SessionState accessors matching the Memory Profiler 1.1 preference contract.
    /// </summary>
    internal static class MemoryProfilerSettings
    {
        public const string DefaultMemorySnapshotStoragePath = "./MemoryCaptures";

        public const string MemorySnapshotStoragePathKey = "Unity.MemoryProfiler.Editor.MemorySnapshotStoragePath";
        public const string MemoryProfilerPackageOverridesMemoryModuleUIKey = "Unity.MemoryProfiler.Editor.MemoryProfilerPackageOverridesMemoryModuleUI";
        public const string MemoryProfilerTruncateTypesKey = "Unity.MemoryProfiler.Editor.MemoryProfilerTruncateTypes";
        public const string MemoryProfilerClickableCallStacksKey = "Unity.MemoryProfiler.Editor.MemoryProfilerClickableCallStacks";
        public const string MemoryProfilerAddressInCallStacksKey = "Unity.MemoryProfiler.Editor.MemoryProfilerAddressInCallStacks";
        public const string DefaultCopySelectedItemTitleOptionKey = "Unity.MemoryProfiler.Editor.DefaultCopySelectedItemTitleOption";
        public const string ShowReservedMemoryBreakdownKey = "Unity.MemoryProfiler.Editor.ShowReservedMemoryBreakdown";
        public const string ShowMemoryMapViewKey = "Unity.MemoryProfiler.Editor.ShowMemoryMapView";
        public const string EnableRootsAndImpactKey = "Unity.MemoryProfiler.Editor.EnableRootsAndImpact";
        public const string ConsiderAllPointerSizedFieldsKey = "Unity.MemoryProfiler.Editor.ConsiderAllPointerSizedFieldsAsPotentialPointersAtNativeAllocations";
        public const string SnapshotCaptureFlagsKey = "Unity.MemoryProfiler.Editor.MemoryProfilerSnapshotCaptureFlags.v2";
        public const string CaptureWithScreenshotKey = "Unity.MemoryProfiler.Editor.MemoryProfilerSnapshotCaptureWithScreenshot";
        public const string GCCollectWhenCapturingEditorKey = "Unity.MemoryProfiler.Editor.MemoryProfilerSnapshotGCCollectWhenCapturingEditor";
        public const string CloseSnapshotsWhenCapturingEditorKey = "Unity.MemoryProfiler.Editor.MemoryProfilerCloseSnapshotsWhenCapturingEditor";
        public const string ReferenceSectionVisibilityKey = "Unity.MemoryProfiler.Editor.MemoryProfilerObjectDetailsReferenceSectionVisibility";
        public const string ReferenceSectionSizeKey = "Unity.MemoryProfiler.Editor.MemoryProfilerObjectDetailsReferenceSectionSize";
        public const string HeapWarningPopupKey = "Unity.MemoryProfiler.HeapWarningPopup";
        public const string MemoryUsageSummaryNormalizedKey = "com.unity.memoryprofiler:MemoryUsageSummary.Normalized";

        public const string LastImportPathSessionKey = "Unity.MemoryProfiler.Editor.MemoryProfilerLastImportPath";
        public const string AllocationRootsToSplitSessionKey = "Unity.MemoryProfiler.Editor.AllTrackedMemoryModelBuilder.AllocationRootsToSplit";
        public const string QuickSearchInitializedSessionKey = "com.unity.memoryprofiler.quicksearch.initialized";

        public const CaptureFlags DefaultCaptureFlags =
            CaptureFlags.ManagedObjects
            | CaptureFlags.NativeObjects
            | CaptureFlags.NativeAllocations
            | CaptureFlags.NativeAllocationSites
            | CaptureFlags.NativeStackTraces;

        public static event Action<bool> MemoryModuleOverrideChanged;
        public static event Action SettingsChanged;

        public static string MemorySnapshotStoragePath
        {
            get => EditorPrefs.GetString(MemorySnapshotStoragePathKey, DefaultMemorySnapshotStoragePath);
            set
            {
                if (!PathHelpers.IsValidRelativeStoragePath(value))
                    return;
                EditorPrefs.SetString(MemorySnapshotStoragePathKey, value.Trim());
                SettingsChanged?.Invoke();
            }
        }

        public static bool MemoryProfilerPackageOverridesMemoryModuleUI
        {
            get => EditorPrefs.GetBool(MemoryProfilerPackageOverridesMemoryModuleUIKey, true);
            set
            {
                bool prev = MemoryProfilerPackageOverridesMemoryModuleUI;
                EditorPrefs.SetBool(MemoryProfilerPackageOverridesMemoryModuleUIKey, value);
                if (prev != value)
                {
                    MemoryModuleOverrideChanged?.Invoke(value);
                    SettingsChanged?.Invoke();
                }
            }
        }

        public static bool MemoryProfilerTruncateTypes
        {
            get => EditorPrefs.GetBool(MemoryProfilerTruncateTypesKey, false);
            set
            {
                EditorPrefs.SetBool(MemoryProfilerTruncateTypesKey, value);
                SettingsChanged?.Invoke();
            }
        }

        public static bool MemoryProfilerClickableCallStacks
        {
            get => EditorPrefs.GetBool(MemoryProfilerClickableCallStacksKey, true);
            set
            {
                EditorPrefs.SetBool(MemoryProfilerClickableCallStacksKey, value);
                SettingsChanged?.Invoke();
            }
        }

        public static bool MemoryProfilerAddressInCallStacks
        {
            get => EditorPrefs.GetBool(MemoryProfilerAddressInCallStacksKey, false);
            set
            {
                EditorPrefs.SetBool(MemoryProfilerAddressInCallStacksKey, value);
                SettingsChanged?.Invoke();
            }
        }

        public static CopySelectedItemTitleOption DefaultCopySelectedItemTitleOption
        {
            get => (CopySelectedItemTitleOption)EditorPrefs.GetInt(DefaultCopySelectedItemTitleOptionKey, (int)CopySelectedItemTitleOption.FullTitle);
            set
            {
                EditorPrefs.SetInt(DefaultCopySelectedItemTitleOptionKey, (int)value);
                SettingsChanged?.Invoke();
            }
        }

        public static bool ShowReservedMemoryBreakdown
        {
            get => EditorPrefs.GetBool(ShowReservedMemoryBreakdownKey, false);
            set
            {
                EditorPrefs.SetBool(ShowReservedMemoryBreakdownKey, value);
                SettingsChanged?.Invoke();
            }
        }

        public static bool ShowMemoryMapView
        {
            get => EditorPrefs.GetBool(ShowMemoryMapViewKey, false);
            set
            {
                EditorPrefs.SetBool(ShowMemoryMapViewKey, value);
                SettingsChanged?.Invoke();
            }
        }

        public static bool EnableRootsAndImpact
        {
            get => EditorPrefs.GetBool(EnableRootsAndImpactKey, true);
            set
            {
                EditorPrefs.SetBool(EnableRootsAndImpactKey, value);
                SettingsChanged?.Invoke();
            }
        }

        public static bool ConsiderAllPointerSizedFieldsAsPotentialPointers
        {
            get => EditorPrefs.GetBool(ConsiderAllPointerSizedFieldsKey, false);
            set
            {
                EditorPrefs.SetBool(ConsiderAllPointerSizedFieldsKey, value);
                SettingsChanged?.Invoke();
            }
        }

        public static CaptureFlags SnapshotCaptureFlags
        {
            get => (CaptureFlags)EditorPrefs.GetInt(SnapshotCaptureFlagsKey, (int)DefaultCaptureFlags);
            set
            {
                EditorPrefs.SetInt(SnapshotCaptureFlagsKey, (int)value);
                SettingsChanged?.Invoke();
            }
        }

        public static bool CaptureWithScreenshot
        {
            get => EditorPrefs.GetBool(CaptureWithScreenshotKey, true);
            set
            {
                EditorPrefs.SetBool(CaptureWithScreenshotKey, value);
                SettingsChanged?.Invoke();
            }
        }

        public static bool GCCollectWhenCapturingEditor
        {
            get => EditorPrefs.GetBool(GCCollectWhenCapturingEditorKey, true);
            set
            {
                EditorPrefs.SetBool(GCCollectWhenCapturingEditorKey, value);
                SettingsChanged?.Invoke();
            }
        }

        public static bool CloseSnapshotsWhenCapturingEditor
        {
            get => EditorPrefs.GetBool(CloseSnapshotsWhenCapturingEditorKey, true);
            set
            {
                EditorPrefs.SetBool(CloseSnapshotsWhenCapturingEditorKey, value);
                SettingsChanged?.Invoke();
            }
        }

        public static bool ReferenceSectionVisibility
        {
            get => EditorPrefs.GetBool(ReferenceSectionVisibilityKey, true);
            set => EditorPrefs.SetBool(ReferenceSectionVisibilityKey, value);
        }

        public static float ReferenceSectionSize
        {
            get => EditorPrefs.GetFloat(ReferenceSectionSizeKey, float.NaN);
            set => EditorPrefs.SetFloat(ReferenceSectionSizeKey, value);
        }

        public static bool HideHeapWarningPopup
        {
            get => EditorPrefs.GetBool(HeapWarningPopupKey, false);
            set => EditorPrefs.SetBool(HeapWarningPopupKey, value);
        }

        public static bool MemoryUsageSummaryNormalized
        {
            get => EditorPrefs.GetBool(MemoryUsageSummaryNormalizedKey, false);
            set
            {
                EditorPrefs.SetBool(MemoryUsageSummaryNormalizedKey, value);
                SettingsChanged?.Invoke();
            }
        }

        public static string LastImportPath
        {
            get => SessionState.GetString(LastImportPathSessionKey, Application.dataPath);
            set => SessionState.SetString(LastImportPathSessionKey, value ?? Application.dataPath);
        }

        public static string AllocationRootsToSplit
        {
            get => SessionState.GetString(AllocationRootsToSplitSessionKey, string.Empty);
            set => SessionState.SetString(AllocationRootsToSplitSessionKey, value ?? string.Empty);
        }

        public static bool QuickSearchInitialized
        {
            get => SessionState.GetBool(QuickSearchInitializedSessionKey, false);
            set => SessionState.SetBool(QuickSearchInitializedSessionKey, value);
        }
    }

    internal static class MemoryProfilerSettingsProvider
    {
        public const string PreferencesPath = "Preferences/Analysis/Memory Profiler";

        static string s_PendingStoragePath;

        [SettingsProvider]
        internal static SettingsProvider CreatePreferencesProvider()
        {
            var provider = new SettingsProvider(PreferencesPath, SettingsScope.User)
            {
                label = "Memory Profiler",
                keywords = new HashSet<string>(new[]
                {
                    "Memory", "Profiler", "Snapshot", "Storage", "Callstacks",
                    "Memory Map", "Roots", "Impact", "Truncate", "Reserved"
                }),
                guiHandler = DrawPreferencesGui
            };
            return provider;
        }

        static void DrawPreferencesGui(string searchContext)
        {
            if (s_PendingStoragePath == null)
                s_PendingStoragePath = MemoryProfilerSettings.MemorySnapshotStoragePath;

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Snapshot Storage", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            string editedPath = EditorGUILayout.DelayedTextField(
                new GUIContent("Snapshot Storage Path", "Relative path starting with ./ or ../ where captured snapshots are stored."),
                s_PendingStoragePath);
            if (EditorGUI.EndChangeCheck())
            {
                if (PathHelpers.IsValidRelativeStoragePath(editedPath))
                {
                    s_PendingStoragePath = editedPath.Trim();
                    MemoryProfilerSettings.MemorySnapshotStoragePath = s_PendingStoragePath;
                }
                else
                {
                    EditorUtility.DisplayDialog(
                        "Invalid Snapshot Storage Path",
                        "Snapshot storage path must be a relative path starting with './' or '../' and must not traverse past the filesystem root.",
                        "OK");
                    s_PendingStoragePath = MemoryProfilerSettings.MemorySnapshotStoragePath;
                }
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Display & Analysis", EditorStyles.boldLabel);

            MemoryProfilerSettings.MemoryProfilerPackageOverridesMemoryModuleUI = EditorGUILayout.Toggle(
                new GUIContent("Override Profiler Memory Module UI", "Use Memory Profiler details pane inside the built-in Profiler Window."),
                MemoryProfilerSettings.MemoryProfilerPackageOverridesMemoryModuleUI);

            MemoryProfilerSettings.MemoryProfilerTruncateTypes = EditorGUILayout.Toggle(
                new GUIContent("Truncate Type Names", "Hide namespace prefixes in managed type names."),
                MemoryProfilerSettings.MemoryProfilerTruncateTypes);

            MemoryProfilerSettings.MemoryProfilerClickableCallStacks = EditorGUILayout.Toggle(
                new GUIContent("Clickable Callstacks", "Allow clicking callstack frames to open source files."),
                MemoryProfilerSettings.MemoryProfilerClickableCallStacks);

            MemoryProfilerSettings.MemoryProfilerAddressInCallStacks = EditorGUILayout.Toggle(
                new GUIContent("Show Address in Callstacks", "Display raw hexadecimal addresses in callstack frames."),
                MemoryProfilerSettings.MemoryProfilerAddressInCallStacks);

            MemoryProfilerSettings.DefaultCopySelectedItemTitleOption = (CopySelectedItemTitleOption)EditorGUILayout.EnumPopup(
                new GUIContent("Default Copy Title Option"),
                MemoryProfilerSettings.DefaultCopySelectedItemTitleOption);

            MemoryProfilerSettings.ShowReservedMemoryBreakdown = EditorGUILayout.Toggle(
                new GUIContent("Show Reserved Memory Breakdown", "Break down reserved native memory by allocator in All Of Memory."),
                MemoryProfilerSettings.ShowReservedMemoryBreakdown);

            MemoryProfilerSettings.ShowMemoryMapView = EditorGUILayout.Toggle(
                new GUIContent("Show Memory Map View", "Display the OS virtual/resident Memory Map analysis tab."),
                MemoryProfilerSettings.ShowMemoryMapView);

            MemoryProfilerSettings.EnableRootsAndImpact = EditorGUILayout.Toggle(
                new GUIContent("Enable Roots and Impact", "Compute Shortest Path To Root and Impact attribution when opening snapshots."),
                MemoryProfilerSettings.EnableRootsAndImpact);

            MemoryProfilerSettings.ConsiderAllPointerSizedFieldsAsPotentialPointers = EditorGUILayout.Toggle(
                new GUIContent("Consider All Pointer-Sized Fields", "Inspect pointer-sized value fields outside Unity.Entities for native pointers."),
                MemoryProfilerSettings.ConsiderAllPointerSizedFieldsAsPotentialPointers);

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Capture Defaults", EditorStyles.boldLabel);

            MemoryProfilerSettings.CaptureWithScreenshot = EditorGUILayout.Toggle(
                new GUIContent("Capture Screenshot"),
                MemoryProfilerSettings.CaptureWithScreenshot);

            MemoryProfilerSettings.GCCollectWhenCapturingEditor = EditorGUILayout.Toggle(
                new GUIContent("Run GC Before Editor Capture"),
                MemoryProfilerSettings.GCCollectWhenCapturingEditor);

            MemoryProfilerSettings.CloseSnapshotsWhenCapturingEditor = EditorGUILayout.Toggle(
                new GUIContent("Close Open Snapshots Before Editor Capture"),
                MemoryProfilerSettings.CloseSnapshotsWhenCapturingEditor);

            MemoryProfilerSettings.HideHeapWarningPopup = EditorGUILayout.Toggle(
                new GUIContent("Suppress Large Heap Warning"),
                MemoryProfilerSettings.HideHeapWarningPopup);
        }
    }
}
