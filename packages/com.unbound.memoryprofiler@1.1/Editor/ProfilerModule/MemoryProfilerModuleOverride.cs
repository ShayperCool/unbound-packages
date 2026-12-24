// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using Unity.MemoryProfiler.Editor;
using Unity.Profiling.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.UIElements;
#if MEMORY_PROFILER_MODULE_BINDING_USES_CORRECT_NAMESPACE
using BridgeType = Unity.MemoryProfiler.MemoryProfilerModule.Editor.MemoryProfilerModuleBridge;
#else
using BridgeType = Unity.MemoryProfiler.Editor.MemoryProfilerModule.MemoryProfilerModuleBridge;
#endif

namespace Unity.MemoryProfiler.MemoryProfilerModule.Editor
{
    internal enum ProfilerMemoryView
    {
        Simple = 0,
        Detailed = 1
    }

    /// <summary>
    /// Serializable state and lifecycle binder for overriding the Profiler Window Memory module UI.
    /// </summary>
    [Serializable]
    internal sealed class MemoryProfilerModuleOverride
    {
        [SerializeField]
        public ProfilerMemoryView ShowDetailedMemoryPane = ProfilerMemoryView.Simple;

        [SerializeField]
        public bool Normalized = false;

        static readonly MemoryProfilerModuleOverride s_Instance = new MemoryProfilerModuleOverride();

        [InitializeOnLoadMethod]
        static void InitializeBridgeBinding()
        {
            MemoryProfilerSettings.MemoryModuleOverrideChanged -= OnOverridePreferenceChanged;
            MemoryProfilerSettings.MemoryModuleOverrideChanged += OnOverridePreferenceChanged;
            ApplyBinding(MemoryProfilerSettings.MemoryProfilerPackageOverridesMemoryModuleUI);
        }

        static void OnOverridePreferenceChanged(bool enabled)
        {
            ApplyBinding(enabled);
        }

        internal static void ApplyBinding(bool enabled)
        {
            s_Instance.Normalized = MemoryProfilerSettings.MemoryUsageSummaryNormalized;
            BridgeType.CreateDetailsViewController = enabled ? CreateController : (Func<ProfilerWindow, ProfilerModuleViewController>)null;
        }

        static ProfilerModuleViewController CreateController(ProfilerWindow profilerWindow)
        {
            return new MemoryProfilerModuleViewController(profilerWindow, s_Instance);
        }
    }

    internal sealed class MemoryProfilerModuleViewController : ProfilerModuleViewController
    {
        const string k_UxmlPath = "Packages/com.unbound.memoryprofiler/Editor/ProfilerModule/MemoryProfilerModuleView.uxml";
        const string k_UssPath = "Packages/com.unbound.memoryprofiler/Editor/ProfilerModule/MemoryProfilerModuleView.uss";

        readonly MemoryProfilerModuleOverride m_State;
        SnapshotFileRepository m_CaptureRepository;
        Label m_SummaryLabel;
        VisualElement m_DetailedContainer;
        long m_LastObservedFrameIndex = long.MinValue;

        public MemoryProfilerModuleViewController(ProfilerWindow profilerWindow, MemoryProfilerModuleOverride state)
            : base(profilerWindow)
        {
            m_State = state ?? new MemoryProfilerModuleOverride();
        }

