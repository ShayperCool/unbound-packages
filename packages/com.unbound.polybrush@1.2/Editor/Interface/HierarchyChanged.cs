// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;

namespace UnityEditor.Polybrush
{
    [InitializeOnLoad]
    internal static class HierarchyChanged
    {
        internal static event Action onHierarchyChanged;

        static HierarchyChanged()
        {
            EditorApplication.hierarchyChanged += HandleHierarchyChanged;
        }

        static void HandleHierarchyChanged()
        {
            onHierarchyChanged?.Invoke();
        }
    }
}
