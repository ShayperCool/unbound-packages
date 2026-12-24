// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using Unity.AI.Navigation.Editor.Converter;
using UnityEditor;

namespace Unity.AI.Navigation.Updater
{
    internal static class NavigationUpdaterEditor
    {
        [MenuItem("Window/AI/NavMesh Updater", false, 301)]
        internal static void ShowUpdaterWindow()
        {
            SystemConvertersEditor.ShowWindow("NavMesh Updater", typeof(NavigationConverterContainer));
        }
    }
}