        protected override VisualElement CreateView()
        {
            var root = new VisualElement { name = "memory-profiler-module-view" };
            var uss = AssetDatabase.LoadAssetAtPath<StyleSheet>(k_UssPath);
            if (uss != null)
                root.styleSheets.Add(uss);

            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(k_UxmlPath);
            if (uxml != null)
                uxml.CloneTree(root);

            root.style.flexDirection = FlexDirection.Column;
            root.style.paddingLeft = 8f;
            root.style.paddingRight = 8f;
            root.style.paddingTop = 6f;

            var header = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, marginBottom = 6f } };
            var modeField = new EnumField("View", m_State.ShowDetailedMemoryPane);
            modeField.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue is ProfilerMemoryView view)
                {
                    m_State.ShowDetailedMemoryPane = view;
                    RefreshMetrics();
                }
            });
            header.Add(modeField);

            var normToggle = new Toggle("Normalized") { value = m_State.Normalized };
            normToggle.style.marginLeft = 8f;
            normToggle.RegisterValueChangedCallback(evt =>
            {
                m_State.Normalized = evt.newValue;
                MemoryProfilerSettings.MemoryUsageSummaryNormalized = evt.newValue;
                RefreshMetrics();
            });
            header.Add(normToggle);

            var takeSnapBtn = new Button(OnTakeSnapshotClicked) { text = "Take Snapshot" };
            takeSnapBtn.style.marginLeft = 10f;
            header.Add(takeSnapBtn);

            var openBtn = new Button(MemoryProfilerWindow.ShowWindow) { text = "Open Memory Profiler" };
            openBtn.style.marginLeft = 4f;
            header.Add(openBtn);
            root.Add(header);

            m_SummaryLabel = new Label();
            m_SummaryLabel.style.whiteSpace = WhiteSpace.Normal;
            root.Add(m_SummaryLabel);

            m_DetailedContainer = new VisualElement();
            m_DetailedContainer.style.marginTop = 6f;
            root.Add(m_DetailedContainer);

            EditorApplication.update += OnEditorUpdate;
            RefreshMetrics();
            return root;
        }

        void OnEditorUpdate()
        {
            if (ProfilerWindow == null)
                return;
            long current = ProfilerWindow.selectedFrameIndex;
            if (current != m_LastObservedFrameIndex)
            {
                m_LastObservedFrameIndex = current;
                RefreshMetrics();
            }
        }

        void OnTakeSnapshotClicked()
        {
            if (m_CaptureRepository == null)
                m_CaptureRepository = new SnapshotFileRepository();
            if (m_CaptureRepository.IsCapturing)
                return;

            m_CaptureRepository.CaptureSnapshot(null, (_, ok) =>
            {
                if (ok && !Disposed)
                    MemoryProfilerWindow.ShowWindow();
            });
        }

        void RefreshMetrics()
        {
            if (m_SummaryLabel == null || m_DetailedContainer == null)
                return;

            long totalUsed = Math.Max(0L, Profiler.GetTotalAllocatedMemoryLong());
            long totalReserved = Math.Max(0L, Profiler.GetTotalReservedMemoryLong());
            long monoUsed = Math.Max(0L, Profiler.GetMonoUsedSizeLong());
            long monoHeap = Math.Max(0L, Profiler.GetMonoHeapSizeLong());
            long gfxUsed = Math.Max(0L, Profiler.GetAllocatedMemoryForGraphicsDriver());

            if (m_State.Normalized)
            {
                double denom = Math.Max(1.0, totalReserved);
                double usedPct = totalUsed * 100.0 / denom;
                double monoPct = monoUsed * 100.0 / denom;
                double gfxPct = gfxUsed * 100.0 / denom;
                m_SummaryLabel.text =
                    $"Normalized (% of {MemorySize.FormatBytes((ulong)totalReserved)} Reserved) | "
                    + $"Allocated: {usedPct:F1}% ({MemorySize.FormatBytes((ulong)totalUsed)}) | "
                    + $"Managed: {monoPct:F1}% ({MemorySize.FormatBytes((ulong)monoUsed)}) | "
                    + $"Graphics Driver: {gfxPct:F1}% ({MemorySize.FormatBytes((ulong)gfxUsed)})";
            }
            else
            {
                m_SummaryLabel.text =
                    $"Total Allocated: {MemorySize.FormatBytes((ulong)totalUsed)} / "
                    + $"Reserved: {MemorySize.FormatBytes((ulong)totalReserved)} | "
                    + $"Managed: {MemorySize.FormatBytes((ulong)monoUsed)} / {MemorySize.FormatBytes((ulong)monoHeap)} | "
                    + $"Graphics Driver: {MemorySize.FormatBytes((ulong)gfxUsed)}";
            }

            m_DetailedContainer.Clear();
            if (m_State.ShowDetailedMemoryPane == ProfilerMemoryView.Detailed)
            {
                uint tempUsed = Profiler.GetTempAllocatorSize();
                long unusedReserved = Math.Max(0L, Profiler.GetTotalUnusedReservedMemoryLong());
                if (m_State.Normalized)
                {
                    double denom = Math.Max(1.0, totalReserved);
                    m_DetailedContainer.Add(new Label($"Unused Reserved Memory: {unusedReserved * 100.0 / denom:F1}% ({MemorySize.FormatBytes((ulong)unusedReserved)})"));
                    m_DetailedContainer.Add(new Label($"Temp Allocator Size: {tempUsed * 100.0 / denom:F1}% ({MemorySize.FormatBytes(tempUsed)})"));
                }
                else
                {
                    m_DetailedContainer.Add(new Label($"Unused Reserved Memory: {MemorySize.FormatBytes((ulong)unusedReserved)}"));
                    m_DetailedContainer.Add(new Label($"Temp Allocator Size: {MemorySize.FormatBytes(tempUsed)}"));
                }
                m_DetailedContainer.Add(new Label("Use 'Take Snapshot' or 'Open Memory Profiler' to capture and inspect a full .snap snapshot."));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                EditorApplication.update -= OnEditorUpdate;
                m_CaptureRepository?.Dispose();
                m_CaptureRepository = null;
                m_SummaryLabel = null;
                m_DetailedContainer = null;
            }
            base.Dispose(disposing);
        }
    }
}
