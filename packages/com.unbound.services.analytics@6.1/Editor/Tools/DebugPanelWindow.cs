// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.Services.Analytics.Editor
{
    internal sealed class DebugPanelWindow : EditorWindow
    {
        private DebugPanelController _controller;
        private Label _statusLabel;
        private Label _statsLabel;

        internal static void ShowWindow()
        {
            var window = GetWindow<DebugPanelWindow>("Analytics Debug Panel");
            window.minSize = new Vector2(320f, 180f);
        }

        private void OnEnable()
        {
            _controller = new DebugPanelController();
            _controller.EventObserved += OnEventObserved;
            _controller.Attach();
        }

        private void OnDisable()
        {
            if (_controller != null)
            {
                _controller.EventObserved -= OnEventObserved;
                _controller.Dispose();
                _controller = null;
            }
        }

        private void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            root.Clear();

            var header = new Label("Unbound Analytics Debug Panel");
            header.AddToClassList("analytics-debug-header");
            root.Add(header);

            _statusLabel = new Label();
            _statusLabel.AddToClassList("analytics-debug-status");
            root.Add(_statusLabel);

            _statsLabel = new Label();
            _statsLabel.AddToClassList("analytics-debug-stats");
            root.Add(_statsLabel);

            RefreshLabels();
        }

        private void OnEventObserved(string eventName, int totalCount)
        {
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            if (_statusLabel == null || _statsLabel == null || _controller == null)
            {
                return;
            }

            if (!_controller.IsServiceInitialized)
            {
                _statusLabel.text = "State: Uninitialized";
                _statsLabel.text = "Buffered events: 0 (0 B)";
                return;
            }

            _statusLabel.text = _controller.IsCollecting ? "State: Collecting" : "State: Inactive";
            _statsLabel.text = $"Buffered events: {_controller.BufferedEventCount} ({_controller.BufferedByteCount} B)";
        }
    }
}
